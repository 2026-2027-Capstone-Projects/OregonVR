using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;

namespace OregonVR.SwathiPrototype
{
    #endif

    /// <summary>
    /// Day/night switch + optional automatic cycle (URP).
    /// The scene's ORIGINAL lighting is used as "day"; everything is scaled relative to it,
    /// so daytime looks exactly like the scene did before.
    /// Press N (or call Toggle() from a UI Button) to switch.
    /// timeOfDay: 0 = midnight, 0.25 = sunrise, 0.5 = noon, 0.75 = sunset.
    /// </summary>
    public class DayNightCycle : MonoBehaviour
    {
        [Header("Lights")]
        [Tooltip("Your scene's Directional Light (found automatically if empty or switched off)")]
        public Light sun;
        [Tooltip("Optional second Directional Light for soft blue moonlight")]
        public Light moon;
        public float maxMoonIntensity = 0.3f;
        [Tooltip("Compass direction the sun rises from")]
        public float sunYaw = -30f;

        [Header("Time")]
        [Range(0f, 1f)] public float timeOfDay = 0.5f;
        [Tooltip("Off = switch only (N key / buttons). On = continuous day/night loop.")]
        public bool autoCycle = false;
        public float dayLengthSeconds = 120f;
        [Tooltip("How long the day<->night switch takes (0 = instant)")]
        public float transitionSeconds = 3f;

        [Header("Look (all relative to the scene's original settings: 1 / white = unchanged)")]
        [Tooltip("Sun brightness multiplier over the day")]
        public AnimationCurve sunIntensity = new AnimationCurve(
            new Keyframe(0f, 0f), new Keyframe(0.23f, 0f), new Keyframe(0.30f, 0.5f),
            new Keyframe(0.40f, 1f), new Keyframe(0.60f, 1f), new Keyframe(0.70f, 0.5f),
            new Keyframe(0.77f, 0f), new Keyframe(1f, 0f));

        [Tooltip("Sun color tint over the day")]
        public Gradient sunColor = MakeGradient(
            (0.00f, new Color(0.45f, 0.55f, 1.00f)),
            (0.25f, new Color(1.00f, 0.55f, 0.30f)),
            (0.38f, Color.white),
            (0.62f, Color.white),
            (0.75f, new Color(1.00f, 0.50f, 0.25f)),
            (1.00f, new Color(0.45f, 0.55f, 1.00f)));

        [Tooltip("Sky brightness multiplier (1 = original)")]
        public AnimationCurve skyBrightness = new AnimationCurve(
            new Keyframe(0f, 0.04f), new Keyframe(0.22f, 0.05f), new Keyframe(0.30f, 0.6f),
            new Keyframe(0.40f, 1f), new Keyframe(0.60f, 1f), new Keyframe(0.70f, 0.6f),
            new Keyframe(0.78f, 0.05f), new Keyframe(1f, 0.04f));

        [Tooltip("Sky / fog / ambient color tint over the day")]
        public Gradient worldTint = MakeGradient(
            (0.00f, new Color(0.35f, 0.45f, 0.90f)),
            (0.22f, new Color(0.40f, 0.45f, 0.85f)),
            (0.28f, new Color(1.00f, 0.75f, 0.60f)),
            (0.38f, Color.white),
            (0.62f, Color.white),
            (0.72f, new Color(1.00f, 0.70f, 0.55f)),
            (0.78f, new Color(0.40f, 0.45f, 0.85f)),
            (1.00f, new Color(0.35f, 0.45f, 0.90f)));

        [Tooltip("Ambient (shadow-fill) light multiplier")]
        public AnimationCurve ambientBrightness = new AnimationCurve(
            new Keyframe(0f, 0.25f), new Keyframe(0.22f, 0.25f), new Keyframe(0.30f, 0.7f),
            new Keyframe(0.40f, 1f), new Keyframe(0.60f, 1f), new Keyframe(0.70f, 0.7f),
            new Keyframe(0.78f, 0.25f), new Keyframe(1f, 0.25f));

        [Tooltip("Fog brightness multiplier")]
        public AnimationCurve fogBrightness = new AnimationCurve(
            new Keyframe(0f, 0.08f), new Keyframe(0.22f, 0.1f), new Keyframe(0.30f, 0.6f),
            new Keyframe(0.40f, 1f), new Keyframe(0.60f, 1f), new Keyframe(0.70f, 0.6f),
            new Keyframe(0.78f, 0.1f), new Keyframe(1f, 0.08f));

