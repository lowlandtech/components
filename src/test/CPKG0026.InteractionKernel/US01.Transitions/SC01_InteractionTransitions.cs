using LowlandTech.Components.Core.Interaction;
using LowlandTech.Components.Tests.Refinement;
using LowlandTech.Components.Tests.CPKG0026.InteractionKernel.US01.Transitions.UseCases;

namespace LowlandTech.Components.Tests.CPKG0026.InteractionKernel.US01.Transitions;

/// <summary>
/// CPKG0026-US01-SC01. One Given and one When run once, then one Fact per acceptance
/// criterion asserts a captured observation of the typed transition.
/// </summary>
[Trait(Spec.SPEC, "CPKG0026")]
[Trait(Spec.US, "01")]
[Trait(Spec.SC, "01")]
[UserStory("01", "A typed behavior reduces state and event into a next state, effects, refusal or diagnostic")]
public sealed class SC01_InteractionTransitions(ScenarioFixture<TypedTransitionUseCase> fixture)
    : UseCaseScenario<TypedTransitionUseCase>(fixture)
{
    protected override Task GivenAsync() => UseCase.ArrangeAsync();

    protected override Task WhenAsync() => UseCase.InvokeAsync();

    [Fact(DisplayName = "UAC01: the same state and event reduce to the same outcome")]
    [Trait(Spec.UAC, "01")]
    public void UAC01_ReductionIsDeterministic()
        => Result.ReductionIsDeterministic.ShouldBeTrue();

    [Fact(DisplayName = "UAC02: a transition records its focus, announcement and callback effects in order")]
    [Trait(Spec.UAC, "02")]
    public void UAC02_EffectsAreRecordedInOrder()
        => Result.Observation("02").Effects.ShouldBe(
        [
            "focus:disclosure-content",
            "announce:Expanded:polite",
            "callback:IsOpenChanged:true",
        ]);

    [Fact(DisplayName = "UAC03: a forbidden transition is refused with a stable code and no effects")]
    [Trait(Spec.UAC, "03")]
    public void UAC03_RefusalKeepsState()
    {
        Result.Observation("03").Status.ShouldBe(InteractionStatus.Refused);
        Result.Observation("03").Code.ShouldBe("interaction.event.refused");
        Result.Observation("03").State.IsOpen.ShouldBeTrue();
    }

    [Fact(DisplayName = "UAC04: an unpublished event is invalid and leaves the state alone")]
    [Trait(Spec.UAC, "04")]
    public void UAC04_UnknownEventIsInvalid()
    {
        Result.Observation("04").Status.ShouldBe(InteractionStatus.Invalid);
        Result.Observation("04").Code.ShouldBe("interaction.event.unknown");
        Result.Observation("04").State.IsOpen.ShouldBeFalse();
    }

    [Fact(DisplayName = "UAC05: a failing behavior surfaces its exception instead of swallowing it")]
    [Trait(Spec.UAC, "05")]
    public void UAC05_BehaviorExceptionPropagates()
        => Result.Observation("05").Exception.ShouldBe("disclosure behavior failed");

    [Fact(DisplayName = "UAC06: the supplied state decides the direction, not a remembered one")]
    [Trait(Spec.UAC, "06")]
    public void UAC06_HostStateIsAuthoritative()
    {
        Result.Observation("06").Status.ShouldBe(InteractionStatus.Transitioned);
        Result.Observation("06").State.IsOpen.ShouldBeFalse();
        Result.Observation("06").Effects.ShouldBe(["callback:IsOpenChanged:false"]);
    }

    [Fact(DisplayName = "UAC07: the interaction contract stays free of Blazor and HTTP")]
    [Trait(Spec.UAC, "07")]
    public void UAC07_ContractStaysFrameworkNeutral()
    {
        Result.Boundary.FrameworkNeutral.ShouldBeTrue();
        Result.Boundary.Namespace.ShouldBe(TypedTransitionUseCase.ExpectedContractNamespace);
    }
}



