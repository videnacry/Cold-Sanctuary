#!/usr/bin/env bash
# Regenera los datos de la morfología desde un clon de CodeShip (lote M7, docs/sistemas/morfologia-especies.md).
# Uso: tools/morfologia/regen.sh /ruta/al/clon/de/CodeShip
set -euo pipefail
CS="$(cd "$1" && pwd)"; HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; TMP="$(mktemp -d)"
sed "s#\"CODESHIP/#\"$CS/#g" "$HERE/export.ts" > "$TMP/export.ts"
(cd "$TMP" && npm i -s tsx@4 >/dev/null && ./node_modules/.bin/tsx export.ts "$TMP/morf.json")
python3 "$HERE/gen.py" "$TMP/morf.json"
echo "Origen: CodeShip $(git -C "$CS" rev-parse --short HEAD)"
