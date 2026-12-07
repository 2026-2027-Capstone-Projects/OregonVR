using NUnit.Framework;
using OregonVR.SwathiPrototype;
using UnityEngine;

public class DayNightCycleTests
{
    GameObject go;
    DayNightCycle cycle;

    [SetUp]
    public void SetUp()
    {
        go = new GameObject("DayNight");
        cycle = go.AddComponent<DayNightCycle>();
        cycle.transitionSeconds = 0f; // switch instantly so the result is visible at once
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(go);

    [Test]
    public void IsDay_TrueAtNoon_FalseAtMidnight()
    {
        cycle.timeOfDay = 0.5f;
        Assert.IsTrue(cycle.IsDay);

        cycle.timeOfDay = 0f;
        Assert.IsFalse(cycle.IsDay);
    }

    [Test]
    public void Toggle_SwitchesBetweenDayAndNight()
    {
        cycle.timeOfDay = 0.5f;

        cycle.Toggle();
        Assert.IsFalse(cycle.IsDay, "Toggle at noon should go to night");

        cycle.Toggle();
        Assert.IsTrue(cycle.IsDay, "Toggle at night should go back to day");
    }
}

public class TreeInteractionTests
{
    GameObject first, second;
    TreeInteraction firstTree, secondTree;

    [SetUp]
    public void SetUp()
    {
        TreeInteraction.ResetStatics();
        first = new GameObject("Tree1");
        second = new GameObject("Tree2");
        firstTree = first.AddComponent<TreeInteraction>();
        secondTree = second.AddComponent<TreeInteraction>();
        firstTree.plantId = secondTree.plantId = "jacaranda";
    }

    [TearDown]
    public void TearDown()
    {
        Object.DestroyImmediate(first);
        Object.DestroyImmediate(second);
        TreeInteraction.ResetStatics();
    }

    [Test]
    public void OpenCard_CountsEachSpeciesOnce()
    {
        firstTree.OpenCard();
        Assert.IsTrue(firstTree.LastSelectionWasNew);
        Assert.AreEqual(1, TreeInteraction.DiscoveredCount);

        secondTree.OpenCard();
        Assert.IsFalse(secondTree.LastSelectionWasNew, "same species should not count twice");
        Assert.AreEqual(1, TreeInteraction.DiscoveredCount);
    }

    [Test]
    public void ToggleCard_OpensThenCloses_AndOnlyOneCardIsOpen()
    {
        firstTree.ToggleCard();
        Assert.IsTrue(firstTree.IsCardOpen);

        secondTree.ToggleCard();
        Assert.IsTrue(secondTree.IsCardOpen);
        Assert.IsFalse(firstTree.IsCardOpen, "opening a second card closes the first");

        secondTree.ToggleCard();
        Assert.IsFalse(secondTree.IsCardOpen);
    }
}
