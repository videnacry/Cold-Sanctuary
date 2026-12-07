#!/usr/bin/env bash
# Compara las poses de los insecto-humanos de C# (MorphHumanoid) con las de CodeShip (poseTarea): 17 especies × 16 tareas × 4
# instantes, la velocidad de andar y el asiento. Lote M8. Sin Unity: mono + Roslyn (microsoft.net.compilers de NuGet) y tsx.
# Uso: tools/morfologia/humanoide/check.sh /ruta/al/clon/de/CodeShip   (necesita mono-devel: apt-get install -y mono-devel)
set -euo pipefail
CS="$(cd "$1" && pwd)"; HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; M="$HERE/../../../Assets/Scripts/Morphology"; TMP="$(mktemp -d)"
cd "$TMP"
curl -sL -o c.nupkg https://api.nuget.org/v3-flatcontainer/microsoft.net.compilers/4.2.0/microsoft.net.compilers.4.2.0.nupkg && unzip -qo c.nupkg -d roslyn
cp "$HERE/Stubs.cs.txt" Stubs.cs; cp "$HERE/Drive.cs.txt" Drive.cs
L=/usr/lib/mono/4.8-api
mono roslyn/tools/csc.exe -nologo -langversion:9 -nostdlib -r:$L/mscorlib.dll -r:$L/System.dll -r:$L/System.Core.dll -r:$L/Facades/System.Runtime.dll \
  -nowarn:414,219,169,8321 -out:d.exe Stubs.cs Drive.cs "$M"/MorphLibrary.cs "$M"/MorphLibrary.Data.cs "$M"/MorphLibrary.Humanoid.Data.cs \
  "$M"/MorphPose.cs "$M"/MorphKinematics.cs "$M"/MorphHumanoid.cs "$M"/MorphHumanoid.Data.cs
mono d.exe
sed "s#\"CODESHIP/#\"$CS/#g" "$HERE/dump.ts" > dump.ts
npm i -s tsx@4 >/dev/null && ./node_modules/.bin/tsx dump.ts
python3 "$HERE/cmp.py"
