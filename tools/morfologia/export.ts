// Exporta la librería de morfología y las conductas de CodeShip a JSON (PB-171, lote M7).
// Uso: copiar a la carpeta de un clon de CodeShip (integracion) y correr
//   npx tsx export.ts morf.json   (con las rutas CODESHIP/ cambiadas por la raíz del clon; lo hace tools/morfologia/regen.sh)
// Luego: python3 tools/morfologia/gen.py morf.json  → Assets/Scripts/Morphology/*.Data.cs
import { MORFOLOGIAS } from "CODESHIP/src/modules/fauna/data/morfologia/index.ts";
import { CONDUCTAS } from "CODESHIP/src/modules/fauna/data/morfologia/conductas-catalogo.ts";
import { CATEGORIAS } from "CODESHIP/src/modules/fauna/data/morfologia/conductas.ts";
import { ACCION_NOMBRE } from "CODESHIP/src/modules/fauna/data/morfologia/conductas-poses.ts";
import { writeFileSync } from "node:fs";
writeFileSync(process.argv[2], JSON.stringify({ morfologias: MORFOLOGIAS, conductas: CONDUCTAS, categorias: CATEGORIAS, acciones: ACCION_NOMBRE }));
