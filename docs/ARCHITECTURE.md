# ConsoleApp Architecture

**Status:** implemented host boundary; one in-process example executor  
**Target:** .NET 10  
**Dependency:** published `TheSingularityWorkshop.FSM_API` 1.0.13

## Domain

ConsoleApp is a console-native host for domain-specific executors. Its responsibility is to give an executor a predictable terminal session and lifetime without absorbing that executor's domain behavior or duplicating the FSM runtime.

The host is deliberately smaller than a general workflow engine, service supervisor, or plugin platform.

## Ownership map

| Component | Owns | Does not own |
|---|---|---|
| `Program` | Process entry, CLI mode selection, composition, exit codes, deterministic verification | Domain command behavior |
| `ConsoleHostOptions` | Immutable launch configuration and argument parsing | Persisted configuration or environment orchestration |
| `ConsoleExecutorCatalog` | Stable in-process IDs, descriptions, construction, fail-closed selection | Dynamic discovery or external plugin loading |
| `IConsoleExecutor` | Host/executor contract | Any particular executor's state model |
| `ConsoleHost` | Injected streams, banner, prompt, command dispatch, error reporting, session closure, disposal attempt | FSM definitions, transition semantics, scheduler |
| `OperatorLightExecutor` | Operator-light commands, context, FSM_API composition, processing-group updates, instance destruction | General workflow lifecycle or host I/O ownership |
| `FSM_API 1.0.13` | FSM definitions, transitions, handles, processing-group behavior | Console-specific UX |

`FSM_Execution` is a separate domain for general workflow lifecycle, sequencing, cancellation, and outcomes. ConsoleApp does not currently integrate it.

## Session lifecycle

1. `Program` parses command-line arguments and selects interactive, demo, verify, help, or catalog-list mode.
2. The catalog resolves the configured executor ID. Unknown IDs fail closed and report registered alternatives.
3. The selected executor is constructed with immutable host options.
4. `ConsoleHost.Run` receives `TextReader`, `TextWriter`, and error `TextWriter` explicitly. The session loop does not depend on process-wide `Console.In` or `Console.Out`.
5. The host calls `Start`, reports the initial state, then reads and dispatches commands. The generic host handles `help` and `quit`; executor-specific commands remain with the executor.
6. EOF, explicit quit, or an executor exit result ends the loop.
7. The host attempts executor disposal exactly once and emits the session-closed marker. A disposal exception is reported separately and changes the exit code to failure without suppressing the closure marker.

The host catches failures from startup and command execution, reports them through the injected error writer, and still attempts disposal.

## Executor contract

An executor supplies:
- a stable human-readable name and current-state description;
- a startup hook;
- its own help surface;
- command execution with a three-way result (`Continue`, `Exit`, or `Unknown`);
- deterministic resource cleanup through `IDisposable`.

The catalog is currently compiled into the application. Adding an executor means implementing `IConsoleExecutor` and registering a factory under a stable ID. It does not imply a runtime plugin loader.

## Current example: operator light

The `operator-light` registration composes an Off/On FSM using the published 1.0.13 facade:
- `activate` requests On;
- `deactivate` requests Off;
- `status` reports the FSM state and context output;
- the executor advances its configured processing group explicitly;
- disposal destroys the created FSM instance.

The published lifecycle requires one processing-group update to select a transition and a subsequent update to enter the destination state and invoke its `OnEnter` action. This executor performs both updates per operator transition. It does not claim wall-clock scheduling or a background tick loop.

## Configuration

Launch options currently include executor ID, processing-group name, FSM definition name, prompt text, and banner visibility. Configuration is supplied on the command line; no configuration-file provider or environment-variable binding is implemented.

## Extension boundaries and non-goals

Not currently implemented:
- external executor discovery, loading, isolation, or hot reload;
- configuration files or layered configuration providers;
- long-running process supervision or restart policy;
- cancellation tokens or coordinated cancellation policy;
- persistent sessions, durable state, or scheduling;
- multi-user hosting;
- FSM_Execution integration;
- a live browser-to-.NET terminal connection.

These are explicit exclusions, not implied capabilities of the current catalog or Pages teaching model.

## Product packaging boundary

The Pages artifact job invokes `scripts/package-consoleapp.sh` after the application build and deterministic verification succeed. The script publishes self-contained .NET 10 single-file packages for `win-x64`, `linux-x64`, and `osx-arm64`, includes a package-local launch guide, executes the packaged Linux x64 binary through `--help`, `--verify`, and `--demo`, validates each ZIP archive, and writes `site/downloads/manifest.json` with exact archive byte sizes and SHA-256 digests. Windows x64 and macOS ARM64 are cross-published and archive-validated on the Linux runner; native execution for those targets requires their respective platforms.

The download cards consume that generated manifest and remain disabled when it is absent or malformed. This avoids displaying guessed sizes or dead download actions. The packages are actual published .NET application outputs; they are not the browser teaching model. The packages do not install a system-wide .NET runtime.

The packaging script does not create a GitHub Release or bypass publication governance. The archives become public only when the same reviewed Pages artifact is deployed through the existing exact-parent empty-commit approval gate.

## Performance boundary

The host is designed to keep terminal I/O, command dispatch, executor behavior, and FSM processing ownership explicit. The current deterministic verification proves behavior, not speed. No startup, throughput, latency, memory, or concurrency figures are claimed. A future baseline must identify the machine/OS, runtime, source SHA, warm-up, sample count, and raw results; package archive and extracted sizes are separate measurements.

## Pages boundary

The Console Flight Deck is a static Pages experience. Its browser terminal is a deterministic teaching model, not a live connection to the .NET process. It may demonstrate the operator-light command vocabulary and state changes, but it is not runtime evidence. Source, build, deterministic verification, artifact assembly, deployment authorization, public-route observation, and browser interaction checks are separate evidence states.
