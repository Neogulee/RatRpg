#!/usr/bin/env bash
# Builds and runs the window code's Windows branch against a fake user32 (see Program.cs). Needs gcc and dotnet; about 15 s.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
if [ "${1:-}" != --no-build ]; then dotnet build "$here" -c Release -v q -nologo; fi
out="$here/bin/Release/net8.0"
gcc -shared -fPIC -O1 -w -o "$out/win32fake.so" "$here/win32.c"
cd "$here/../.." # fonts are looked up from the repo root
exec dotnet "$out/Win32Fake.dll" "$out/win32fake.so" < /dev/null
