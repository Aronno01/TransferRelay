#!/bin/bash
set -euo pipefail
export DOTNET_PROCESSOR_COUNT=3
out=dist/1.1.1
name=TransferRelay-1.1.1
mkdir -p "$out"
stage=$(mktemp -d "$out/build-XXXXXX")
dotnet run --project Tests -c Release
dotnet publish Desktop -c Release -r win-x64 --self-contained true -p:RuntimeFrameworkVersion=10.0.16 -p:DebugType=None -o "$stage"
# A clean publish must contain only the launcher. Runtime files belong in the bundle.
test -s "$stage/TransferRelay.exe"
test "$(find "$stage" -mindepth 1 -maxdepth 1 | wc -l)" -eq 1
mkdir -p "$stage/Documentation/assets/branding"
cp README.md CHANGELOG.md SECURITY.md LICENSE "$stage/Documentation/"
cp -r docs licenses "$stage/Documentation/"
cp -r assets/screenshots "$stage/Documentation/assets/"
cp assets/branding/{master,dark,download-windows}.svg "$stage/Documentation/assets/branding/"
(cd "$stage" && zip -q -r -FS "../$name-win-x64.zip" .)
test "$(unzip -Z1 "$out/$name-win-x64.zip" | cut -d/ -f1 | sort -u)" = "$(printf 'Documentation\nTransferRelay.exe')"
zip -qr -FS "$out/$name-source.zip" . -x '*/obj/*' '*/bin/*' 'dist/*' '.git/*' '*/.avalonia-build-tasks/*' '*/__pycache__/*'
(cd "$out" && unzip -tq "$name-win-x64.zip" && unzip -tq "$name-source.zip" && sha256sum "$name-"*.zip > SHA256SUMS.txt && sha256sum -c SHA256SUMS.txt)
