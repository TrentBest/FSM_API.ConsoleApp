#!/usr/bin/env bash
set -euo pipefail

project="src/ConsoleApp/ConsoleApp.csproj"
download_dir="site/downloads"
mkdir -p "$download_dir"

rids=(win-x64 linux-x64 osx-arm64)
for rid in "${rids[@]}"; do
  staging="artifacts/consoleapp/$rid"
  archive="$download_dir/ConsoleApp-$rid.zip"
  rm -rf "$staging" "$archive"
  mkdir -p "$staging"

  dotnet publish "$project" \
    --configuration Release \
    --runtime "$rid" \
    --self-contained true \
    -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true \
    -p:DebugType=None \
    -p:DebugSymbols=false \
    --output "$staging" \
    -p:WorkshopUseRepositorySources=true

  cat > "$staging/README.txt" <<EOF
The Singularity Workshop — FSM_API.ConsoleApp
Runtime identifier: $rid
Package type: self-contained .NET 10 single-file application

Run:
  Windows: ConsoleApp.exe --help
  Linux/macOS: ./ConsoleApp --help

Useful commands:
  --help
  --list-executors
  --demo
  --verify
  --inspect-experience <path-to-manifest>

This package contains the ConsoleApp host and its published dependencies.
It does not install a system-wide .NET runtime or modify your machine.
Source and documentation: https://github.com/TrentBest/FSM_API.ConsoleApp
EOF

  if [[ "$rid" == "linux-x64" ]]; then
    chmod +x "$staging/ConsoleApp"
    help_output="$("$staging/ConsoleApp" --help)"
    verify_output="$("$staging/ConsoleApp" --verify)"
    demo_output="$("$staging/ConsoleApp" --demo)"
    grep -Fq "Usage: ConsoleApp" <<< "$help_output"
    grep -Fq "VERIFIED  configurable console host" <<< "$verify_output"
    grep -Fq "SESSION CLOSED" <<< "$demo_output"
    printf '%s\n' "PASS  packaged linux-x64 --help" "PASS  packaged linux-x64 --verify" "PASS  packaged linux-x64 --demo"
  fi

  (cd "$staging" && zip -qr "../../../$archive" .)
  unzip -t "$archive" > /dev/null
done

node <<'NODE'
const fs = require('node:fs');
const crypto = require('node:crypto');
const path = require('node:path');
const rids = ['win-x64', 'linux-x64', 'osx-arm64'];
const packages = rids.map(rid => {
  const filename = `ConsoleApp-${rid}.zip`;
  const file = path.join('site', 'downloads', filename);
  const bytes = fs.readFileSync(file);
  if (bytes.length === 0) throw new Error(`Empty package archive: ${file}`);
  return {
    rid,
    filename,
    sizeBytes: bytes.length,
    sha256: crypto.createHash('sha256').update(bytes).digest('hex'),
    selfContained: true,
    runtime: '.NET 10',
    architecture: rid.endsWith('arm64') ? 'ARM64' : 'x64'
  };
});
fs.writeFileSync(
  'site/downloads/manifest.json',
  JSON.stringify({
    schema: 'consoleapp.download-manifest.v1',
    sourceRevision: process.env.GITHUB_SHA || 'local-build',
    packages
  }, null, 2) + '\n'
);
if (packages.length !== rids.length || packages.some(item => !/^[a-f0-9]{64}$/.test(item.sha256)))
  throw new Error('Package manifest validation failed.');
for (const item of packages)
  process.stdout.write(`${item.filename}: ${item.sizeBytes} bytes sha256=${item.sha256}\n`);
NODE