        [Header("Post-processing (URP)")]
        [Tooltip("Turn on Post Processing on the active cameras")]
        public bool forceCameraPostProcessing = true;
        [Tooltip("Added to the scene's Post Exposure. 0 = unchanged, negative = darker")]
        public AnimationCurve postExposureOffset = new AnimationCurve(
            new Keyframe(0f, -0.8f), new Keyframe(0.22f, -0.7f), new Keyframe(0.32f, 0f),
            new Keyframe(0.68f, 0f), new Keyframe(0.78f, -0.7f), new Keyframe(1f, -0.8f));
        [Tooltip("Multiplies the scene's Bloom (glow). 1 = unchanged")]
        public AnimationCurve bloomMultiplier = new AnimationCurve(
            new Keyframe(0f, 0.3f), new Keyframe(0.22f, 0.3f), new Keyframe(0.32f, 1f),
            new Keyframe(0.68f, 1f), new Keyframe(0.78f, 0.3f), new Keyframe(1f, 0.3f));

        [Header("Night-only objects (street lamps, fireflies, torches...)")]
        public GameObject[] nightOnlyObjects;

        // --- original scene values (captured on Start) ---
        float origSunIntensity = 1f;
        Color origSunColor = Color.white;
        Material skyboxInstance;
        float origSkyExposure = 1f;
        Color origSkyTint = new Color(0.5f, 0.5f, 0.5f);
        float origAmbientIntensity = 1f;
        Color origAmbientLight, origAmbientSky, origAmbientEquator, origAmbientGround;
        Color origFogColor;
        readonly System.Collections.Generic.List<(ColorAdjustments ca, float baseExp)> colorAdj = new();
        readonly System.Collections.Generic.List<(Bloom bloom, float baseInt)> blooms = new();

        // --- state ---
        bool transitioning;
        float targetTime;
        float transitionSpeed;
        bool lastIsDay;
        float sunCheckTimer;

        public bool IsDay => timeOfDay > 0.25f && timeOfDay < 0.75f;

        void Start()
        {
            EnsureActiveSun();
            if (sun != null) { origSunIntensity = sun.intensity; origSunColor = sun.color; }

            if (RenderSettings.skybox != null) TakeSkybox(RenderSettings.skybox);

            origAmbientIntensity = RenderSettings.ambientIntensity;
            origAmbientLight = RenderSettings.ambientLight;
            origAmbientSky = RenderSettings.ambientSkyColor;
            origAmbientEquator = RenderSettings.ambientEquatorColor;
            origAmbientGround = RenderSettings.ambientGroundColor;
            origFogColor = RenderSettings.fogColor;

            SetupPostProcessing();

            lastIsDay = !IsDay;
            Apply();
        }

        void TakeSkybox(Material source)
        {
            skyboxInstance = new Material(source); // copy, so your material asset isn't changed
            RenderSettings.skybox = skyboxInstance;
            if (skyboxInstance.HasProperty("_Exposure")) origSkyExposure = skyboxInstance.GetFloat("_Exposure");
            if (skyboxInstance.HasProperty("_Tint")) origSkyTint = skyboxInstance.GetColor("_Tint");
            else if (skyboxInstance.HasProperty("_SkyTint")) origSkyTint = skyboxInstance.GetColor("_SkyTint");
        }

        void SetupPostProcessing()
        {
            if (forceCameraPostProcessing)
                foreach (var cam in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                {
                    if (!cam.isActiveAndEnabled) continue;
                    var data = cam.GetUniversalAdditionalCameraData();
                    if (!data.renderPostProcessing)
                    {
                        data.renderPostProcessing = true;
                        Debug.Log($"[DayNightCycle] Turned ON Post Processing for camera '{cam.name}'", cam);
                    }
                }

            foreach (var v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                if (!v.isActiveAndEnabled || v.sharedProfile == null) continue;
                var profile = v.profile; // runtime copy, doesn't change your asset
                if (!profile.TryGet(out ColorAdjustments ca)) ca = profile.Add<ColorAdjustments>();
                ca.active = true;
                ca.postExposure.overrideState = true;
                colorAdj.Add((ca, ca.postExposure.value));
                if (profile.TryGet(out Bloom b)) { b.intensity.overrideState = true; blooms.Add((b, b.intensity.value)); }
            }
        }

        // If the assigned sun gets switched off, take over whichever directional light is on.
        void EnsureActiveSun()
        {
            if (sun != null && sun.isActiveAndEnabled) { RenderSettings.sun = sun; return; }
            Light best = null;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l == moon || l.type != LightType.Directional || !l.isActiveAndEnabled) continue;
                if (best == null || l.intensity > best.intensity) best = l;
            }
            if (best != null && best != sun)
            {
                Debug.Log($"[DayNightCycle] Controlling active sun: '{best.name}'", best);
                sun = best;
            }
            RenderSettings.sun = sun;
        }

