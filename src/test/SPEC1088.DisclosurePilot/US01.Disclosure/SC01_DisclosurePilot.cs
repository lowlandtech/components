namespace LowlandTech.Components.Tests.SPEC1088.DisclosurePilot.US01.Disclosure;

/// <summary>
/// CPKG0028-US01-SC01 discovery inventory. Every scoped UAC is a skipped Fact until the shared
/// disclosure behavior and adapter exist; the skip text names that missing seam.
/// </summary>
[Trait(Spec.SPEC, "1088")]
[Trait(Spec.US, "01")]
[Trait(Spec.SC, "01")]
[UserStory("01", "Collapsible and Accordion share one disclosure behavior without losing their accessible markup")]
public class SC01_DisclosurePilot
{
    private const string SeamMissing =
        "TODO: the shared disclosure behavior in src/lib/Interaction does not exist yet, so Collapsible still toggles its own bool and has no aria-expanded, aria-controls or keyboard activation";

    private static DisclosurePilotUseCase.Case Case(string uac) => DisclosurePilotUseCase.CaseFor(uac);

    [Fact(Skip = SeamMissing, DisplayName = "UAC01: Collapsible click still toggles and reports once")]
    [Trait(Spec.UAC, "01")]
    [Given("a closed Collapsible with a trigger and content child")]
    [When("the trigger is clicked twice")]
    [Then("IsOpenChanged reports true then false, one callback per click, and no application transition starts")]
    public void UAC01_CollapsibleToggleParity()
    {
        Case("01").Expects.ShouldContain("IsOpenChanged raised once");

        // Intended: var seen = new List<bool>(); var cut = Ctx.Render<Collapsible>(p => p.Add(x => x.IsOpenChanged, (bool v) => seen.Add(v)));
        //           click; click; seen.ShouldBe([true, false]);
        PendingSeam.Missing(SeamMissing);
    }

    [Fact(Skip = SeamMissing, DisplayName = "UAC02: Collapsible exposes aria-expanded, aria-controls and hides closed content")]
    [Trait(Spec.UAC, "02")]
    [Given("a closed Collapsible rendered with its trigger and content")]
    [When("the trigger is opened and the markup is inspected")]
    [Then("aria-expanded tracks the state, aria-controls names the content id and the closed content is hidden from assistive tech")]
    public void UAC02_CollapsibleAriaWiring()
    {
        Case("02").Expects.ShouldContain("aria-expanded");

        // Intended: cut.Find("[data-slot='collapsible-trigger']").GetAttribute("aria-expanded").ShouldBe("false");
        //           var controls = trigger.GetAttribute("aria-controls"); cut.Find($"#{controls}").GetAttribute("aria-hidden").ShouldBe("true");
        PendingSeam.Missing(SeamMissing);
    }

    [Fact(Skip = SeamMissing, DisplayName = "UAC03: single Accordion replaces the open item through the shared behavior")]
    [Trait(Spec.UAC, "03")]
    [Given("a Type=single non-collapsible Accordion whose item A is open")]
    [When("item B is activated")]
    [Then("B opens, A closes and ValueChanged reports B once, from the same behavior Collapsible reduces")]
    public void UAC03_SingleAccordionReplaces()
    {
        Case("03").Expects.ShouldContain("A closes");

        // Intended: click item B; cut.Find("#b-trigger").GetAttribute("aria-expanded").ShouldBe("true");
        //           cut.Find("#a-trigger").GetAttribute("aria-expanded").ShouldBe("false"); values.ShouldBe(["b"]);
        PendingSeam.Missing(SeamMissing);
    }

    [Fact(Skip = SeamMissing, DisplayName = "UAC04: a non-collapsible single item refuses to close itself")]
    [Trait(Spec.UAC, "04")]
    [Given("a Type=single non-collapsible Accordion whose item A is open")]
    [When("item A is activated again")]
    [Then("the behavior refuses with interaction.event.refused, A stays open and ValueChanged is not raised")]
    public void UAC04_SingleAccordionRefusesClose()
    {
        Case("04").Expects.ShouldContain("refused");

        // Intended: click item A; trigger.GetAttribute("aria-expanded").ShouldBe("true"); values.ShouldBeEmpty();
        //           diagnostics.ShouldContain(d => d.Code == "interaction.event.refused");
        PendingSeam.Missing(SeamMissing);
    }

    [Fact(Skip = SeamMissing, DisplayName = "UAC05: keyboard operation moves focus and activates triggers")]
    [Trait(Spec.UAC, "05")]
    [Given("an Accordion with three triggers and a Collapsible with one")]
    [When("ArrowDown, ArrowUp, Home, End, Enter and Space are pressed on the triggers")]
    [Then("focus moves to the expected trigger, Enter and Space activate, and Space does not scroll the page")]
    public void UAC05_KeyboardOperation()
    {
        Case("05").Action.ShouldContain("ArrowDown");

        // Intended: trigger.Focus(); trigger.KeyDown(ArrowDown); focused trigger id should be the next item's;
        //           Space activation should be accompanied by a prevented default (no scroll).
        PendingSeam.Missing(SeamMissing);
    }

    [Fact(Skip = SeamMissing, DisplayName = "UAC06: one shared behavior drives both components identically")]
    [Trait(Spec.UAC, "06")]
    [Given("Collapsible and one Accordion item reduced over the same shared disclosure behavior")]
    [When("the same open/close event script runs on both")]
    [Then("both produce the identical state sequence and identical effect lists, proving one behavior with local rendering")]
    public void UAC06_SharedBehaviorParity()
    {
        Case("06").Expects.ShouldContain("identical state sequence");

        // Intended: var left = Script(behavior); var right = Script(behavior);
        //           left.States.ShouldBe(right.States); left.Effects.ShouldBe(right.Effects);
        PendingSeam.Missing(SeamMissing);
    }

    [Fact(Skip = SeamMissing, DisplayName = "UAC07: an unpaired content child is reported instead of thrown")]
    [Trait(Spec.UAC, "07")]
    [Given("a Collapsible whose content renders without a trigger")]
    [When("the component renders")]
    [Then("it reports interaction.pilot.unpaired-child, renders the content without an interactive affordance and does not throw")]
    public void UAC07_UnpairedChildIsReported()
    {
        Case("07").Expects.ShouldContain("unpaired-child");

        // Intended: Should.NotThrow(() => Ctx.Render<Collapsible>(...content only...));
        //           diagnostics.ShouldContain(d => d.Code == "interaction.pilot.unpaired-child");
        PendingSeam.Missing(SeamMissing);
    }
}
