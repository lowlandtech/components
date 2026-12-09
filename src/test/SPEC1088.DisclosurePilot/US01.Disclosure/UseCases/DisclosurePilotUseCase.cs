namespace LowlandTech.Components.Tests.SPEC1088.DisclosurePilot.US01.Disclosure;

/// <summary>
/// Test-side use case for CPKG0028-US01-SC01: Collapsible and Accordion share one disclosure behavior
/// while each keeps its markup, labels, composition and public parameters. Planning inventory only.
/// </summary>
/// <remarks>
/// Production seam (absent today): the CPKG0026 kernel plus the CPKG0027 adapter, consumed by
/// <c>src/lib/Collapsible</c> and <c>src/lib/Accordion</c> through a shared
/// <c>DisclosureBehavior</c> in <c>src/lib/Interaction</c>. Existing semantics that must survive:
/// <list type="bullet">
/// <item>Collapsible: <c>IsOpen</c>/<c>IsOpenChanged</c>, internal <c>Toggle()</c>, slots
/// <c>collapsible</c>/<c>collapsible-trigger</c>/<c>collapsible-content</c> (baseline SPEC1014).</item>
/// <item>Accordion: <c>Type</c> single/multiple, <c>Collapsible</c>, <c>Value</c>/<c>ValueChanged</c>,
/// <c>AccordionState.Toggle/SetOpen/CloseAll/OpenItems</c>, trigger <c>aria-expanded</c>,
/// <c>aria-controls</c>, <c>data-state</c> and arrow/Home/End roving focus (baseline SPEC1000).</item>
/// </list>
/// The pilot adds what Collapsible lacks today — trigger <c>aria-expanded</c>/<c>aria-controls</c>,
/// hidden content when closed, and Enter/Space activation — and moves the shared single/multiple and
/// collapsible rules into one behavior both components reduce. Tabs is deferred: roving focus with
/// activation and an 11 KB trigger is a separate increment and is not accepted scope here.
/// </remarks>
public static class DisclosurePilotUseCase
{
    public enum Category
    {
        Green,
        Blue,
        Red,
    }

    /// <summary>One planned pilot case: the component, the interaction script, and the named observations.</summary>
    public sealed record Case(string Uac, Category Category, string Setup, string Action, string Expects, string Effects);

    /// <summary>Representative components and their accessible baseline.</summary>
    public sealed record ComponentFixture(string Component, string Selector, string Baseline);

    public static ComponentFixture Collapsible() => new(
        "Collapsible",
        "[data-slot='collapsible-trigger']",
        "SPEC1014.Collapsible: click toggles IsOpen and raises IsOpenChanged once");

    public static ComponentFixture Accordion() => new(
        "Accordion",
        "[data-slot='accordion-trigger']",
        "SPEC1000.Accordion: single replaces the open item, multiple adds, arrow keys move focus");

    /// <summary>Expected success, including the alternate success where a second item takes over.</summary>
    public static IReadOnlyList<Case> Green { get; } =
    [
        new("01", Category.Green, "Collapsible closed, ChildContent with trigger and content", "click trigger", "open; IsOpenChanged raised once with true; click again closes with one more callback", "no application transition starts"),
        new("02", Category.Green, "Collapsible closed", "inspect and then open", "trigger carries aria-expanded=false while closed and true when open; aria-controls names the content id; content is inert or hidden while closed", "none"),
        new("03", Category.Green, "Accordion Type=single Collapsible=false, item A open", "activate item B", "B opens, A closes, ValueChanged raised once with B; the same behavior type is used by Collapsible", "none"),
        new("05", Category.Green, "Accordion with three triggers; Collapsible with one", "ArrowDown, ArrowUp, Home, End, Enter and Space", "focus moves to the expected trigger for each key, Enter and Space activate the focused trigger, Space does not scroll", "none"),
        new("06", Category.Green, "Collapsible and one Accordion item over the same shared behavior", "run the same event script on both", "both produce the identical state sequence and identical effect list, proving one shared behavior with local rendering", "none"),
    ];

    /// <summary>Anticipated non-success the contract names deterministically.</summary>
    public static IReadOnlyList<Case> Blue { get; } =
    [
        new("04", Category.Blue, "Accordion Type=single Collapsible=false with item A open", "activate item A", "refused with interaction.event.refused; A stays open, ValueChanged is not raised, no exception", "none"),
    ];

    /// <summary>Invalid or failing conditions with their diagnostic and stop outcome.</summary>
    public static IReadOnlyList<Case> Red { get; } =
    [
        new("07", Category.Red, "Collapsible whose content renders without a trigger", "render", "reports interaction.pilot.unpaired-child, renders the content without interactive affordance and does not throw", "none"),
    ];

    public static IReadOnlyList<Case> All { get; } = [.. Green, .. Blue, .. Red];

    public static Case CaseFor(string uac) => All.Single(x => x.Uac == uac);
}
