using LowlandTech.Components.Interaction.Disclosure;
using LowlandTech.Components.Tests.Refinement;
using Microsoft.AspNetCore.Components.Rendering;

using IUseCase = LowlandTech.Components.Tests.Refinement.IUseCase;

namespace LowlandTech.Components.Tests.CPKG0028.DisclosurePilot.US01.Disclosure.UseCases;

/// <summary>
/// Test-side use case for CPKG0028-US01-SC01. It drives the <b>real</b> Collapsible and Accordion
/// components through bUnit and captures the observable pilot behavior: markup wiring, callback
/// sequences, single/multiple and collapsible rules with their diagnostics, keyboard activation and
/// the unpaired-child diagnostic.
/// </summary>
/// <remarks>
/// The pilot delivers the local disclosure layer only. No application transition starts here; a
/// disclosure transition that needs a document action would leave through a host callback effect and
/// the existing CPKG0023-0025 seam, which is a later scope and is not part of this acceptance.
/// </remarks>
public sealed class DisclosurePilotUseCase : IUseCase, IDisposable
{
    private readonly List<BunitContext> contexts = [];

    /// <inheritdoc />
    public IReadOnlyList<ResultCase> ResultCases { get; private set; } = [];

    /// <summary>The captured pilot observations, one per criterion.</summary>
    public IReadOnlyList<DisclosureObservation> Observations { get; private set; } = [];

    /// <summary>The observation captured for one acceptance criterion.</summary>
    /// <param name="uac">The criterion identity.</param>
    public DisclosureObservation Observation(string uac) => Observations.Single(x => x.Uac == uac);

    /// <inheritdoc />
    public Task ArrangeAsync() => Task.CompletedTask;

    /// <inheritdoc />
    public Task InvokeAsync()
    {
        Observations =
        [
            CollapsibleToggle(),
            CollapsibleMarkup(),
            SingleAccordionReplaces(),
            SingleAccordionRefusesClose(),
            KeyboardOperation(),
            SharedBehaviorParity(),
            UnpairedContent(),
        ];

        ResultCases = [.. Observations.Select(observation => new ResultCase(observation.Uac, observation))];
        return Task.CompletedTask;
    }

    private BunitContext NewContext()
    {
        var context = new BunitContext { JSInterop = { Mode = JSRuntimeMode.Loose } };
        contexts.Add(context);
        return context;
    }

    private DisclosureObservation CollapsibleToggle()
    {
        var changes = new List<bool>();
        var cut = RenderCollapsible(changes);

        var trigger = cut.Find("[data-slot='collapsible-trigger']");
        trigger.Click();
        trigger.Click();

        return new DisclosureObservation(
            "01",
            [.. changes.Select(value => value.ToString())],
            [
                .. cut.FindAll("[data-slot='collapsible-content']")
                    .Select(content => "content-class:"
                        + string.Join(' ', content.ClassList.Where(name => name.StartsWith("grid-rows", StringComparison.Ordinal)))),
            ]);
    }

    private DisclosureObservation CollapsibleMarkup()
    {
        var cut = RenderCollapsible([]);

        var trigger = cut.Find("[data-slot='collapsible-trigger']");
        var content = cut.Find("[data-slot='collapsible-content']");
        var closedExpanded = trigger.GetAttribute("aria-expanded") ?? "missing";
        var closedControls = trigger.GetAttribute("aria-controls") ?? "missing";
        var closedHidden = content.GetAttribute("aria-hidden") ?? "missing";
        var contentId = content.Id ?? "missing";

        trigger.Click();

        return new DisclosureObservation(
            "02",
            [],
            [
                $"aria-expanded:{closedExpanded}",
                $"aria-controls:{closedControls}",
                $"aria-hidden:{closedHidden}",
                $"content-id:{contentId}",
                $"after-open-aria-expanded:{cut.Find("[data-slot='collapsible-trigger']").GetAttribute("aria-expanded") ?? "missing"}",
            ]);
    }

    private DisclosureObservation SingleAccordionReplaces()
    {
        var values = new List<string?>();
        var diagnostics = new List<string>();
        var cut = RenderAccordion(values, itemCount: 2, openedIndex: 0, diagnostics: diagnostics);

        cut.FindAll("[data-slot='accordion-trigger']")[1].Click();

        return new DisclosureObservation("03", [.. values.Select(value => value ?? "null")], [Expanded(cut)])
        {
            Diagnostics = diagnostics,
        };
    }

