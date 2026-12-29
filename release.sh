#!/bin/bash
set -euo pipefail
export DOTNET_PROCESSOR_COUNT=3
out=dist/1.0.0
name=TransferRelay-1.0.0
mkdir -p "$out"
stage=$(mktemp -d "$out/build-XXXXXX")
dotnet run --project Tests -c Release
dotnet publish Desktop -c Release -r win-x64 --self-contained true -p:RuntimeFrameworkVersion=10.0.16 -p:DebugType=None -o "$stage"
for f in TransferRelay.exe coreclr.dll hostfxr.dll hostpolicy.dll TransferRelay.dll TransferRelay.Core.dll TransferRelay.Server.dll libSkiaSharp.dll Microsoft.AspNetCore.Server.Kestrel.Core.dll; do test -s "$stage/$f"; done
cp *.md *.txt "$stage/"
(cd "$stage" && zip -q -r -FS "../$name-win-x64.zip" .)
zip -qr -FS "$out/$name-source.zip" . -x '*/obj/*' '*/bin/*' 'dist/*' '.git/*' '*/.avalonia-build-tasks/*' '*/__pycache__/*'
(cd "$out" && unzip -tq "$name-win-x64.zip" && unzip -tq "$name-source.zip" && sha256sum "$name-"*.zip > SHA256SUMS.txt && sha256sum -c SHA256SUMS.txt)
