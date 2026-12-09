# Product Owner plan: application transitions for Blazor interactions

**Status:** planning brief for Components lane review; not a source workitem or an approved implementation scope.  
**Requested by:** Product Owner portfolio  
**Research sample:** `D:/lowlandtech/samples/ui-system`  
**Target:** refactor existing Blazor components in C# around explicit interaction transitions while preserving their public component APIs and accessible behavior.

## Decision to explore

Adopt the architectural principles in UI System, not its TypeScript library or framework adapters. Its useful separation is a small state/lifecycle kernel, shared behavior jobs (focus, selection, dismissal, disclosure), component-specific behavior, thin renderer adapters, and composable parts. In Components, the equivalent should be typed C# contracts and Blazor components/adapters in the existing projects.

The model must distinguish two kinds of transition:

1. **Local interaction transition:** a user event such as press, key, focus, selection, open, or dismiss changes deterministic UI state. It is synchronous, side-effect-free, and testable as `state + event -> next state + effects`.
2. **Application transition:** a declared document action invokes the host's application/Graph transition client. It may be asynchronous and returns the authoritative result/document. Existing `DocumentView`, `TransitionTrigger`, `ITransitionClient`, and `TransitionResult` already provide this seam (CPKG0023–0025); preserve and reuse it.

Local components can prepare or display an application transition, but generic UI behavior must not own business rules, HTTP, Graph identity, document storage, or workflow execution. The host owns effects and applies authoritative application results. This keeps domain transitions out of component internals and prevents an async request from being repeated by a render or lifecycle callback.

## Evidence from the sample and current Components

UI System's architecture guide places state, lifecycle, changes, and bindings in a kernel; shared interaction jobs in reusable modules; one behavior module per component; generic adapters; and rendering-only parts. Its `definePrimitive` example exposes state and an API, defines semantic slots, and routes DOM input through a shared adapter. It also emphasizes cleanup of work at component teardown and reusing a shared job instead of copying logic between related components.

Components already has a product-neutral document/action contract and a single declared-action trigger. `DocumentView` renders a `DocumentSnapshot`; `TransitionTrigger` calls a host-provided `ITransitionClient` and surfaces applied/refused/conflict results. CPKG0025 proves a document/action browser slice against a stub client. This is the application-transition seam, not yet a general internal state model for the rest of the Blazor component library. The sample's local behavior kernel should therefore complement CPKG0023–0025 rather than replace them.

## Proposed C# interaction contract

Keep the initial runtime narrow and strongly typed:

- **State:** immutable or privately owned state for one behavior instance; a component does not share mutable state by accident.
- **Event:** a named user or host event with its cause/source, such as pointer press, key press, controlled-value update, async completion, or cancellation.
- **Transition:** a deterministic function that validates the event, computes the next state, and returns typed effects/diagnostics. It does not access the DOM, network, Graph, or services.
- **Effect runner:** a Blazor/host adapter handles focus, announcement, timers, or application calls; completion is fed back as a new event. Async effects carry an operation/correlation identity so stale completion and duplicate delivery can be refused.
- **View projection:** the component maps state to markup, ARIA, disabled/present flags, and callbacks. It does not re-implement transition rules in Razor event handlers.
- **Lifecycle:** subscriptions, timers, and pending work are disposed/cancelled when the behavior instance or component is removed. Controlled parameters remain authoritative and are synchronized as explicit events.

The C# names and exact public API are intentionally left for Components to refine. Do not start with a reflection-driven component registry, arbitrary executable transition definitions, a second application workflow runner, or a new package/project. The first implementation should fit `src/core`, `src/lib`, and existing test/E2E projects.

## Candidate milestone sequence for lane refinement

These are product-planning milestones only; Components owns the authoritative board, estimates, source workitems, issue links, dependencies, and acceptance wording. The lane may combine or split them after refinement.

