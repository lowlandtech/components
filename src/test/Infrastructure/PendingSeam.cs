namespace LowlandTech.Components.Tests.Infrastructure;

/// <summary>
/// Marks a refined UAC whose production seam does not exist yet.
/// </summary>
/// <remarks>
/// A refinement scenario keeps each scoped UAC discoverable as a skipped Fact. The skip
/// annotation names the missing behavior; this helper keeps the body of that Fact compiling
/// and makes an accidental un-skip fail with the same concrete reason instead of silently
/// passing. Remove the helper call when the UAC's production seam lands.
/// </remarks>
public static class PendingSeam
{
    public static void Missing(string todo) => throw new NotSupportedException(todo);
}
