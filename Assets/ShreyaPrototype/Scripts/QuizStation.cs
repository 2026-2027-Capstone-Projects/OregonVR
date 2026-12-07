using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// A plant quiz station for VR.
// Put this on the station object (e.g. the Cube), then point the object's
// XR Simple Interactable > Select Entered event at QuizStation > Toggle().
// The script builds its own floating panel with answer buttons, so no
// Canvas setup is needed. Answer buttons are pressed by pointing a
// controller ray at them and pulling the trigger.
public class QuizStation : MonoBehaviour
{
    [System.Serializable]
    public class Question
    {
        public string plant;
        [TextArea(2, 4)] public string question;
        public string[] answers = new string[4];
        [Tooltip("0 = first answer, 3 = last answer")]
        public int correctIndex;
        [TextArea(2, 4)] public string explanation;
    }

    [Header("Field guide progress shown on the intro screen")]
    public int speciesFound = 1;
    public int totalSpecies = 1;

    [Header("Questions (edit freely)")]
    public List<Question> questions = new List<Question>();

    [Header("Panel")]
    public float panelWidthMeters = 0.6f;
    public float heightAboveStation = 0.3f;

    const float W = 500f, H = 480f;
    static readonly Color Background = new Color(0.10f, 0.13f, 0.10f, 0.96f);
    static readonly Color ButtonColor = new Color(0.22f, 0.30f, 0.22f, 1f);
    static readonly Color RightColor = new Color(0.20f, 0.55f, 0.25f, 1f);
    static readonly Color WrongColor = new Color(0.65f, 0.20f, 0.20f, 1f);
    static readonly Color ActionColor = new Color(0.30f, 0.42f, 0.55f, 1f);

    Canvas canvas;
    TMP_Text titleText, bodyText, feedbackText;
    readonly Button[] answerButtons = new Button[4];
    readonly TMP_Text[] answerLabels = new TMP_Text[4];
    Button primaryButton, secondaryButton;
    TMP_Text primaryLabel, secondaryLabel;
    System.Action primaryAction, secondaryAction;

    int index, score;
    bool answered;
    Camera viewCamera;

    // Called by Unity when the component is first added: fills in sample questions.
    void Reset()
    {
        questions = DefaultQuestions();
    }

    void Awake()
    {
        if (questions == null || questions.Count == 0) questions = DefaultQuestions();
        BuildUI();
        canvas.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
    }

    // ---------- Public actions (hook Toggle to Select Entered) ----------

    public void Toggle()
    {
        if (canvas.gameObject.activeSelf) Close();
        else Open();
    }

    public void Open()
    {
        PositionPanel();
        canvas.gameObject.SetActive(true);
        ShowIntro();
    }

    public void Close()
    {
        canvas.gameObject.SetActive(false);
    }

    // ---------- Screens ----------

    void ShowIntro()
    {
        titleText.text = "Field Guide Complete!";
        bodyText.text = $"You found <b>{speciesFound}/{totalSpecies}</b> species.\n" +
                        $"Test what you learned with a {questions.Count}-question quiz.";
        feedbackText.text = "";
        SetAnswersVisible(false);
        SetPrimary("Start Quiz", StartQuiz);
        SetSecondary("Close", Close);
    }

    void StartQuiz()
    {
        index = 0;
        score = 0;
        ShowQuestion();
    }

    void ShowQuestion()
    {
        Question q = questions[index];
        answered = false;

        titleText.text = $"Question {index + 1} of {questions.Count}";
        bodyText.text = q.question;
        feedbackText.text = "";

        SetAnswersVisible(true);
        for (int i = 0; i < 4; i++)
        {
            bool has = q.answers != null && i < q.answers.Length && !string.IsNullOrEmpty(q.answers[i]);
            answerButtons[i].gameObject.SetActive(has);
            if (has)
            {
                answerLabels[i].text = q.answers[i];
                answerButtons[i].GetComponent<Image>().color = ButtonColor;
            }
        }

        primaryButton.gameObject.SetActive(false);   // appears after answering
        SetSecondary("Close", Close);
    }

    void OnAnswer(int choice)
    {
        if (answered) return;
        answered = true;

        Question q = questions[index];
        bool correct = choice == q.correctIndex;
        if (correct) score++;

        answerButtons[choice].GetComponent<Image>().color = correct ? RightColor : WrongColor;
        if (q.correctIndex >= 0 && q.correctIndex < 4)
        {
            answerButtons[q.correctIndex].GetComponent<Image>().color = RightColor;
        }

        feedbackText.text = (correct ? "<b>Correct!</b> " : "<b>Not quite.</b> ") + q.explanation;

        bool last = index >= questions.Count - 1;
        SetPrimary(last ? "See Results" : "Next", last ? (System.Action)ShowResults : NextQuestion);
    }

    void NextQuestion()
    {
        index++;
        ShowQuestion();
    }

    void ShowResults()
    {
        int n = questions.Count;
        string message = score == n ? "Perfect score. You really know your Oregon natives!"
                       : score >= n * 0.7f ? "Great work. Revisit the plants you missed to master them."
                       : "Keep exploring the garden and try again!";

        titleText.text = "Quiz Complete";
        bodyText.text = $"You scored <b>{score}/{n}</b>.\n{message}";
        feedbackText.text = "";
        SetAnswersVisible(false);
        SetPrimary("Retake Quiz", StartQuiz);
        SetSecondary("Close", Close);
    }

    // ---------- Per-frame ----------

