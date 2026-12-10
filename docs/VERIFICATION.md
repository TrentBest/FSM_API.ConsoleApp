# ConsoleApp Verification

## Automated checks

The `ConsoleApp CI` workflow on `development` and `master` performs:

1. .NET 10 SDK setup;
2. restore of `src/ConsoleApp/ConsoleApp.csproj`;
3. Release build;
4. Pages source checks (`node --check`, JSON parsing, and required static assets);
5. deterministic `--verify` execution;
6. Pages artifact assembly after the build and verification job succeeds.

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

## Exact-revision evidence

A successful run supports claims only for its own head SHA. Inspect the [ConsoleApp CI workflow](https://github.com/TrentBest/FSM_API.ConsoleApp/actions/workflows/dotnet.yml) and confirm that the run's head SHA matches the source revision under review.

The latest previously observed green run before the lifecycle-hardening change was [run 48446915844](https://github.com/TrentBest/FSM_API.ConsoleApp/actions/runs/48446915844), at `c2982d25c1e3dfd1c87766ff72b10c0151816d63`. Its Release restore/build, Pages validation, deterministic verification, and artifact assembly passed. Its publication-approval and deploy jobs were skipped. It does not verify later commits.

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