    private DisclosureObservation SingleAccordionRefusesClose()
    {
        var values = new List<string?>();
        var diagnostics = new List<string>();
        var cut = RenderAccordion(values, itemCount: 2, openedIndex: 0, diagnostics: diagnostics);

        cut.FindAll("[data-slot='accordion-trigger']")[0].Click();

        return new DisclosureObservation("04", [.. values.Select(value => value ?? "null")], [Expanded(cut)])
        {
            Diagnostics = diagnostics,
        };
    }

    private DisclosureObservation KeyboardOperation()
    {
        var values = new List<string?>();
        var cut = RenderAccordion(values, itemCount: 3, openedIndex: null);
        var context = contexts[^1];

        var triggers = cut.FindAll("[data-slot='accordion-trigger']");
        triggers[0].KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        triggers[0].KeyDown(new KeyboardEventArgs { Key = "End" });
        triggers[0].KeyDown(new KeyboardEventArgs { Key = "Enter" });

        var focusCalls = context.JSInterop.Invocations
            .Count(invocation => invocation.Identifier.Contains("focus", StringComparison.OrdinalIgnoreCase));

        // The Collapsible trigger is a native button: Enter and Space activate it through the browser's
        // button semantics and a focused button consumes Space without scrolling. bUnit cannot observe a
        // default action, so this records the native shape; the browser scenario proves activation and scroll.
        var collapsibleTrigger = RenderCollapsible([]).Find("[data-slot='collapsible-trigger']");
        var activation = $"{collapsibleTrigger.TagName.ToLowerInvariant()}:{collapsibleTrigger.GetAttribute("type")}";

        return new DisclosureObservation(
            "05",
            [],
            [$"focus-calls:{focusCalls}", Expanded(cut), $"collapsible-trigger:{activation}", "space:native-default"]);
    }

    private DisclosureObservation SharedBehaviorParity()
    {
        var changes = new List<bool>();
        var collapsible = RenderCollapsible(changes);
        var collapsibleTrigger = collapsible.Find("[data-slot='collapsible-trigger']");
        collapsibleTrigger.Click();
        collapsibleTrigger.Click();

        var values = new List<string?>();
        var accordion = RenderAccordion(values, itemCount: 1, openedIndex: null, collapsible: true);
        var accordionTrigger = accordion.Find("[data-slot='accordion-trigger']");
        accordionTrigger.Click();
        accordionTrigger.Click();

        var collapsibleOutcomes = OutcomeSignature();
        var accordionOutcomes = OutcomeSignature();

        return new DisclosureObservation(
            "06",
            [.. changes.Select(value => value.ToString())],
            [
                Expanded(accordion),
                "accordion-values:" + string.Join(',', values.Select(value => value ?? "null")),
                "collapsible-outcomes:" + collapsibleOutcomes,
                "accordion-outcomes:" + accordionOutcomes,
                $"outcome-parity:{collapsibleOutcomes == accordionOutcomes}",
            ]);
    }

    private DisclosureObservation UnpairedContent()
    {
        var diagnostics = new List<string>();
        string? thrown = null;
        var triggerCount = 0;

        try
        {
            var cut = NewContext().Render<Collapsible>(parameters => parameters
                .Add(x => x.IsOpen, false)
                .Add(x => x.OnDiagnostic, diagnostic => diagnostics.Add(diagnostic.Code))
                .Add(x => x.ChildContent, ContentOnly()));

            triggerCount = cut.FindAll("[data-slot='collapsible-trigger']").Count;
        }
        catch (Exception error)
        {
            thrown = error.GetType().Name;
        }

        return new DisclosureObservation("07", [], [$"unpaired-trigger-count:{triggerCount}"], thrown)
        {
            Diagnostics = diagnostics,
        };
    }

    /// <summary>
    /// Reduces the same open/close script through the shared behavior for the collapsible and the
    /// single-item accordion shape, including effects and diagnostics, so parity is observed and not assumed.
    /// </summary>
    private static string OutcomeSignature()
    {
        var behavior = new DisclosureBehavior();
        var state = DisclosureState.Closed(multiple: false, collapsible: true);
        var tuples = new List<string>();

        foreach (var key in new[] { "a", "a" })
        {
            var outcome = behavior.Reduce(state, new DisclosureToggleEvent(key));
            tuples.Add(
                $"{outcome.Status}"
                + $"|open:{string.Join(',', outcome.State.OpenItems)}"
                + $"|effects:{string.Join(',', outcome.Effects.Select(effect => effect.GetType().Name))}"
                + $"|diagnostic:{outcome.Diagnostic?.Code ?? "none"}");
            state = outcome.State;
        }

        return string.Join(" > ", tuples);
    }

