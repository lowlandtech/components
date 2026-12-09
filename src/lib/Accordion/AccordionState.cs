namespace LowlandTech.Components;

using LowlandTech.Components.Core.Interaction;
using LowlandTech.Components.Interaction;
using LowlandTech.Components.Interaction.Disclosure;

/// <summary>
/// The open-item state of an accordion group. It delegates the single/multiple and collapsible rules to
/// the shared <see cref="DisclosureBehavior"/> and keeps the published surface the components use.
/// </summary>
public class AccordionState
{
    private readonly DisclosureBehavior behavior = new();
    private DisclosureState state = DisclosureState.Closed();

    /// <summary>The group mode: <c>single</c> or <c>multiple</c>.</summary>
    public string Type { get; set; } = "single";

    /// <summary>Whether the last open item may close.</summary>
    public bool Collapsible { get; set; }

    /// <summary>Raised once per transitioned change.</summary>
    public event Action? OnChange;

    /// <summary>Raised with the outcome diagnostic when a change is refused or invalid.</summary>
    public event Action<InteractionDiagnostic>? OnDiagnostic;

    /// <summary>Whether one item value is open.</summary>
    /// <param name="value">The item value.</param>
    public bool IsOpen(string value) => state.IsOpen(value);

    /// <summary>Toggles one item value under the group rules.</summary>
    /// <param name="value">The item value.</param>
    public void Toggle(string value)
    {
        var outcome = behavior.Reduce(Current(), new DisclosureToggleEvent(value));

        if (!outcome.HasTransitioned)
        {
            if (outcome.Diagnostic is { } refusal)
            {
                OnDiagnostic?.Invoke(refusal);
            }

            return;
        }

        state = outcome.State;
        OnChange?.Invoke();
    }

    /// <summary>Opens one item value under the group rules.</summary>
    /// <param name="value">The item value.</param>
    public void SetOpen(string value)
    {
        if (state.IsOpen(value))
        {
            return;
        }

        var outcome = behavior.Reduce(Current(), new DisclosureToggleEvent(value));

        if (outcome.HasTransitioned)
        {
            state = outcome.State;
            OnChange?.Invoke();
        }
    }

    /// <summary>Closes every open item.</summary>
    public void CloseAll()
    {
        if (state.OpenItems.Count == 0)
        {
            return;
        }

        state = state with { OpenItems = [] };
        OnChange?.Invoke();
    }

    /// <summary>The open item values.</summary>
    public IReadOnlySet<string> OpenItems => state.OpenItems.ToHashSet(StringComparer.Ordinal);

    private DisclosureState Current() => state with { Multiple = !string.Equals(Type, "single", StringComparison.Ordinal), Collapsible = Collapsible };
}



