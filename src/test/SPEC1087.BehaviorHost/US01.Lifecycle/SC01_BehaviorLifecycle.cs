using LowlandTech.Components.Tests.Refinement;
using LowlandTech.Components.Tests.SPEC1087.BehaviorHost.US01.Lifecycle.UseCases;

namespace LowlandTech.Components.Tests.SPEC1087.BehaviorHost.US01.Lifecycle;

/// <summary>
/// CPKG0027-US01-SC01. One Given and one When run once, then one Fact per acceptance
/// criterion asserts a captured observation of the adapter lifecycle.
/// </summary>
[Trait(Spec.SPEC, "1087")]
[Trait(Spec.US, "01")]
[Trait(Spec.SC, "01")]
[UserStory("01", "A Blazor adapter drives a typed behavior through its lifecycle and routes its effects")]
public sealed class SC01_BehaviorLifecycle(ScenarioFixture<BehaviorLifecycleUseCase> fixture)
    : UseCaseScenario<BehaviorLifecycleUseCase>(fixture)
{
    private const string SeamMissing =
        "TODO: src/lib/Interaction has no InteractionComponentBase<TState> or IInteractionEffectRunner; this scenario still renders the temporary DummyDisclosureHost in the UseCases folder";

    protected override Task GivenAsync() => UseCase.ArrangeAsync();

    protected override Task WhenAsync() => UseCase.InvokeAsync();

    [Fact(Skip = SeamMissing, DisplayName = "UAC01: the first render reflects the behavior default without a transition")]
    [Trait(Spec.UAC, "01")]
    public void UAC01_InitialRenderUsesBehaviorDefault()
    {
        Result.Observation("01").DataState.ShouldBe("closed");
        Result.Observation("01").ReduceCalls.ShouldBe(0);
    }

    [Fact(Skip = SeamMissing, DisplayName = "UAC02: one dispatched event re-renders and reports the next state once")]
    [Trait(Spec.UAC, "02")]
    public void UAC02_DispatchRendersAndNotifiesOnce()
    {
        Result.Observation("02").DataState.ShouldBe("open");
        Result.Observation("02").ReduceCalls.ShouldBe(1);
        Result.Observation("02").ChangeCount.ShouldBe(1);
    }

    [Fact(Skip = SeamMissing, DisplayName = "UAC03: effects reach the injected runner in order and the adapter stays generic")]
    [Trait(Spec.UAC, "03")]
    public void UAC03_EffectsRouteToRunner()
        => Result.Observation("03").RunnerCalls.ShouldBe(
        [
            "focus:disclosure-content",
            "announce:Expanded",
            "callback:IsOpenChanged",
        ]);

    [Fact(Skip = SeamMissing, DisplayName = "UAC04: a controlled state change enters as an event and never overwrites the host")]
    [Trait(Spec.UAC, "04")]
    public void UAC04_ControlledStateSyncsAsEvent()
    {
        Result.Observation("04").LastEvent.ShouldBe("state.sync");
        Result.Observation("04").ChangeCount.ShouldBe(0);
        Result.Observation("04").DataState.ShouldBe("open");
    }

    [Fact(Skip = SeamMissing, DisplayName = "UAC05: disposal cancels the pending effect and blocks its completion")]
    [Trait(Spec.UAC, "05")]
    public void UAC05_DisposalCancelsAndSilencesCompletion()
    {
        Result.Observation("05").TokenCancelled.ShouldBeTrue();
        Result.Observation("05").ChangeCount.ShouldBe(1);
    }

    [Fact(Skip = SeamMissing, DisplayName = "UAC06: a completion for a superseded correlation id is refused as stale")]
    [Trait(Spec.UAC, "06")]
    public void UAC06_StaleCompletionIsRefused()
    {
        Result.Observation("06").Diagnostics.ShouldContain("interaction.effect.stale");
        Result.Observation("06").ChangeCount.ShouldBe(1);
    }

    [Fact(Skip = SeamMissing, DisplayName = "UAC07: a runner failure is reported and never escapes the renderer")]
    [Trait(Spec.UAC, "07")]
    public void UAC07_RunnerFailureIsReported()
    {
        Result.Observation("07").Diagnostics.ShouldContain("interaction.effect.runner-failed");
        Result.Observation("07").DataState.ShouldBe("open");
    }
}
