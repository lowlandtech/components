using LowlandTech.Components.Tests.Refinement;
using Microsoft.AspNetCore.Components.Rendering;

using IUseCase = LowlandTech.Components.Tests.Refinement.IUseCase;

namespace LowlandTech.Components.Tests.CPKG0028.DisclosurePilot.US01.Disclosure.UseCases;

/// <summary>
/// Test-side use case for CPKG0028-US01-SC01. It drives the <b>real</b> Collapsible and Accordion
/// components through bUnit and captures the observable pilot behavior: markup wiring, callback
/// sequences, single/multiple and collapsible rules, keyboard activation and the unpaired-child case.
/// </summary>
/// <remarks>
/// The pilot delivers the local disclosure layer only. No application transition starts here; a
/// disclosure transition that needs a document action would leave through a host callback effect and
/// the existing CPKG0023-0025 seam, which is a later scope and is not part of this acceptance.
/// </remarks>
public sealed class DisclosurePilotUseCase : IUseCase, IDisposable
{
    private readonly List<BunitContext> contexts = [];

    public IReadOnlyList<ResultCase> ResultCases { get; private set; } = [];

    public IReadOnlyList<DisclosureObservation> Observations { get; private set; } = [];

    public DisclosureObservation Observation(string uac) => Observations.Single(x => x.Uac == uac);

    public Task ArrangeAsync() => Task.CompletedTask;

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
        var cut = RenderAccordion(values, itemCount: 2, openedIndex: 0);

        cut.FindAll("[data-slot='accordion-trigger']")[1].Click();

        return new DisclosureObservation("03", [.. values.Select(value => value ?? "null")], [Expanded(cut)]);
    }

    private DisclosureObservation SingleAccordionRefusesClose()
    {
        var values = new List<string?>();
        var cut = RenderAccordion(values, itemCount: 2, openedIndex: 0);

        cut.FindAll("[data-slot='accordion-trigger']")[0].Click();

        return new DisclosureObservation("04", [.. values.Select(value => value ?? "null")], [Expanded(cut)]);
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

        var collapsibleChanges = new List<bool>();
        var collapsibleEnter = PressKey(
            RenderCollapsible(collapsibleChanges).Find("[data-slot='collapsible-trigger']"),
            "Enter");

        return new DisclosureObservation(
            "05",
            [.. collapsibleChanges.Select(value => value.ToString())],
            [$"focus-calls:{focusCalls}", Expanded(cut), $"collapsible-enter:{collapsibleEnter}"]);
    }

    private static string PressKey(AngleSharp.Dom.IElement element, string key)
    {
        try
        {
            element.KeyDown(new KeyboardEventArgs { Key = key });
            return "handled";
        }
        catch (Bunit.MissingEventHandlerException)
        {
            return "no-handler";
        }
    }

    private DisclosureObservation SharedBehaviorParity()
    {
        var changes = new List<bool>();
        var collapsible = RenderCollapsible(changes);
        var collapsibleTrigger = collapsible.Find("[data-slot='collapsible-trigger']");
        collapsibleTrigger.Click();
        collapsibleTrigger.Click();

        var values = new List<string?>();
        var accordion = RenderAccordion(values, itemCount: 1, openedIndex: null);
        var accordionTrigger = accordion.Find("[data-slot='accordion-trigger']");
        accordionTrigger.Click();
        accordionTrigger.Click();

        return new DisclosureObservation(
            "06",
            [.. changes.Select(value => value.ToString())],
            [Expanded(accordion), "accordion-values:" + string.Join(',', values.Select(value => value ?? "null"))]);
    }

    private DisclosureObservation UnpairedContent()
    {
        string? thrown = null;
        var triggerCount = 0;

        try
        {
            var cut = NewContext().Render<Collapsible>(parameters => parameters
                .Add(x => x.IsOpen, false)
                .Add(x => x.ChildContent, ContentOnly()));

            triggerCount = cut.FindAll("[data-slot='collapsible-trigger']").Count;
        }
        catch (Exception error)
        {
            thrown = error.GetType().Name;
        }

        return new DisclosureObservation("07", [], [$"unpaired-trigger-count:{triggerCount}"], thrown);
    }

    private IRenderedComponent<Collapsible> RenderCollapsible(List<bool> changes)
        => NewContext().Render<Collapsible>(parameters => parameters
            .Add(x => x.IsOpen, false)
            .Add(x => x.IsOpenChanged, value => changes.Add(value))
            .Add(x => x.ChildContent, TriggerAndContent()));

    private IRenderedComponent<Accordion> RenderAccordion(List<string?> values, int itemCount, int? openedIndex)
    {
        var cut = NewContext().Render<Accordion>(parameters => parameters
            .Add(x => x.Type, "single")
            .Add(x => x.Collapsible, false)
            .Add(x => x.ValueChanged, value => values.Add(value))
            .Add(x => x.ChildContent, Items(itemCount)));

        if (openedIndex is { } open)
        {
            cut.FindAll("[data-slot='accordion-trigger']")[open].Click();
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

    public void Dispose()
    {
        foreach (var context in contexts)
        {
            context.Dispose();
        }
    }
}

public sealed record DisclosureObservation(
    string Uac,
    IReadOnlyList<string> CallbackValues,
    IReadOnlyList<string> Marks,
    string? Exception = null);
