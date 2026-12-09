using LowlandTech.Components.Tests.Refinement;

using IUseCase = LowlandTech.Components.Tests.Refinement.IUseCase;

namespace LowlandTech.Components.Tests.SPEC1086.InteractionKernel.US01.Transitions.UseCases;

/// <summary>
/// Test-side use case for CPKG0026-US01-SC01. It performs one arrangement and one
/// invocation (seven reduction probes) and captures the typed observations the
/// scenario asserts.
/// </summary>
/// <remarks>
/// The behavior under test is <see cref="DisclosureKernelDummy"/>, a TEMPORARY stand-in for
/// <c>LowlandTech.Components.Core.Interaction</c>. Implementation deletes the dummy and binds
/// <see cref="TypedTransitionUseCase"/> to <c>IInteractionBehavior&lt;TState&gt;</c>; every captured
/// observation keeps its shape, because the dummy mirrors the intended contract exactly
/// (state, named event, status, ordered data-only effects, diagnostic code).
/// This use case delivers the <b>local behavior layer only</b>; it never starts an application
/// transition. The application seam stays CPKG0023-0025 (<c>ITransitionClient</c>/<c>TransitionTrigger</c>).
/// </remarks>
public sealed class TypedTransitionUseCase : IUseCase
{
    public const string ExpectedContractNamespace = "LowlandTech.Components.Core.Interaction";

    private readonly DummyDisclosureBehavior behavior = new();
    private readonly ThrowingDisclosureBehavior throwing = new();

    public IReadOnlyList<ResultCase> ResultCases { get; private set; } = [];

    public IReadOnlyList<TransitionObservation> Observations { get; private set; } = [];

    public bool ReductionIsDeterministic { get; private set; }

    public ContractBoundary Boundary { get; private set; } = new(string.Empty, [], true);

    public TransitionObservation Observation(string uac) => Observations.Single(x => x.Uac == uac);

    public Task ArrangeAsync() => Task.CompletedTask;

    public Task InvokeAsync()
    {
        var collapsed = new DisclosureState(IsOpen: false);
        var expanded = new DisclosureState(IsOpen: true);
        var lockedGroup = new DisclosureState(IsOpen: true, Collapsible: false);

        var first = behavior.Reduce(collapsed, new DisclosureEvent.Toggle());
        var firstRepeat = behavior.Reduce(collapsed, new DisclosureEvent.Toggle());
        ReductionIsDeterministic = Signature(first) == Signature(firstRepeat);

        var refusal = behavior.Reduce(lockedGroup, new DisclosureEvent.Collapse());
        var invalid = behavior.Reduce(collapsed, new DisclosureEvent.Unknown());
        var controlled = behavior.Reduce(expanded, new DisclosureEvent.Toggle());

        string? thrown = null;
        try
        {
            throwing.Reduce(collapsed, new DisclosureEvent.Toggle());
        }
        catch (InvalidOperationException error)
        {
            thrown = error.Message;
        }

        Observations =
        [
            new("01", first.Status, first.State, Names(first.Effects), first.Diagnostic?.Code, null),
            new("02", first.Status, first.State, Names(first.Effects), first.Diagnostic?.Code, null),
            new("03", refusal.Status, refusal.State, Names(refusal.Effects), refusal.Diagnostic?.Code, null),
            new("04", invalid.Status, invalid.State, Names(invalid.Effects), invalid.Diagnostic?.Code, null),
            new("05", InteractionStatus.Invalid, collapsed, [], null, thrown),
            new("06", controlled.Status, controlled.State, Names(controlled.Effects), controlled.Diagnostic?.Code, null),
        ];

        Boundary = new ContractBoundary(
            typeof(IDisclosureBehavior).Namespace ?? string.Empty,
            MentionedNamespaces(),
            !MentionedNamespaces().Any(ns => ns.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)
                || ns.StartsWith("System.Net", StringComparison.Ordinal)));

        ResultCases =
        [
            new("01", Observation("01")),
            new("02", Observation("02").Effects),
            new("03", Observation("03")),
            new("04", Observation("04")),
            new("05", Observation("05").Exception),
            new("06", Observation("06")),
            new("07", Boundary),
        ];

        return Task.CompletedTask;
    }

    private static string Signature(InteractionOutcome outcome)
        => $"{outcome.Status}|{outcome.State.IsOpen}|{string.Join(',', Names(outcome.Effects))}|{outcome.Diagnostic?.Code}";

    private static IReadOnlyList<string> Names(IReadOnlyList<DisclosureEffect> effects) =>
        [.. effects.Select(effect => effect switch
        {
            FocusEffect focus => $"focus:{focus.Target}",
            AnnounceEffect announce => $"announce:{announce.Text}:{(announce.Polite ? "polite" : "assertive")}",
            CallbackEffect callback => $"callback:{callback.Name}:{callback.Value}",
            _ => effect.GetType().Name,
        })];

    private static IReadOnlyList<string> MentionedNamespaces()
    {
        var types = new List<Type> { typeof(DisclosureState), typeof(DisclosureEvent), typeof(InteractionOutcome), typeof(DisclosureEffect) };
        return [.. types.Select(type => type.Namespace ?? string.Empty).Distinct()];
    }
}

public sealed record TransitionObservation(
    string Uac,
    InteractionStatus Status,
    DisclosureState State,
    IReadOnlyList<string> Effects,
    string? Code,
    string? Exception);

public sealed record ContractBoundary(
    string Namespace,
    IReadOnlyList<string> Types,
    bool FrameworkNeutral);
