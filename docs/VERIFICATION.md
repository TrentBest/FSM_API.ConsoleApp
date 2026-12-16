# ConsoleApp Verification

## Automated checks

The `ConsoleApp CI` workflow on `development` and `master` performs:

1. .NET 10 SDK setup;
2. restore of `src/ConsoleApp/ConsoleApp.csproj`;
3. Release build;
4. Pages source checks (`node --check`, JSON parsing, and required static assets);
5. deterministic `--verify` execution;
6. On the Pages artifact runner, install .NET 10 and publish self-contained single-file outputs for `win-x64`, `linux-x64`, and `osx-arm64`;
7. For the Linux x64 published binary, execute the packaged `--help`, `--verify`, and `--demo` commands as smoke checks;
8. ZIP validation and generation of `site/downloads/manifest.json`, including exact archive byte sizes and SHA-256 digests;
9. Pages artifact assembly after packaging succeeds.

The verification mode exercises:
- command-line configuration parsing;
- executor catalog listing;
- fail-closed unknown executor selection;
- operator-light initialization in Off;
- FSM_API-backed activation and deactivation;
- injected-stream host dispatch for unknown input and status;
- explicit quit cleanup;
- EOF cleanup;
- disposal-failure reporting while preserving the session-closed marker.

The verification mode is an executable application check, not a separate unit-test project. It uses deterministic input and output streams and does not claim timing, throughput, concurrency, or production-host performance.

The package script publishes all three target RIDs, runs the actual Linux x64 single-file output through its help, deterministic verification, and demo modes, validates each ZIP archive with `unzip -t`, and fails if an archive is empty or the generated manifest is incomplete. Windows x64 and macOS ARM64 are cross-published and archive-validated on the Linux runner; their native executables are not run there. The manifest's sizes describe the compressed download archives, not the extracted footprint or resident memory. The SHA-256 values are generated from the exact archive bytes.

No performance baseline is currently established. Startup, dispatch, transition, and memory measurements must be reported separately with environment and exact-revision provenance.

## Exact-revision evidence

A successful run supports claims only for its own head SHA. Inspect the [ConsoleApp CI workflow](https://github.com/TrentBest/FSM_API.ConsoleApp/actions/workflows/dotnet.yml) and confirm that the run's head SHA matches the source revision under review.

The exact-revision package-pipeline proof is [ConsoleApp CI run 48681255039](https://github.com/TrentBest/FSM_API.ConsoleApp/actions/runs/48681255039), at `caaeae164561555eefb4785086c4dee9dcdac3d8`. Its restore, Release build, Pages source validation, deterministic host verification, self-contained package generation, and Pages artifact assembly all passed. The packaged Linux x64 executable passed `--help`, `--verify`, and `--demo`; all three ZIP archives were validated and the manifest was generated with exact sizes and SHA-256 values. Publication approval and deployment were skipped. This run proves artifact assembly, not public availability or browser-route behavior.

## Publication gate

The workflow assembles the Pages artifact only after build and deterministic verification pass. Deployment is separate and requires a human-authored empty commit on `development` with the exact message:

```text
publish-pages: approve <parent-source-sha>
```

The approval job checks that the message names the exact parent SHA and that the approval commit has no file changes. The workflow then deploys the artifact built from the unchanged tree. Ordinary pushes, pull requests, and `master` do not publish.

Artifact assembly is not deployment. A successful deployment is not independent proof that the public route is reachable or that all browser interactions work. Those observations must be recorded separately.

## Manual smoke checks

After running the executable locally:
- `--help` lists supported modes and options;
- `--list-executors` lists registered IDs;
- `--demo` shows a deterministic Off/On session;
- interactive `help`, `activate`, `status`, `deactivate`, and `quit` work;
- EOF closes the session;
- invalid options and unknown executor IDs fail clearly.

The browser terminal must remain labelled as a teaching model and must never be described as a live .NET process.
