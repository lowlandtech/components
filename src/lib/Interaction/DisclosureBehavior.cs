namespace LowlandTech.Components.Interaction.Disclosure;

using LowlandTech.Components.Core.Interaction;

/// <summary>
/// The shared disclosure state: the set of open keys, whether several may be open at once, and whether
/// the last open key may be closed.
/// </summary>
/// <param name="OpenItems">The open keys, in the order they were opened.</param>
/// <param name="Multiple">Whether several keys may stay open at the same time.</param>
/// <param name="Collapsible">Whether the last open key may close.</param>
/// <remarks>
/// Collapsible uses one fixed key with <see cref="Collapsible"/> enabled; Accordion uses one key per
/// item with the group's single/multiple and collapsible rules. Both reduce this behavior, so the rules
/// exist once.
/// </remarks>
public sealed record DisclosureState(IReadOnlyList<string> OpenItems, bool Multiple = false, bool Collapsible = false)
{
    /// <summary>A state with nothing open.</summary>
    /// <param name="multiple">Whether several keys may stay open.</param>
    /// <param name="collapsible">Whether the last open key may close.</param>
    public static DisclosureState Closed(bool multiple = false, bool collapsible = false)
        => new([], multiple, collapsible);

    /// <summary>Whether one key is open.</summary>
    /// <param name="key">The disclosure key.</param>
    public bool IsOpen(string key) => OpenItems.Contains(key, StringComparer.Ordinal);
}

/// <summary>Asks one disclosure key to toggle.</summary>
/// <param name="Key">The disclosure key.</param>
public sealed record DisclosureToggleEvent(string Key) : InteractionEvent("disclosure.toggle")
{
    /// <summary>The stable name of the toggle event.</summary>
    public const string EventName = "disclosure.toggle";
}

/// <summary>
/// The single disclosure behavior shared by Collapsible and Accordion: toggling an open key respects the
/// multiple and collapsible rules, toggling a closed key replaces the others in single mode, and the
/// last open key of a non-collapsible single group refuses to close.
/// </summary>
public sealed class DisclosureBehavior : IInteractionBehavior<DisclosureState>
{
    /// <inheritdoc />
    public InteractionOutcome<DisclosureState> Reduce(DisclosureState state, InteractionEvent @event)
    {
        if (@event is not DisclosureToggleEvent toggle || string.IsNullOrWhiteSpace(toggle.Key))
        {
            return InteractionOutcome<DisclosureState>.Invalid(state, InteractionDiagnostic.UnknownEventCode);
        }

        if (state.IsOpen(toggle.Key))
        {
            if (!state.Multiple && !state.Collapsible)
            {
                return InteractionOutcome<DisclosureState>.Refused(state, InteractionDiagnostic.RefusedCode);
            }

            return InteractionOutcome<DisclosureState>.Transitioned(
                state with { OpenItems = [.. state.OpenItems.Where(key => !string.Equals(key, toggle.Key, StringComparison.Ordinal))] });
        }

        return InteractionOutcome<DisclosureState>.Transitioned(
            state with { OpenItems = state.Multiple ? [.. state.OpenItems, toggle.Key] : [toggle.Key] });
    }
}