    void Update()
    {
        if (canvas.gameObject.activeSelf && EscapePressed()) Close();
    }

    void LateUpdate()
    {
        if (canvas.gameObject.activeSelf) FaceCamera();
    }

    void PositionPanel()
    {
        Bounds b = GetWorldBounds();
        float halfHeight = H * (panelWidthMeters / W) / 2f;
        canvas.transform.position = new Vector3(b.center.x, b.max.y + heightAboveStation + halfHeight, b.center.z);
        FaceCamera();
    }

    void FaceCamera()
    {
        if (viewCamera == null) viewCamera = Camera.main;
        if (viewCamera == null) return;
        if (canvas.worldCamera == null) canvas.worldCamera = viewCamera;

        Vector3 away = canvas.transform.position - viewCamera.transform.position;
        if (away.sqrMagnitude > 0.0001f)
        {
            canvas.transform.rotation = Quaternion.LookRotation(away, Vector3.up);
        }
    }

    Bounds GetWorldBounds()
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0)
        {
            // No mesh (e.g. a Gaussian splat): use the collider's box instead.
            Collider col = GetComponentInChildren<Collider>();
            if (col != null) return col.bounds;
            return new Bounds(transform.position, Vector3.one * 0.5f);
        }
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds;
    }

    static bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }

    // ---------- UI building ----------

    void BuildUI()
    {
        var root = new GameObject("Quiz Station Panel", typeof(RectTransform));
        canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        root.AddComponent<TrackedDeviceGraphicRaycaster>();   // lets controller rays press the buttons

        var rootRect = (RectTransform)root.transform;
        rootRect.sizeDelta = new Vector2(W, H);
        rootRect.localScale = Vector3.one * (panelWidthMeters / W);

        // Background
        var bg = MakeRect("Background", root.transform, Vector2.zero, new Vector2(W, H));
        var bgImage = bg.gameObject.AddComponent<Image>();
        bgImage.color = Background;

        // Layout (panel centre is 0,0; top edge +240, bottom edge -240)
        titleText    = MakeText("Title", root.transform, new Vector2(0, 210), new Vector2(460, 50), 28, TextAlignmentOptions.Center);
        bodyText     = MakeText("Body", root.transform, new Vector2(0, 135), new Vector2(460, 100), 20, TextAlignmentOptions.Center);
        float[] rows = { 60f, 5f, -50f, -105f };
        for (int i = 0; i < 4; i++)
        {
            int choice = i;
            answerButtons[i] = MakeButton($"Answer {i + 1}", root.transform, new Vector2(0, rows[i]), new Vector2(440, 46),
                                          ButtonColor, 18, out answerLabels[i]);
            answerButtons[i].onClick.AddListener(() => OnAnswer(choice));
        }
        feedbackText = MakeText("Feedback", root.transform, new Vector2(0, -160), new Vector2(460, 50), 15, TextAlignmentOptions.Center);

        primaryButton = MakeButton("Primary", root.transform, new Vector2(115, -210), new Vector2(200, 40),
                                   ActionColor, 18, out primaryLabel);
        primaryButton.onClick.AddListener(() => primaryAction?.Invoke());

        secondaryButton = MakeButton("Secondary", root.transform, new Vector2(-115, -210), new Vector2(200, 40),
                                     ButtonColor, 18, out secondaryLabel);
        secondaryButton.onClick.AddListener(() => secondaryAction?.Invoke());
    }

    void SetAnswersVisible(bool visible)
    {
        for (int i = 0; i < 4; i++) answerButtons[i].gameObject.SetActive(visible);
    }

    void SetPrimary(string label, System.Action action)
    {
        primaryLabel.text = label;
        primaryAction = action;
        primaryButton.gameObject.SetActive(true);
    }

    void SetSecondary(string label, System.Action action)
    {
        secondaryLabel.text = label;
        secondaryAction = action;
        secondaryButton.gameObject.SetActive(true);
    }

    static RectTransform MakeRect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(0.5f, 0.5f);
        r.sizeDelta = size;
        r.anchoredPosition = position;
        return r;
    }

    static TMP_Text MakeText(string name, Transform parent, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
    {
        var r = MakeRect(name, parent, position, size);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.fontSize = fontSize;
        t.alignment = alignment;
        t.color = Color.white;
        t.richText = true;
        t.raycastTarget = false;
        return t;
    }

    static Button MakeButton(string name, Transform parent, Vector2 position, Vector2 size, Color color, float fontSize, out TMP_Text label)
    {
        var r = MakeRect(name, parent, position, size);
        var image = r.gameObject.AddComponent<Image>();
        image.color = color;
        var button = r.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        label = MakeText(name + " Label", r, Vector2.zero, size - new Vector2(16, 6), fontSize, TextAlignmentOptions.Center);
        return button;
    }

    // ---------- Sample content (Oregon native plants) ----------

    static List<Question> DefaultQuestions()
    {
        return new List<Question>
        {
            Q("Bigleaf maple", "What is the bigleaf maple best known for?",
              new[] { "Evergreen needles that stay green all year",
                      "The largest leaves of any maple, often over a foot across",
                      "Cones with three-pointed bracts",
                      "Bright red berries in winter" }, 1,
              "Bigleaf maple (Acer macrophyllum) has the largest leaves of any maple. Its branches are often covered in moss and ferns."),
        };
    }

    static Question Q(string plant, string question, string[] answers, int correct, string explanation)
    {
        return new Question { plant = plant, question = question, answers = answers, correctIndex = correct, explanation = explanation };
    }
}
