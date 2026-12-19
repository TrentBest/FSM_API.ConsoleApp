<!-- The Singularity Workshop moniker -->
<p align="center">
  <a href="https://github.com/TrentBest">
    <img src="https://raw.githubusercontent.com/TrentBest/TheSingularityWorkshop.Visualize/development/docs/assets/moniker.svg" alt="The Singularity Workshop — animated workshop moniker" width="720" />
  </a>
</p>

# FSM_API.ConsoleApp — The Console Flight Deck

**A configurable terminal host for domain-specific executors.**

[![Sith Policy](assets/sith-policy.svg)](https://github.com/TrentBest/FSM_API.ConsoleApp/actions/workflows/sith-policy.yml)
[![ConsoleApp CI](https://github.com/TrentBest/FSM_API.ConsoleApp/actions/workflows/dotnet.yml/badge.svg?branch=development)](https://github.com/TrentBest/FSM_API.ConsoleApp/actions/workflows/dotnet.yml)

## Purpose

ConsoleApp is useful when an application needs a small, dependable operator-facing host without embedding terminal handling in every domain component. The host owns the session; a registered executor owns its own commands and behavior; FSM_API owns finite-state behavior. This keeps application composition testable and the terminal replaceable.

It is not a workflow scheduler, a background service supervisor, or a dynamic plugin platform. Use FSM_Execution for general workflow lifecycle and sequencing rather than stretching this console host into that domain.

## Architecture and verification

The implementation boundaries, executor lifecycle, explicit non-goals, and Pages/runtime distinction are documented in [Architecture](docs/ARCHITECTURE.md). The deterministic verification surface and exact-revision evidence rules are documented in [Verification](docs/VERIFICATION.md). Pages now deploys automatically from `development` only after the exact-revision host verification and canonical two-branch gate pass; pull requests and `master` do not deploy.

ConsoleApp is the Workshop's console-native execution host. It provides a reusable terminal boundary for configuring, starting, interacting with, and disposing domain-specific executors. A console application should be a dependable workhorse: configurable at launch, testable without owning the process-wide terminal, and able to host different executors without absorbing their domain logic.

The current implementation establishes that boundary with a small executor catalog and an operator-light registration. The host can select a registered executor by stable ID; the catalog is an in-process extension seam, not yet an external plugin platform or general-purpose task runner.

| Responsibility | Owner |
|---|---|
| Terminal streams, prompt, dispatch loop, host options, session lifetime | **FSM_API.ConsoleApp host** |
| Operator-light commands and its FSM-backed example composition | **OperatorLightExecutor** |
| FSM definitions, transitions, handles, and processing behavior | [FSM_API](https://github.com/TrentBest/FSM_API) |
| General workflow lifecycle, sequencing, cancellation, and outcomes | [FSM_Execution](https://github.com/TrentBest/FSM_Execution) |
| Optional graphical presentation | GUI / Renderer / Visualize, when explicitly integrated |

The host accepts injected `TextReader` and `TextWriter` streams. It does not require GUI, Renderer, Visualize, a hosted service, or a process-wide Console singleton for its session loop.

## Current architecture

- **ConsoleHost** owns the terminal session boundary: banner, prompt, input loop, command dispatch, error reporting, and executor disposal.
- **IConsoleExecutor** defines the small host/executor contract: name, initial state, startup, help, command execution, and disposal.
- **ConsoleExecutorCatalog** registers executor IDs, descriptions, and construction functions. It rejects unknown IDs and can list the available registrations.
- **OperatorLightExecutor** is the currently registered concrete executor. It composes an Off / On FSM through the published FSM_API package and implements activate, deactivate, and status.
- **ConsoleHostOptions** configures executor ID, processing group, FSM definition name, prompt, and banner behavior.

This separation is intentional. New executors should implement their own domain commands and resource lifecycle; the host should remain domain-neutral. Registrations are currently compiled into the application. External plugin loading, configuration files, process supervision, scheduling, persistence, and FSM_Execution integration are not claimed as implemented.

### Source layout

- `Program.cs` — process entry point and startup/verification orchestration.
- `ConsoleHostOptions.cs` — launch options and command-line parsing.
- `ConsoleHost.cs` — injected terminal streams, dispatch loop, and session cleanup.
- `IConsoleExecutor.cs` — host/executor boundary.
- `ConsoleExecutorCatalog.cs` — stable executor IDs and construction registrations.
- `OperatorLightExecutor.cs` — the FSM_API-backed domain example.
- `scripts/package-consoleapp.sh` — creates self-contained Windows x64, Linux x64, and macOS ARM64 archives and a size/SHA-256 manifest for the Pages artifact.

## Dependency and API version boundary

The application currently references the **published** TheSingularityWorkshop.FSM_API NuGet package at **1.0.13** and uses its legacy FSM_API facade.

The shorter FsmApi facade under namespace FSM_API is present on the FSM_API development source branch, but the FSM_API project documentation identifies it as the development API for the next major release. ConsoleApp must not compile against that unpublished API while claiming to consume the stable 1.x package.

When the newer API is actually published, dependency and source migration can be evaluated as a separate, evidence-backed change. No package is published by this repository.

## Run it

Requires the .NET 10 SDK.

~~~bash
dotnet restore src/ConsoleApp/ConsoleApp.csproj
dotnet run --project src/ConsoleApp/ConsoleApp.csproj
~~~

### Configure the host

~~~bash
dotnet run --project src/ConsoleApp/ConsoleApp.csproj -- \
  --executor operator-light \
  --processing-group ConsoleOperator \
  --definition-name Workshop.OperatorLight \
  --prompt "flight-deck> " \
  --no-banner
~~~

| Option | Purpose | Default |
|---|---|---|
| `--executor <id>` | Select a registered executor | `operator-light` |
| `--list-executors` | List registered executor IDs and descriptions | — |
| `--processing-group <name>` | FSM_API processing group stepped by the executor | `ConsoleApp` |
| `--definition-name <name>` | FSM definition composed by the executor | `ConsoleApp.OperatorLight` |
| `--prompt <text>` | Terminal prompt rendered by the host | `operator> ` |
| `--no-banner` | Suppress the opening banner | Banner enabled |

### Operator-light executor commands

| Command | Effect |
|---|---|
| activate | Request the FSM to enter On |
| deactivate | Request the FSM to enter Off |
| status | Inspect current state and context output |
| help | Show executor command reference |
| quit | End the host session and dispose the executor |

### Demonstration and verification

~~~bash
dotnet run --project src/ConsoleApp/ConsoleApp.csproj -- --demo
dotnet run --project src/ConsoleApp/ConsoleApp.csproj -- --verify
dotnet run --project src/ConsoleApp/ConsoleApp.csproj -- --help
~~~

- `--demo` runs a deterministic operator-light session.
- `--executor operator-light` selects the registered FSM-backed executor.
- `--list-executors` lists registered IDs and their descriptions.
- `--verify` checks catalog listing and fail-closed unknown-ID selection, executor initialization and transitions, then exercises the actual host loop with injected streams. It covers unknown input, status, explicit quit, and EOF cleanup.
- `--help` lists the host's configuration surface.

The current executor uses the published API's processing-group update entry point. For each operator command, it ticks the group once to evaluate/select the transition and again to enter the destination state and run its `OnEnter` action. This reflects the published 1.0.13 lifecycle: transition selection marks the destination as not yet entered, and the next processing-group tick runs that entry action. The host does not create a background scheduler or make claims about wall-clock timing.

## Downloadable application packages

The Pages artifact packaging step publishes self-contained .NET 10 single-file archives for Windows x64, Linux x64, and macOS ARM64. Each archive includes a small `README.txt` with launch instructions. CI executes the packaged Linux x64 binary through `--help`, `--verify`, and `--demo`, then validates all three ZIP archives. Windows x64 and macOS ARM64 are cross-published and archive-validated on the Linux runner; native execution on those platforms is not claimed. A CI-generated manifest records the exact archive byte size and SHA-256 digest; the Flight Deck reads that manifest before enabling its download links.

These archives are generated during CI artifact assembly. They become publicly downloadable only after the reviewed Pages artifact is explicitly published through the existing approval gate. No download URL or package size is claimed before that happens. The packages do not install a system-wide runtime or modify the machine.

For a source checkout, the SDK-based commands above remain the direct path. For an already published package, unpack the matching archive and run:

~~~bash
./ConsoleApp --help
./ConsoleApp --list-executors
./ConsoleApp --demo
./ConsoleApp --verify
~~~

On Windows, use `ConsoleApp.exe` instead of `./ConsoleApp`.

## Performance and measurement

The current automated checks establish build correctness and deterministic behavior; they do not establish throughput or latency. No command-rate, startup-time, memory, or FSM tick performance claim is published yet.

A meaningful baseline will report the machine and OS, .NET runtime, exact source revision, warm-up and sample counts, and raw measurements for cold/warm startup, command dispatch, processing-group transitions, idle/active working set, and package/extracted size. Archive sizes are generated as part of the package build; performance measurements remain a separate, not-yet-established evidence track.

## Evidence and status

- **Implemented in source:** configurable host options, injected terminal streams, a registered executor catalog with fail-closed ID selection, the operator-light executor, deterministic demo, and verification mode.
- **Exact-revision verification:** [ConsoleApp CI run 48681255039](https://github.com/TrentBest/FSM_API.ConsoleApp/actions/runs/48681255039) passed on source `caaeae164561555eefb4785086c4dee9dcdac3d8`, including .NET 10 restore/build, deterministic `--verify`, Pages source validation, self-contained package generation, and Pages artifact assembly. Publication approval and deployment were skipped.
- **Implemented in source:** a static Console Flight Deck with a five-beat opening, browser teaching model, executor scaffold generator, platform download cards, and explicit performance-evidence status.
- **CI packaging:** the verified run generated self-contained Windows x64 (32,021,962 bytes), Linux x64 (31,969,423 bytes), and macOS ARM64 (29,788,934 bytes) ZIP archives plus a manifest containing exact byte sizes and SHA-256 digests. The packaged Linux executable passed `--help`, `--verify`, and `--demo`. This does not itself make the packages public; the same human approval gate controls Pages publication.
- **Publication gate:** CI assembles the `site/` artifact only after build and deterministic verification succeed. Publishing requires a separate, human-authored empty commit on `development` with the exact message `publish-pages: approve <parent-source-sha>`. The workflow verifies that the SHA is the approval commit's parent and that the approval commit changes no files. Ordinary pushes, `master`, and pull requests never publish.
- **Not yet implemented:** external executor discovery/loading, configuration files, long-running process supervision, cancellation policies, persistent sessions, scheduling, and integration with FSM_Execution.
- **Not yet established:** measured performance baselines or public download availability; package publication awaits the explicit Pages approval and live-route verification.
- **Not claimed:** a production terminal platform, a general plugin system, benchmark results, or a hosted multi-user runtime.

The Pages source lives in `site/`. The browser terminal is illustrative and does not connect to the .NET host. A successful source build or artifact assembly is not a Pages deployment. Publication is a separate, explicitly authorized approval commit; the workflow rebuilds and verifies the unchanged approved source tree before deploying. After publication reports success, the public route and browser experience still require independent checks.

## Pages direction — The Console Flight Deck

The Pages experience is authored as a terminal instrument rather than a generic website or a fake live shell:

- **Arrival:** a five-beat, silent console boot sequence with immediate Skip / Explore, pause/resume, replay, Escape-to-exit, and a reduced-motion continuation path.
- **Mission briefing:** show the configurable host/executor boundary and distinguish ConsoleApp, FSM_API, and FSM_Execution.
- **Demonstration:** explore the deterministic browser-side teaching model, then inspect the executable .NET source, package version, and exact-revision workflow evidence.
- **Take the station:** download self-contained platform packages with generated size and SHA-256 metadata; inspect first-run instructions and the explicit current performance-measurement status.
- **Exploration and creation:** let visitors inspect commands, state transitions, context values, and lifecycle boundaries, then generate a copyable executor class and catalog registration to adapt in their own fork.
- **Deep systems:** link to source, tests, workflows, and conventional documentation.

Any browser-side terminal interaction is labelled as a deterministic teaching model unless it is actually connected to a running .NET host. The Pages destination follows the [StoryBuilder Cinematic Pages Experience Contract](https://github.com/TrentBest/StoryBuilder/blob/development/docs/CINEMATIC_PAGES_EXPERIENCE_CONTRACT.md), including skip/replay, accessibility, and a silent path.

Pages authoring, artifact assembly, and publication are separate stages. Publication requires a human-authored empty commit on `development` whose message is exactly `publish-pages: approve <parent-source-sha>`. The workflow verifies the parent SHA and empty diff, then rebuilds, verifies, assembles, and publishes that exact tree. Normal pushes, `master`, and pull requests cannot publish.

## Explicit Pages publication

After reviewing a green `development` revision, publish it with a separate empty approval commit. From a clean checkout:

~~~bash
git switch development
git pull --ff-only origin development
source_sha="$(git rev-parse HEAD)"
git commit --allow-empty -m "publish-pages: approve $source_sha"
git push origin development
~~~

The approval commit must have no file changes and its message must name its exact parent SHA. CI rebuilds and verifies that same tree, assembles the Pages artifact, and only then deploys it. If the message or empty-commit check fails, publication is blocked. This gate is intentionally independent of ordinary source pushes.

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


## Canonical Experience manifest inspection

The development/source-mode console host can validate and inspect the same canonical `TheSingularityWorkshop.Experiences.Contracts.ExperienceManifest` consumed by Workshop hosts:

```powershell
dotnet run --project src/ConsoleApp/ConsoleApp.csproj -- --inspect-experience path/to/experience-manifest.json
```

The inspector reports the stable Experience identity, immutable artifact roots (ontology + exact version + SHA-256), and semantic requirements. It is a read-only tooling surface: it does not fetch repository bytes, load executable MicroBundles, compose through FSM_COS, or claim runtime activation. The development workflow checks out Experiences.Contracts source directly; no NuGet package is published or required for this capability.
