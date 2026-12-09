namespace LowlandTech.Components.E2E.CPKG0028.DisclosurePilot.US01.Disclosure;

/// <summary>
/// CPKG0028-US01-SC01 browser acceptance for the disclosure keyboard behaviour. bUnit cannot observe a
/// native button's default action, so Space activation and the absence of page scroll are proven here.
/// </summary>
[Trait(Spec.SPEC, "CPKG0028")]
[Trait(Spec.US, "01")]
[Trait(Spec.SC, "01")]
public sealed class SC01_DisclosureKeyboardE2E(ShowcodeCollection collection) : ShowcodeScenario(collection)
{
    [Fact(DisplayName = "UAC05: Space activates the Collapsible trigger and does not scroll the page")]
    [Trait(Spec.UAC, "05")]
    public async Task UAC05_SpaceActivatesWithoutScrolling()
    {
        await Showcode.GoToStoryAsync("Collapsible");

        var page = Showcode.Page;
        var trigger = page.Locator("main [data-slot='collapsible-trigger']").First;
        await Assertions.Expect(trigger).ToBeVisibleAsync();
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");

        await trigger.FocusAsync();
        var scrollBefore = await page.EvaluateAsync<int>("() => window.scrollY");

        await trigger.PressAsync(" ");
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");

        var scrollAfter = await page.EvaluateAsync<int>("() => window.scrollY");
        scrollAfter.ShouldBe(scrollBefore);

        await trigger.PressAsync(" ");
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");
    }

    [Fact(DisplayName = "UAC02: the Collapsible trigger controls the content region it names")]
    [Trait(Spec.UAC, "02")]
    public async Task UAC02_TriggerControlsItsContent()
    {
        await Showcode.GoToStoryAsync("Collapsible");

        var page = Showcode.Page;
        var trigger = page.Locator("main [data-slot='collapsible-trigger']").First;
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "false");

        var controls = await trigger.GetAttributeAsync("aria-controls");
        controls.ShouldNotBeNullOrWhiteSpace();

        var content = page.Locator($"main [data-slot='collapsible-content'][id='{controls}']").First;
        await Assertions.Expect(content).ToHaveAttributeAsync("aria-hidden", "true");
        await Assertions.Expect(content).ToBeHiddenAsync();

        await trigger.ClickAsync();
        await Assertions.Expect(trigger).ToHaveAttributeAsync("aria-expanded", "true");
        await Assertions.Expect(content).ToHaveAttributeAsync("aria-hidden", "false");
        await Assertions.Expect(content).ToBeVisibleAsync();
    }
}