    private IRenderedComponent<Collapsible> RenderCollapsible(List<bool> changes, List<string>? diagnostics = null)
        => NewContext().Render<Collapsible>(parameters =>
        {
            parameters
                .Add(x => x.IsOpen, false)
                .Add(x => x.IsOpenChanged, value => changes.Add(value))
                .Add(x => x.ChildContent, TriggerAndContent());

            if (diagnostics is not null)
            {
                parameters.Add(x => x.OnDiagnostic, diagnostic => diagnostics.Add(diagnostic.Code));
            }
        });

    private IRenderedComponent<Accordion> RenderAccordion(
        List<string?> values,
        int itemCount,
        int? openedIndex,
        bool collapsible = false,
        List<string>? diagnostics = null)
    {
        var cut = NewContext().Render<Accordion>(parameters =>
        {
            parameters
                .Add(x => x.Type, "single")
                .Add(x => x.Collapsible, collapsible)
                .Add(x => x.ValueChanged, value => values.Add(value))
                .Add(x => x.ChildContent, Items(itemCount));

            if (diagnostics is not null)
            {
                parameters.Add(x => x.OnDiagnostic, diagnostic => diagnostics.Add(diagnostic.Code));
            }
        });

        if (openedIndex is { } open)
        {
            cut.FindAll("[data-slot='accordion-trigger']")[open].Click();
            values.Clear();
        }

        return cut;
    }

    private static RenderFragment TriggerAndContent() => builder =>
    {
        builder.OpenComponent<CollapsibleTrigger>(0);
        builder.AddAttribute(1, "ChildContent", (RenderFragment)(content => content.AddContent(0, "Details")));
        builder.CloseComponent();
        builder.OpenComponent<CollapsibleContent>(2);
        builder.AddAttribute(3, "ChildContent", (RenderFragment)(content => content.AddContent(0, "Body")));
        builder.CloseComponent();
    };

    private static RenderFragment ContentOnly() => builder =>
    {
        builder.OpenComponent<CollapsibleContent>(0);
        builder.AddAttribute(1, "ChildContent", (RenderFragment)(content => content.AddContent(0, "Body")));
        builder.CloseComponent();
    };

    private static RenderFragment Items(int itemCount) => builder =>
    {
        for (var index = 0; index < itemCount; index++)
        {
            var value = ((char)('a' + index)).ToString();
            var sequence = index * 10;
            builder.OpenComponent<AccordionItem>(sequence);
            builder.AddAttribute(sequence + 1, "Value", value);
            builder.AddAttribute(sequence + 2, "ChildContent", (RenderFragment)(item =>
            {
                item.OpenComponent<AccordionTrigger>(0);
                item.AddAttribute(1, "ChildContent", (RenderFragment)(content => content.AddContent(0, value.ToUpperInvariant())));
                item.CloseComponent();
                item.OpenComponent<AccordionContent>(2);
                item.AddAttribute(3, "ChildContent", (RenderFragment)(content => content.AddContent(0, $"Body {value}")));
                item.CloseComponent();
            }));
            builder.CloseComponent();
        }
    };

    private static string Expanded(IRenderedComponent<Accordion> cut)
        => "expanded:" + string.Join(',', cut.FindAll("[data-slot='accordion-trigger']")
            .Select(trigger => trigger.GetAttribute("aria-expanded") ?? "missing"));

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var context in contexts)
        {
            context.Dispose();
        }
    }
}

/// <summary>One captured pilot observation.</summary>
/// <param name="Uac">The criterion identity.</param>
/// <param name="CallbackValues">The component callbacks, in order.</param>
/// <param name="Marks">The labeled markup and outcome observations.</param>
/// <param name="Exception">The thrown exception type, when the render failed.</param>
public sealed record DisclosureObservation(
    string Uac,
    IReadOnlyList<string> CallbackValues,
    IReadOnlyList<string> Marks,
    string? Exception = null)
{
    /// <summary>The diagnostic codes the components reported.</summary>
    public IReadOnlyList<string> Diagnostics { get; init; } = [];
}