| Candidate milestone | Outcome and exit gate | Likely source area | Depends on |
|---|---|---|---|
| **M26 — Interaction contract** | Inventory direct event/state logic in current components; define local-vs-application transition boundaries, controlled-state rules, effects, accessibility, lifecycle, compatibility, and initial pilot. Reconcile this plan with existing CPKG0022–0025 so there is no duplicate document-action work. | Product/source design; no runtime edit required | Components lane review |
| **M27 — Typed transition core** | A pure C# behavior can accept a named event, return deterministic state/effects/refusal, and be unit-tested without Blazor or a host. State ownership, cancellation, stale completion and disposal are explicit. | `src/core` | M26 |
| **M28 — Blazor behavior adapter** | Existing component markup can consume a behavior, translate UI events, project semantic attributes, notify state changes, and execute adapter effects with correct lifecycle cleanup. No component-specific logic enters the adapter. | `src/lib` and `src/core` | M27 |
| **M29 — Shared-behavior pilot** | Refactor one existing family (recommended: Collapsible/Accordion/Tabs disclosure behavior) to share keyboard/open-state rules while preserving appearance, public parameters, callbacks, and accessibility. Demonstrate parity in the existing browser project. | Existing family under `src/lib`, tests/E2E | M28 |
| **M30 — Application transition bridge** | Reuse the current `DocumentAction`/`TransitionTrigger` contract as a host effect. One declared application action shows submitting, applied, refused, conflict, cancellation/stale-response behavior without reissuing on rerender; server result remains authoritative. | Existing `src/core/Transitions`, `DocumentView`, host integration | M28; Graph/host transition endpoint is an external dependency, not owned by Components |
| **M31+ — Migration waves** | Migrate other component families by shared behavior (selection/list, focus/recovery, popups/dismissal, forms) with one family and a parity gate per scope. Retire duplicated local handlers only after each family has direct acceptance evidence. | Existing component directories and tests | M29 pilot and lane-prioritized inventory |

## First pilot and acceptance direction

Use the disclosure family because Collapsible, Accordion, and Tabs exercise shared open/selected state, keyboard input, focus, controlled values, and component-specific rendering. Keep the existing public Razor composition where practical. The pilot should show:

- the same event sequence yields the same state and named effects in a pure C# test;
- pointer, keyboard, disabled, controlled/uncontrolled, and cancellation cases preserve current behavior;
- ARIA and visible state derive from one behavior state;
- removal disposes subscriptions and does not permit a late async completion to mutate a new instance;
- the family remains demonstrable in the existing browser acceptance project;
- application-level document actions still use the host `ITransitionClient` and returned `DocumentSnapshot`, with no optimistic business-state mutation.

The application-transition bridge is a separate acceptance slice from the local disclosure pilot; it must not be hidden inside a large component rewrite.

## Constraints and open decisions for refinement

- No changes to Graph's kernel or Graph transition runtime are implied by this Components plan.
- No third-party UI SDK adoption, JavaScript behavior library, new project, or package is proposed.
- Components remains domain-neutral. Its transition contracts describe interaction mechanics and generic action requests only.
- Compatibility migration should keep current public component parameters stable initially; any breaking API decision needs its own user-visible scope.
- Components must choose whether typed behaviors are public extension points or internal implementation details, and whether state is immutable records or an encapsulated store.
- Components must identify one representative family and baseline scenarios before sizing the work.
- `CPKG0022` remains a lane-owned proposal for document rendering/application actions. The lane should explicitly reconcile whether its scope is superseded, already covered by CPKG0023–0025, or retained only as a parent proposal; Product Owner does not change its status.

## Ownership and next actions

1. Product Owner shares this plan with Components and asks the lane to review its fit with the existing CPKG0022 proposal and M23–M25 delivery.
2. Components decides whether to refine a lane-owned epic/proposal, create milestones, and materialize workitems on its sole native board.
3. Product Owner reviews the resulting user outcomes and acceptance boundaries; Components owns technical design, estimates, tests, and source lifecycle.

Until that review is complete, this brief is not permission to start implementation and no new Components milestone/workitem is created here.
