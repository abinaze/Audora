#!/usr/bin/env bash
# Runs Audora from source. A copy hiding in the tray locks the program files, so close any running copy first.
set -euo pipefail
cd "$(dirname "$0")/.."

for name in Audora.exe Audora.App.exe; do
  MSYS2_ARG_CONV_EXCL='*' taskkill /F /IM "$name" >/dev/null 2>&1 || true
done
sleep 1

# Studio engine: when the DeepFilterNet package is in .cache/studio, put its files next to the debug build.
STUDIO_DIR="src/Audora.App/bin/Debug/net10.0-windows/studio"
if ls .cache/studio/*.whl >/dev/null 2>&1 && [ ! -f "$STUDIO_DIR/deepfilter.dll" ]; then
  bash scripts/studio.sh "$STUDIO_DIR" >/dev/null || echo "The Studio files could not be prepared, so the Studio engine will use Standard."
fi

dotnet run --project src/Audora.App
