using LowlandTech.Components.Tests.Refinement;
using LowlandTech.Components.Tests.CPKG0028.DisclosurePilot.US01.Disclosure.UseCases;

namespace LowlandTech.Components.Tests.CPKG0028.DisclosurePilot.US01.Disclosure;

/// <summary>
/// CPKG0028-US01-SC01. One Given and one When run once, then one Fact per acceptance
/// criterion asserts a captured observation of the real Collapsible and Accordion components.
/// </summary>
[Trait(Spec.SPEC, "CPKG0028")]
[Trait(Spec.US, "01")]
[Trait(Spec.SC, "01")]
[UserStory("01", "Collapsible and Accordion share one disclosure behavior without losing their accessible markup")]
public sealed class SC01_DisclosurePilot(ScenarioFixture<DisclosurePilotUseCase> fixture)
    : UseCaseScenario<DisclosurePilotUseCase>(fixture)
{
    protected override Task GivenAsync() => UseCase.ArrangeAsync();

    protected override Task WhenAsync() => UseCase.InvokeAsync();

    [Fact(DisplayName = "UAC01: Collapsible click still toggles and reports once")]
    [Trait(Spec.UAC, "01")]
    public void UAC01_CollapsibleToggleParity()
        => Result.Observation("01").CallbackValues.ShouldBe(["True", "False"]);

    [Fact(DisplayName = "UAC02: Collapsible exposes aria-expanded, aria-controls and hides closed content")]
    [Trait(Spec.UAC, "02")]
    public void UAC02_CollapsibleAriaWiring()
    {
        Result.Observation("02").Marks.ShouldContain("aria-expanded:false");
        Result.Observation("02").Marks.ShouldContain("after-open-aria-expanded:true");
        Result.Observation("02").Marks.ShouldNotContain("aria-controls:missing");
        Result.Observation("02").Marks.ShouldNotContain("aria-hidden:missing");
    }

    [Fact(DisplayName = "UAC03: single Accordion replaces the open item through the shared behavior")]
    [Trait(Spec.UAC, "03")]
    public void UAC03_SingleAccordionReplaces()
    {
        Result.Observation("03").CallbackValues.ShouldBe(["b"]);
        Result.Observation("03").Marks.ShouldBe(["expanded:false,true"]);
    }

    [Fact(DisplayName = "UAC04: a non-collapsible single item refuses to close itself")]
    [Trait(Spec.UAC, "04")]
    public void UAC04_SingleAccordionRefusesClose()
    {
        Result.Observation("04").Marks.ShouldBe(["expanded:true,false"]);
        Result.Observation("04").CallbackValues.ShouldBeEmpty();
        Result.Observation("04").Diagnostics.ShouldContain("interaction.event.refused");
    }

    [Fact(DisplayName = "UAC05: keyboard operation moves focus and activates triggers")]
    [Trait(Spec.UAC, "05")]
    public void UAC05_KeyboardOperation()
    {
        Result.Observation("05").Marks.ShouldContain("collapsible-trigger:button:button");
        Result.Observation("05").Marks.ShouldContain("space:native-default");
        Result.Observation("05").Marks.ShouldContain("focus-calls:2");
    }

    [Fact(DisplayName = "UAC06: one shared behavior drives both components identically")]
    [Trait(Spec.UAC, "06")]
    public void UAC06_SharedBehaviorParity()
    {
        Result.Observation("06").CallbackValues.ShouldBe(["True", "False"]);
        Result.Observation("06").Marks.ShouldContain("accordion-values:a,null");
        Result.Observation("06").Marks.ShouldContain("outcome-parity:True");
        Result.Observation("06").Marks.ShouldContain(mark => mark.StartsWith("collapsible-outcomes:", StringComparison.Ordinal) && mark.Contains("effects:", StringComparison.Ordinal));
    }

    [Fact(DisplayName = "UAC07: an unpaired content child is reported instead of thrown")]
    [Trait(Spec.UAC, "07")]
    public void UAC07_UnpairedChildIsReported()
    {
        Result.Observation("07").Exception.ShouldBeNull();
        Result.Observation("07").Marks.ShouldBe(["unpaired-trigger-count:0"]);
        Result.Observation("07").Diagnostics.ShouldContain("interaction.pilot.unpaired-child");
    }
}