        void Update()
        {
            sunCheckTimer -= Time.deltaTime;
            if (sunCheckTimer <= 0f) { sunCheckTimer = 0.5f; EnsureActiveSun(); }

            if (TogglePressed()) Toggle();

            if (transitioning)
            {
                float remaining = Mathf.Repeat(targetTime - timeOfDay, 1f);
                float step = transitionSpeed * Time.deltaTime;
                if (step >= remaining) { timeOfDay = targetTime; transitioning = false; DynamicGI.UpdateEnvironment(); }
                else timeOfDay = Mathf.Repeat(timeOfDay + step, 1f);
            }
            else if (autoCycle)
            {
                timeOfDay = Mathf.Repeat(timeOfDay + Time.deltaTime / dayLengthSeconds, 1f);
            }
        }

        // Apply in LateUpdate so we win over any other script touching lighting this frame
        void LateUpdate() => Apply();

        // ---------- Public API (hook these to UI Buttons) ----------
        public void Toggle() { if (IsDay) SetNight(); else SetDay(); }
        public void SetDay() => GoTo(0.5f);    // noon
        public void SetNight() => GoTo(0.0f);  // midnight

        public void GoTo(float t)
        {
            targetTime = Mathf.Repeat(t, 1f);
            if (transitionSeconds <= 0f)
            {
                timeOfDay = targetTime; transitioning = false;
                Apply(); DynamicGI.UpdateEnvironment();
                return;
            }
            float distance = Mathf.Repeat(targetTime - timeOfDay, 1f); // always forward in time
            if (distance < 0.0001f) return;
            transitionSpeed = distance / transitionSeconds;
            transitioning = true;
        }

        // ---------- Visuals ----------
        void Apply()
        {
            float t = timeOfDay;
            Color tint = worldTint.Evaluate(t);

            if (sun != null)
            {
                float sunAngle = Mathf.Lerp(-10f, 190f, Mathf.InverseLerp(0.23f, 0.77f, t)); // rises east, sets west
                if (t < 0.23f || t > 0.77f) sunAngle = -30f; // below horizon at night
                sun.transform.rotation = Quaternion.Euler(sunAngle, sunYaw, 0f);
                sun.intensity = origSunIntensity * sunIntensity.Evaluate(t);
                sun.color = origSunColor * sunColor.Evaluate(t);
                sun.shadows = sun.intensity > 0.01f ? LightShadows.Soft : LightShadows.None;
            }

            if (moon != null)
            {
                moon.transform.rotation = Quaternion.Euler(50f, sunYaw + 180f, 0f);
                moon.intensity = (1f - sunIntensity.Evaluate(t)) * maxMoonIntensity;
                moon.color = new Color(0.6f, 0.7f, 1f);
            }

            // Skybox (re-take it if something else swapped it)
            if (RenderSettings.skybox != null && RenderSettings.skybox != skyboxInstance) TakeSkybox(RenderSettings.skybox);
            if (skyboxInstance != null)
            {
                if (skyboxInstance.HasProperty("_Exposure"))
                    skyboxInstance.SetFloat("_Exposure", origSkyExposure * skyBrightness.Evaluate(t));
                if (skyboxInstance.HasProperty("_Tint")) skyboxInstance.SetColor("_Tint", origSkyTint * tint);
                else if (skyboxInstance.HasProperty("_SkyTint")) skyboxInstance.SetColor("_SkyTint", origSkyTint * tint);
            }

            // Ambient light, relative to whatever mode the scene uses
            float amb = ambientBrightness.Evaluate(t);
            RenderSettings.ambientIntensity = origAmbientIntensity * amb;
            RenderSettings.ambientLight = origAmbientLight * tint * amb;
            RenderSettings.ambientSkyColor = origAmbientSky * tint * amb;
            RenderSettings.ambientEquatorColor = origAmbientEquator * tint * amb;
            RenderSettings.ambientGroundColor = origAmbientGround * tint * amb;

            // Fog
            Color fog = origFogColor * tint * fogBrightness.Evaluate(t);
            fog.a = origFogColor.a;
            RenderSettings.fogColor = fog;

            // Post-processing
            float expOff = postExposureOffset.Evaluate(t);
            foreach (var (ca, baseExp) in colorAdj) ca.postExposure.value = baseExp + expOff;
            float bm = bloomMultiplier.Evaluate(t);
            foreach (var (b, baseInt) in blooms) b.intensity.value = baseInt * bm;

            bool day = IsDay;
            if (day != lastIsDay)
            {
                lastIsDay = day;
                if (nightOnlyObjects != null)
                    foreach (var go in nightOnlyObjects)
                        if (go != null) go.SetActive(!day);
            }
        }

        bool TogglePressed()
        {
    #if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.nKey.wasPressedThisFrame;
    #else
            return Input.GetKeyDown(KeyCode.N);
    #endif
        }

        static Gradient MakeGradient(params (float time, Color color)[] keys)
        {
            var g = new Gradient();
            var ck = new GradientColorKey[keys.Length];
            for (int i = 0; i < keys.Length; i++) ck[i] = new GradientColorKey(keys[i].color, keys[i].time);
            g.SetKeys(ck, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            return g;
        }
    }

}
