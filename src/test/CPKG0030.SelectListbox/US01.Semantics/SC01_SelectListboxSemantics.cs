namespace LowlandTech.Components.Tests.CPKG0030.SelectListbox.US01.Semantics;

/// <summary>
/// CPKG0030-US01-SC01 — the Select popup exposes listbox semantics and a keyboard selection path.
///
/// Story-editor found that a keyboard user could focus, press Enter and arrows and still not select a
/// value: the rows carried no <c>role="option"</c>, the popup was not a listbox, and nothing moved the
/// active option. This scenario renders the real <c>PopoverProvider</c> so the portal markup is the
/// product markup, then proves the semantics and the keyboard path.
/// </summary>
[Trait(Spec.SPEC, "CPKG0030")]
[Trait(Spec.US, "01")]
[Trait(Spec.SC, "01")]
[UserStory("01", "The Select popup exposes listbox semantics and a keyboard selection path")]
public class SC01_SelectListboxSemantics : ViewScenario
{
    private IRenderedComponent<SelectListboxHarness> RenderHarness(
        bool open = false,
        string? initialValue = null,
        Action<string?>? selected = null)
        => Ctx.Render<SelectListboxHarness>(parameters => parameters
            .Add(x => x.Open, open)
            .Add(x => x.InitialValue, initialValue)
            .Add(x => x.Selected, selected));

    [Fact(DisplayName = "UAC01: the trigger is a focusable combobox that reports its listbox")]
    [Trait(Spec.UAC, "01")]
    [Given("a closed Select with a trigger")]
    [When("the closed trigger renders")]
    [Then("it is a button with role=combobox, aria-haspopup=listbox, aria-expanded=false and an aria-controls id")]
    public void UAC01_TriggerIsCombobox()
    {
        var cut = RenderHarness();

        var trigger = cut.Find("[data-slot='select-trigger']");
        trigger.TagName.ShouldBe("BUTTON");
        trigger.GetAttribute("role").ShouldBe("combobox");
        trigger.GetAttribute("aria-haspopup").ShouldBe("listbox");
        trigger.GetAttribute("aria-expanded").ShouldBe("false");
        trigger.GetAttribute("aria-controls").ShouldNotBeNullOrWhiteSpace();
    }

    [Fact(DisplayName = "UAC02: the popup is a listbox and its rows are options that report selection")]
    [Trait(Spec.UAC, "02")]
    [Given("an open Select whose value is the second option")]
    [When("the popup renders in the provider portal")]
    [Then("the popup has role=listbox and each row has role=option with aria-selected matching the value")]
    public void UAC02_PopupIsListboxWithOptions()
    {
        var cut = RenderHarness(open: true, initialValue: "b");

        var listbox = cut.Find("[data-slot='select-content']");
        listbox.GetAttribute("role").ShouldBe("listbox");
        listbox.Id.ShouldNotBeNullOrWhiteSpace();
        cut.Find("[data-slot='select-trigger']").GetAttribute("aria-controls").ShouldBe(listbox.Id);

        var options = cut.FindAll("[data-slot='select-content'] [data-slot='select-item']");
        options.Count.ShouldBe(2);
        options[0].GetAttribute("role").ShouldBe("option");
        options[1].GetAttribute("role").ShouldBe("option");
        options[0].GetAttribute("aria-selected").ShouldBe("false");
        options[1].GetAttribute("aria-selected").ShouldBe("true");
    }

    [Fact(DisplayName = "UAC03: ArrowDown then Enter selects a value with no pointer")]
    [Trait(Spec.UAC, "03")]
    [Given("a closed Select with two options")]
    [When("the trigger receives ArrowDown and then Enter")]
    [Then("the popup opens on an active option and Enter selects it and closes the popup")]
    public void UAC03_KeyboardSelection()
    {
        string? selected = null;
        var cut = RenderHarness(selected: value => selected = value);

        cut.Find("[data-slot='select-trigger']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        cut.Instance.Select.IsOpen.ShouldBeTrue();
        cut.Find("[data-slot='select-trigger']").GetAttribute("aria-expanded").ShouldBe("true");
        cut.Find("[data-slot='select-trigger']").GetAttribute("aria-activedescendant").ShouldNotBeNullOrWhiteSpace();

        cut.Find("[data-slot='select-trigger']").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        selected.ShouldBe("a");
        cut.Instance.Select.Value.ShouldBe("a");
        cut.Instance.Select.IsOpen.ShouldBeFalse();
        cut.Find("[data-slot='select-trigger']").GetAttribute("aria-expanded").ShouldBe("false");
    }

    [Fact(DisplayName = "UAC04: ArrowDown moves the active option, so Enter selects the next one")]
    [Trait(Spec.UAC, "04")]
    [Given("an open Select whose value is the first option")]
    [When("the trigger receives ArrowDown and then Enter")]
    [Then("the second option becomes active and Enter selects it")]
    public void UAC04_ArrowMovesActiveOption()
    {
        string? selected = null;
        var cut = RenderHarness(open: true, initialValue: "a", selected: value => selected = value);

        var first = cut.Find("[data-slot='select-trigger']").GetAttribute("aria-activedescendant");
        cut.Find("[data-slot='select-trigger']").KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        var second = cut.Find("[data-slot='select-trigger']").GetAttribute("aria-activedescendant");

        second.ShouldNotBe(first);

        cut.Find("[data-slot='select-trigger']").KeyDown(new KeyboardEventArgs { Key = "Enter" });

        selected.ShouldBe("b");
    }

    [Fact(DisplayName = "UAC05: Escape closes the popup without changing the value")]
    [Trait(Spec.UAC, "05")]
    [Given("an open Select whose value is the first option")]
    [When("the trigger receives Escape")]
    [Then("the popup closes and the value is unchanged")]
    public void UAC05_EscapeClosesWithoutChangingValue()
    {
        string? selected = null;
        var cut = RenderHarness(open: true, initialValue: "a", selected: value => selected = value);

        cut.Find("[data-slot='select-trigger']").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        cut.Instance.Select.IsOpen.ShouldBeFalse();
        cut.Instance.Select.Value.ShouldBe("a");
        selected.ShouldBeNull();
    }

}

