namespace LowlandTech.Components.Tests.CPKG0029.SessionCopy.US01.Copy;

/// <summary>
/// CPKG0029-US01-SC01 — the session context explorer's empty copy is product wording.
///
/// The explorer is the packaged surface Graph's home screen renders, and Graph cannot override the
/// defaults because <c>SessionBlock</c> instantiates the explorer without <c>EmptyTitle</c> or
/// <c>EmptyDescription</c>. The defaults therefore have to be product-neutral in Components.
/// </summary>
[Trait(Spec.SPEC, "CPKG0029")]
[Trait(Spec.US, "01")]
[Trait(Spec.SC, "01")]
[UserStory("01", "The session context explorer empty copy reads as product wording")]
public class SC01_SessionExplorerEmptyCopy : ViewScenario
{
    private const string ExpectedTitle = "Nothing here yet";
    private const string ExpectedDescription = "Your work appears here when it is available.";

    [Fact(DisplayName = "UAC01: the explorer default copy is product wording, not implementation vocabulary")]
    [Trait(Spec.UAC, "01")]
    [Given("a SessionContextExplorer with no context nodes")]
    [When("its empty state renders")]
    [Then("the default title and description are the product wording and no implementation vocabulary appears")]
    public void UAC01_ExplorerDefaultsAreProductWording()
    {
        var cut = Ctx.Render<LowlandTech.Components.SessionContextExplorer>();

        cut.Markup.ShouldContain(ExpectedTitle);
        cut.Markup.ShouldContain(ExpectedDescription);
        cut.Markup.ShouldNotContain("context nodes", Case.Insensitive);
        cut.Markup.ShouldNotContain("application entities", Case.Insensitive);
    }

    [Fact(DisplayName = "UAC02: a host that does not override the copy shows the product wording")]
    [Trait(Spec.UAC, "02")]
    [Given("a SessionBlock with an active session")]
    [When("the block renders its context explorer")]
    [Then("the explorer keeps the default product wording, because SessionBlock does not override it")]
    public void UAC02_HostSurfaceKeepsProductWording()
    {
        var stateService = new SessionStateService();
        var sessions = new[] { new SessionListEntry("s1", "Workspaces", 0, "session") };
        stateService.SelectSession(new SessionNodeInput("s1", "session", "Workspaces"), sessions);

        var cut = Ctx.Render<LowlandTech.Components.SessionBlock>(p => p
            .Add(x => x.HasSidebar, true)
            .Add(x => x.StateService, stateService)
            .Add(x => x.Sessions, sessions));

        var explorers = cut.FindComponents<LowlandTech.Components.SessionContextExplorer>();
        explorers.Count.ShouldBeGreaterThan(0);

        foreach (var explorer in explorers)
        {
            explorer.Instance.EmptyTitle.ShouldBe(ExpectedTitle);
            explorer.Instance.EmptyDescription.ShouldBe(ExpectedDescription);
        }
    }
}
