using LowlandTech.Components.Tests.Refinement;

using IUseCase = LowlandTech.Components.Tests.Refinement.IUseCase;

namespace LowlandTech.Components.Tests.CPKG0027.BehaviorHost.US01.Lifecycle.UseCases;

/// <summary>
/// Test-side use case for CPKG0027-US01-SC01. It drives <see cref="DisclosureTestHost"/> — a
/// TEMPORARY stand-in for the production adapter — through render, dispatch, controlled sync,
/// disposal and effect-failure paths, and captures one typed observation per acceptance criterion.
/// </summary>
/// <remarks>
/// The adapter is the local behavior layer only: it never starts an application transition. A host
/// callback effect is where an application action may be started by the host through the existing
/// CPKG0023-0025 seam. <see cref="DisclosureTestHost"/> is the retained derived test host; at
/// implementation it derives from <c>InteractionComponentBase&lt;TState&gt;</c> and the probes and
/// observations here stay unchanged for post-delivery verification.
/// </remarks>
public sealed class BehaviorLifecycleUseCase : IUseCase, IDisposable
{
    private readonly List<BunitContext> contexts = [];

    public IReadOnlyList<ResultCase> ResultCases { get; private set; } = [];

    public IReadOnlyList<LifecycleObservation> Observations { get; private set; } = [];

    public LifecycleObservation Observation(string uac) => Observations.Single(x => x.Uac == uac);

    public Task ArrangeAsync() => Task.CompletedTask;

    public async Task InvokeAsync()
    {
        Observations =
        [
            InitialRender(),
            Dispatch(),
            EffectRouting(),
            ControlledSync(),
            await DisposalCancelsAsync(),
            StaleCompletion(),
            RunnerFailure(),
        ];

        ResultCases = [.. Observations.Select(observation => new ResultCase(observation.Uac, observation))];
        await Task.Yield();
    }

    private BunitContext NewContext()
    {
        var context = new BunitContext { JSInterop = { Mode = JSRuntimeMode.Loose } };
        contexts.Add(context);
        return context;
    }

    private LifecycleObservation InitialRender()
    {
        var cut = NewContext().Render<DisclosureTestHost>();
        return Capture("01", cut, [], []);
    }

    private LifecycleObservation Dispatch()
    {
        var changes = new List<bool>();
        var cut = NewContext().Render<DisclosureTestHost>(parameters => parameters
            .Add(host => host.StateChanged, value => changes.Add(value)));

        cut.Find("[data-slot='disclosure-trigger']").Click();

        return Capture("02", cut, [], changes);
    }

    private LifecycleObservation EffectRouting()
    {
        var calls = new List<string>();
        var cut = NewContext().Render<DisclosureTestHost>(parameters => parameters
            .Add(host => host.Runner, (effect, _) =>
            {
                calls.Add($"{effect.Kind}:{effect.Target}");
                return Task.CompletedTask;
            }));

        cut.Find("[data-slot='disclosure-trigger']").Click();

        return Capture("03", cut, calls, []);
    }

    private LifecycleObservation ControlledSync()
    {
        var changes = new List<bool>();
        var cut = NewContext().Render<DisclosureTestHost>(parameters => parameters
            .Add(host => host.State, true)
            .Add(host => host.StateChanged, value => changes.Add(value)));

        return Capture("04", cut, [], changes);
    }

    private async Task<LifecycleObservation> DisposalCancelsAsync()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken observed = default;

        var changes = new List<bool>();
        var cut = NewContext().Render<DisclosureTestHost>(parameters => parameters
            .Add(host => host.StateChanged, value => changes.Add(value))
            .Add(host => host.Runner, async (_, token) =>
            {
                observed = token;
                entered.TrySetResult();
                await gate.Task;
            }));

        var click = cut.Find("[data-slot='disclosure-trigger']").ClickAsync();
        await entered.Task;
        await cut.Instance.DisposeAsync();
        gate.SetResult();

        try
        {
            await click;
        }
        catch (OperationCanceledException)
        {
            // Expected: the dispatch observed the cancellation.
        }

        return new LifecycleObservation(
            "05",
            null,
            cut.Instance.ReduceCalls,
            changes.Count,
            [],
            [],
            cut.Instance.LastEvent,
            TokenCancelled: observed.IsCancellationRequested);
    }

    private LifecycleObservation StaleCompletion()
    {
        var diagnostics = new List<string>();
        var cut = NewContext().Render<DisclosureTestHost>(parameters => parameters
            .Add(host => host.OnDiagnostic, diagnostics.Add));

        cut.Find("[data-slot='disclosure-trigger']").Click();
        var current = cut.Instance.PendingCorrelation;
        cut.Instance.CompleteLate("dispatch-that-already-completed");

        return Capture("06", cut, [], [], diagnostics, current);
    }

    private LifecycleObservation RunnerFailure()
    {
        var diagnostics = new List<string>();
        var cut = NewContext().Render<DisclosureTestHost>(parameters => parameters
            .Add(host => host.OnDiagnostic, diagnostics.Add)
            .Add(host => host.Runner, (effect, _) => effect.Kind == "focus"
                ? Task.FromException(new InvalidOperationException("focus runner failed"))
                : Task.CompletedTask));

        cut.Find("[data-slot='disclosure-trigger']").Click();

        return Capture("07", cut, [], [], diagnostics);
    }

    private static LifecycleObservation Capture(
        string uac,
        IRenderedComponent<DisclosureTestHost> cut,
        IReadOnlyList<string> runnerCalls,
        IReadOnlyList<bool> changes,
        IReadOnlyList<string>? diagnostics = null,
        string? correlation = null)
        => new(
            uac,
            cut.Find("[data-slot='disclosure']").GetAttribute("data-state"),
            cut.Instance.ReduceCalls,
            changes.Count,
            runnerCalls,
            diagnostics ?? [],
            cut.Instance.LastEvent,
            Correlation: correlation);

    public void Dispose()
    {
        foreach (var context in contexts)
        {
            context.Dispose();
        }
    }
}

public sealed record LifecycleObservation(
    string Uac,
    string? DataState,
    int ReduceCalls,
    int ChangeCount,
    IReadOnlyList<string> RunnerCalls,
    IReadOnlyList<string> Diagnostics,
    string? LastEvent,
    bool TokenCancelled = false,
    string? Correlation = null);
