using LowlandTech.Components.Core.Interaction;
using LowlandTech.Components.Tests.Refinement;

using IUseCase = LowlandTech.Components.Tests.Refinement.IUseCase;

namespace LowlandTech.Components.Tests.CPKG0026.InteractionKernel.US01.Transitions.UseCases;

/// <summary>
/// Test-side use case for CPKG0026-US01-SC01. It performs one arrangement and one invocation
/// (seven reduction probes) against the production <see cref="IInteractionBehavior{TState}"/> contract
/// and captures the typed observations the scenario asserts.
/// </summary>
/// <remarks>
/// This use case delivers the <b>local behavior layer only</b>; it never starts an application
/// transition. The application seam stays CPKG0023-0025 (<c>ITransitionClient</c>/<c>TransitionTrigger</c>).
/// The disclosure behavior and its state are test-side fixtures; the contract under test is production code.
/// </remarks>
public sealed class TypedTransitionUseCase : IUseCase
{
    /// <summary>The production namespace the interaction contract must live in.</summary>
    public const string ExpectedContractNamespace = "LowlandTech.Components.Core.Interaction";

    private readonly DisclosureBehaviorFixture behavior = new();
    private readonly ThrowingDisclosureBehavior throwing = new();

    /// <inheritdoc />
    public IReadOnlyList<ResultCase> ResultCases { get; private set; } = [];

    /// <summary>The captured transition observations, one per criterion that reduces.</summary>
    public IReadOnlyList<TransitionObservation> Observations { get; private set; } = [];

    /// <summary>Whether two reductions of the same state and event produced the same outcome.</summary>
    public bool ReductionIsDeterministic { get; private set; }

    /// <summary>The production contract boundary.</summary>
    public ContractBoundary Boundary { get; private set; } = new(string.Empty, [], true);

    /// <summary>The observation captured for one acceptance criterion.</summary>
    /// <param name="uac">The criterion identity.</param>
    public TransitionObservation Observation(string uac) => Observations.Single(x => x.Uac == uac);

    /// <inheritdoc />
    public Task ArrangeAsync() => Task.CompletedTask;

    /// <inheritdoc />
    public Task InvokeAsync()
    {
        var collapsed = new DisclosureState(IsOpen: false);
        var expanded = new DisclosureState(IsOpen: true);
        var lockedGroup = new DisclosureState(IsOpen: true, Collapsible: false);

        var first = behavior.Reduce(collapsed, new DisclosureToggle());
        var firstRepeat = behavior.Reduce(collapsed, new DisclosureToggle());
        ReductionIsDeterministic = Signature(first) == Signature(firstRepeat);

        var refusal = behavior.Reduce(lockedGroup, new DisclosureCollapse());
        var invalid = behavior.Reduce(collapsed, new DisclosureUnpublished());
        var controlled = behavior.Reduce(expanded, new DisclosureToggle());

        string? thrown = null;
        try
        {
            throwing.Reduce(collapsed, new DisclosureToggle());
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

        Boundary = ContractBoundary.For(typeof(IInteractionBehavior<>));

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

    private static string Signature(InteractionOutcome<DisclosureState> outcome)
        => $"{outcome.Status}|{outcome.State.IsOpen}|{string.Join(',', Names(outcome.Effects))}|{outcome.Diagnostic?.Code}";

    private static IReadOnlyList<string> Names(IReadOnlyList<InteractionEffect> effects) =>
        [.. effects.Select(effect => effect switch
        {
            FocusEffect focus => $"focus:{focus.Target}",
            AnnounceEffect announce => $"announce:{announce.Text}:{Politeness(announce.Politeness)}",
            CallbackEffect callback => $"callback:{callback.Name}:{Value(callback.Value)}",
            _ => effect.GetType().Name,
        })];

    private static string Politeness(AnnouncementPoliteness politeness)
        => politeness == AnnouncementPoliteness.Polite ? "polite" : "assertive";

    private static string Value(object? value) => value switch
    {
        null => "null",
        bool flag => flag ? "true" : "false",
        _ => Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture) ?? "null",
    };
}

/// <summary>One captured reduction observation.</summary>
/// <param name="Uac">The criterion identity.</param>
/// <param name="Status">The reported status.</param>
/// <param name="State">The reported state.</param>
/// <param name="Effects">The reported effect names, in order.</param>
/// <param name="Code">The diagnostic code, when reported.</param>
/// <param name="Exception">The exception message, when the behavior threw.</param>
public sealed record TransitionObservation(
    string Uac,
    InteractionStatus Status,
    DisclosureState State,
    IReadOnlyList<string> Effects,
    string? Code,
    string? Exception);

/// <summary>The framework-neutrality boundary of the production contract.</summary>
/// <param name="Namespace">The namespace the contract lives in.</param>
/// <param name="References">The referenced assembly names of the contract assembly.</param>
/// <param name="FrameworkNeutral">Whether no Blazor or HTTP assembly is referenced.</param>
public sealed record ContractBoundary(
    string Namespace,
    IReadOnlyList<string> References,
    bool FrameworkNeutral)
{
    /// <summary>Builds the boundary for the assembly that declares a contract type.</summary>
    /// <param name="contractType">A type from the contract to inspect.</param>
    public static ContractBoundary For(Type contractType)
    {
        var assembly = contractType.Assembly;
        var references = assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();

        var neutral = !references.Any(name =>
            name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal)
            || string.Equals(name, "System.Net.Http", StringComparison.Ordinal));

        return new ContractBoundary(typeof(InteractionEvent).Namespace ?? string.Empty, references, neutral);
    }
}
