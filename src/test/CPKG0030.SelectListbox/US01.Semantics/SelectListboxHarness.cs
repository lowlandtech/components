using Microsoft.AspNetCore.Components.Rendering;

namespace LowlandTech.Components.Tests.CPKG0030.SelectListbox.US01.Semantics;

/// <summary>
/// Test host for the Select listbox scenario: it renders the real <c>PopoverProvider</c> next to the
/// Select, because the popover content only exists in the provider's portal and the listbox semantics
/// live there. Test-only; no product behaviour is added here.
/// </summary>
public sealed class SelectListboxHarness : ComponentBase
{
    /// <summary>The rendered Select instance, captured through a component reference.</summary>
    public Select Select { get; private set; } = default!;

    /// <summary>Whether the Select starts open.</summary>
    [Parameter]
    public bool Open { get; set; }

    /// <summary>The value the Select starts with.</summary>
    [Parameter]
    public string? InitialValue { get; set; }

    /// <summary>Receives the selected value.</summary>
    [Parameter]
    public Action<string?>? Selected { get; set; }

    /// <summary>Renders the provider and the Select with its trigger and two options.</summary>
    /// <param name="builder">The render tree builder.</param>
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenComponent<PopoverProvider>(0);
        builder.CloseComponent();

        builder.OpenComponent<Select>(1);
        builder.AddAttribute(3, "IsOpen", Open);

        if (InitialValue is not null)
        {
            builder.AddAttribute(4, "Value", InitialValue);
        }

        builder.AddAttribute(5, "ValueChanged", EventCallback.Factory.Create<string?>(this, value => Selected?.Invoke(value)));
        builder.AddAttribute(6, "ChildContent", (RenderFragment)(children =>
        {
            children.OpenComponent<SelectTrigger>(0);
            children.AddAttribute(1, "ChildContent", (RenderFragment)(content => content.AddContent(0, "Status")));
            children.CloseComponent();

            children.OpenComponent<SelectContent>(2);
            children.AddAttribute(3, "ChildContent", (RenderFragment)(list =>
            {
                AddItem(list, 0, "a", "Alpha");
                AddItem(list, 4, "b", "Beta");
            }));
            children.CloseComponent();
        }));
        builder.AddComponentReferenceCapture(7, captured => Select = (Select)captured);
        builder.CloseComponent();
    }

    private static void AddItem(RenderTreeBuilder builder, int sequence, string value, string text)
    {
        builder.OpenComponent<SelectItem>(sequence);
        builder.AddAttribute(sequence + 1, "Value", value);
        builder.AddAttribute(sequence + 2, "Text", text);
        builder.AddAttribute(sequence + 3, "ChildContent", (RenderFragment)(content => content.AddContent(0, text)));
        builder.CloseComponent();
    }
}


