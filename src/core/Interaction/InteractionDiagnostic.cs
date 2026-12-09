namespace LowlandTech.Components.Core.Interaction;

/// <summary>
/// A stable, inspectable reason why a reduction did not transition.
/// </summary>
/// <param name="Code">The stable diagnostic code, for example <c>interaction.event.refused</c>.</param>
/// <param name="Message">An optional human-readable detail that is not used for branching.</param>
public sealed record InteractionDiagnostic(string Code, string Message = "")
{
    /// <summary>The event is not part of the behavior's contract, or its input is not usable.</summary>
    public const string UnknownEventCode = "interaction.event.unknown";

    /// <summary>The behavior knows the event but a rule forbids the change.</summary>
    public const string RefusedCode = "interaction.event.refused";
}
