namespace LowlandTech.Components.Core.Interaction;

/// <summary>
/// A named user or host event a local behavior can reduce.
/// </summary>
/// <remarks>
/// A component declares its own typed events by deriving from this record; the
/// <see cref="Name"/> is the stable identity a behavior switches on and a test asserts.
/// An event carries data only: no service, delegate, element reference or DOM handle.
/// </remarks>
public abstract record InteractionEvent
{
    /// <summary>Initializes a named event.</summary>
    /// <param name="name">The stable event name, for example <c>disclosure.toggle</c>.</param>
    protected InteractionEvent(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        Name = name;
    }

    /// <summary>The stable event name.</summary>
    public string Name { get; }
}
