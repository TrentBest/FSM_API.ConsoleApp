<!-- The Singularity Workshop moniker -->
<p align="center">
  <a href="https://github.com/TrentBest">
    <img src="https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.Visualize/development/docs/assets/moniker.svg" alt="The Singularity Workshop — animated workshop moniker" width="720" />
  </a>
</p>

# FSM_API.ConsoleApp — The Console Flight Deck

**A console-native host for exploring and operating finite-state behavior.**

[![Sith Policy](assets/sith-policy.svg)](https://github.com/TrentBest/FSM_API.ConsoleApp/actions/workflows/sith-policy.yml)
[![ConsoleApp CI](https://github.com/TrentBest/FSM_API.ConsoleApp/actions/workflows/dotnet.yml/badge.svg?branch=development)](https://github.com/TrentBest/FSM_API.ConsoleApp/actions/workflows/dotnet.yml)

## Purpose

ConsoleApp is the terminal-first host in the Workshop ecosystem. It gives an operator a direct, inspectable way to create and interact with FSM-backed behavior without requiring a graphical interface.

It is intentionally a **host and demonstration**, not another FSM runtime or general workflow engine.

| Responsibility | Owner |
|---|---|
| FSM definitions, transitions, handles, and stepping behavior | [FSM_API](https://github.com/TrentBest/FSM_API) |
| Console startup, command input, output, session lifetime, and host composition | **FSM_API.ConsoleApp** |
| General workflow lifecycle, sequencing, cancellation, and outcomes | [FSM_Execution](https://github.com/TrentBest/FSM_Execution) |
| Optional graphical presentation | GUI / Renderer / Visualize, when explicitly integrated |

ConsoleApp does not require GUI, Renderer, Visualize, or a hosted service to run.

## Current implementation

The first executable slice is a small operator-light scenario:

1. Build a reusable Off / On FSM definition.
2. Create a live instance bound to a caller-owned context.
3. Accept activate and deactivate commands.
4. Step the FSM and inspect its resulting state and context.
5. Explicitly unregister the instance when the session ends.

This is deliberately modest: it proves the host boundary end-to-end before expanding into richer operator workflows.

### Dependency and API version boundary

The application currently references the **published** TheSingularityWorkshop.FSM_API NuGet package at **1.0.13** and uses its legacy FSM_API facade.

The shorter FsmApi facade under namespace FSM_API is present on the FSM_API development source branch, but the FSM_API project documentation explicitly identifies it as the development API for the next major release. ConsoleApp must not compile against that unpublished API while claiming to consume the stable 1.x package.

When the newer API is actually published, dependency and source migration can be evaluated as a separate, evidence-backed change. No package is published by this repository.

## Run it

Requires the .NET 10 SDK.

~~~bash
dotnet restore src/ConsoleApp/ConsoleApp.csproj
dotnet run --project src/ConsoleApp/ConsoleApp.csproj
~~~

Interactive commands:

| Command | Effect |
|---|---|
| activate | Request the FSM to enter On |
| deactivate | Request the FSM to enter Off |
| status | Inspect current state and context output |
| help | Show command reference |
| quit | End the session and unregister the instance |

### Deterministic demonstration and verification

~~~bash
dotnet run --project src/ConsoleApp/ConsoleApp.csproj -- --demo
dotnet run --project src/ConsoleApp/ConsoleApp.csproj -- --verify
~~~

--demo prints a deterministic transcript. --verify returns a non-zero exit code if the expected initial state, transitions, or context output are not observed. The GitHub Actions workflow builds the project and runs this verification command.

The current scenario uses the published API's processing-group update entry point. For each operator command, the host ticks the group once to evaluate/select the transition and again to enter the destination state and run its `OnEnter` action. This reflects the published 1.0.13 lifecycle: transition selection marks the destination as not yet entered, and the next processing-group tick runs that entry action. ConsoleApp owns the operator session and chooses when to tick its group; it does not create a background scheduler or make claims about wall-clock timing.

## Evidence and status

- **Implemented in source:** the console host, operator-light FSM composition, command loop, deterministic demo, and verification mode.
- **Build/test status:** reported by the [ConsoleApp CI workflow](https://github.com/TrentBest/FSM_API.ConsoleApp/actions/workflows/dotnet.yml); inspect the run for the exact commit before treating it as verified.
- **Implemented in source:** a static Console Flight Deck Pages experience with a responsive terminal instrument, a clearly labelled browser-side teaching model, and a StoryBuilder destination declaration. It is not yet assembled as a Pages artifact, deployed, or runtime-verified.
- **Not yet implemented:** a general command/plugin system, persistent sessions, and integration with FSM_Execution.
- **Not claimed:** a production terminal platform, a benchmark, or a hosted multi-user runtime.

The Pages source lives in `site/`. The browser terminal is illustrative and does not connect to the .NET host. A successful source build is not a Pages artifact or deployment. Artifact assembly, inspection, deployment authorization, public route observation, and runtime exercise remain separate evidence states.

## Pages direction — The Console Flight Deck

The Pages experience is authored as a terminal instrument rather than a generic website or a fake live shell:

- **Arrival:** a quiet, cinematic console boot sequence with an immediate Explore action.
- **Mission briefing:** show what ConsoleApp owns and how it differs from FSM_API and FSM_Execution.
- **Live proof:** replay the deterministic operator-light transcript and expose its source, package version, and verification evidence.
- **Exploration:** let visitors inspect commands, state transitions, context values, and lifecycle boundaries.
- **Deep systems:** link to source, tests, workflows, and conventional documentation.

Any browser-side terminal interaction will be labelled as a deterministic teaching model unless it is actually connected to a running .NET host. The Pages destination will follow the [StoryBuilder Cinematic Pages Experience Contract](https://github.com/TrentBest/StoryBuilder/blob/development/docs/CINEMATIC_PAGES_EXPERIENCE_CONTRACT.md), including skip/replay, keyboard access, reduced motion, and a silent path.

Pages authoring and deployment are separate work. No deployment is authorized by this implementation.

## Branch policy

This repository follows the two-branch Sith policy:

- **development** is the active integration branch for source, dependency integration, builds, tests, and documentation.
- **master** is the release-aligned branch and preserves the last published/released state.

Keep routine changes on development. Promotion to master, package publication, and external releases are separate governed actions.

This README follows the Workshop [Documentation Standard](https://github.com/TrentBest/TheSingularityWorkshop.FSM_COS/blob/master/DOCUMENTATION_STANDARD.md), while this repository's implementation remains authoritative for its own behavior.

---

<p align="center">
  <a href="https://github.com/TrentBest/TheSingularityWorkshop" aria-label="The Singularity Workshop living avatar">
    <img src="https://raw.githubusercontent.com/TrentBest/WebPage/development/TheSingularityWorkshop/wwwroot/Images/TheSingularityWorkshopLivingAvatar.svg" alt="The Singularity Workshop living avatar — a digital vortex converging on its central eye" width="112" />
  </a><br />
  <strong>The Singularity Workshop</strong><br />
  <em>If a picture is worth a thousand words, what is a living picture worth?</em><br />
  <a href="https://github.com/TrentBest">GitHub</a> · <a href="https://www.patreon.com/TheSingularityWorkshop">Support the Workshop</a>
</p>
