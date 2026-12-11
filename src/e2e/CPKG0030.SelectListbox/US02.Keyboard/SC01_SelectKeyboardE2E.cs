namespace LowlandTech.Components.E2E.CPKG0030.SelectListbox.US02.Keyboard;

/// <summary>
/// CPKG0030-US01-SC01 browser acceptance for the Select keyboard path.
///
/// bUnit dispatches key events itself, so it cannot observe a focused button's synthesised click.
/// These facts drive the control the way story-editor did — focus the trigger, then press keys —
/// and prove the popup opens, the options are reachable and a value is selected.
/// </summary>
[Trait(Spec.SPEC, "CPKG0030")]
[Trait(Spec.US, "02")]
[Trait(Spec.SC, "01")]
public sealed class SC01_SelectKeyboardE2E(ShowcodeCollection collection) : ShowcodeScenario(collection)
{
    private async Task<ILocator> FocusTriggerAsync()
    {
        await Showcode.GoToStoryAsync("Select");

        var trigger = Showcode.Page.Locator("main [data-slot='select-trigger']").First;
        await Assertions.Expect(trigger).ToBeVisibleAsync();
        await trigger.FocusAsync();
        return trigger;
    }

    [Fact(DisplayName = "UAC01: Enter on the focused trigger opens the listbox")]
    [Trait(Spec.UAC, "01")]
    public async Task UAC01_EnterOpens()
    {
        var trigger = await FocusTriggerAsync();

        await trigger.PressAsync("Enter");

        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(Showcode.Page.Locator("[role='option']").First).ToBeVisibleAsync();
    }

    [Fact(DisplayName = "UAC02: Space on the focused trigger opens the listbox without scrolling")]
    [Trait(Spec.UAC, "02")]
    public async Task UAC02_SpaceOpens()
    {
        var trigger = await FocusTriggerAsync();
        var scrollBefore = await Showcode.Page.EvaluateAsync<int>("() => window.scrollY");

        await trigger.PressAsync(" ");

        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(Showcode.Page.Locator("[role='option']").First).ToBeVisibleAsync();
        (await Showcode.Page.EvaluateAsync<int>("() => window.scrollY")).ShouldBe(scrollBefore);
    }

    [Fact(DisplayName = "UAC03: ArrowDown opens the listbox and Escape closes it again")]
    [Trait(Spec.UAC, "03")]
    public async Task UAC03_ArrowOpensEscapeCloses()
    {
        var trigger = await FocusTriggerAsync();

        await trigger.PressAsync("ArrowDown");
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");

        await trigger.PressAsync("Escape");
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
    }

    [Fact(DisplayName = "UAC04: ArrowDown then Enter selects a value and closes the listbox")]
    [Trait(Spec.UAC, "04")]
    public async Task UAC04_KeyboardSelectsValue()
    {
        var trigger = await FocusTriggerAsync();

        await trigger.PressAsync("ArrowDown");
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");

        await trigger.PressAsync("Enter");

        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        (await trigger.GetAttributeAsync("data-value")).ShouldNotBeNullOrWhiteSpace();
    }

    [Fact(DisplayName = "UAC05: Enter opens, ArrowDown walks the options and Enter selects")]
    [Trait(Spec.UAC, "05")]
    public async Task UAC05_WalkOpenListFromKeyboard()
    {
        var trigger = await FocusTriggerAsync();

        await trigger.PressAsync("Enter");
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");

        var activeBefore = await trigger.GetAttributeAsync("aria-activedescendant");

        await trigger.PressAsync("ArrowDown");

        var activeAfter = await trigger.GetAttributeAsync("aria-activedescendant");
        activeAfter.ShouldNotBeNullOrWhiteSpace();
        activeAfter.ShouldNotBe(activeBefore);
        (await trigger.GetAttributeAsync("data-active-option")).ShouldBe(activeAfter);
        await Assertions.Expect(Showcode.Page.Locator("[role='option'][data-active='true']").First).ToBeVisibleAsync();

        await trigger.PressAsync("Enter");

        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
        (await trigger.GetAttributeAsync("data-value")).ShouldNotBeNullOrWhiteSpace();
    }
}

