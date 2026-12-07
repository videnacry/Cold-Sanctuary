// Exporta la librería de morfología, las conductas (lote M7) y los insecto-humanos con sus tareas (lote M8) de CodeShip a JSON.
// Uso: copiar a la carpeta de un clon de CodeShip (integracion) y correr
//   npx tsx export.ts morf.json   (con las rutas CODESHIP/ cambiadas por la raíz del clon; lo hace tools/morfologia/regen.sh)
// Luego: python3 tools/morfologia/gen.py morf.json  → Assets/Scripts/Morphology/*.Data.cs
import { MORFOLOGIAS } from "CODESHIP/src/modules/fauna/data/morfologia/index.ts";
import { CONDUCTAS } from "CODESHIP/src/modules/fauna/data/morfologia/conductas-catalogo.ts";
import { CATEGORIAS } from "CODESHIP/src/modules/fauna/data/morfologia/conductas.ts";
import { ACCION_NOMBRE } from "CODESHIP/src/modules/fauna/data/morfologia/conductas-poses.ts";
import { insectoHumano } from "CODESHIP/src/modules/fauna/data/morfologia/insecto-humano.ts";
import { TAREAS } from "CODESHIP/src/modules/fauna/data/morfologia/insecto-humano-tareas.ts";
import { VRKSASANA_RESUELTA } from "CODESHIP/src/modules/fauna/data/morfologia/vrksasana-resuelta.ts";
import { writeFileSync } from "node:fs";
// Lote M8: los insecto-humanos de los insectos adultos (el esqueleto erguido ya resuelto), sus tareas y la Vrksasana resuelta.
const HUMANOS = MORFOLOGIAS.filter((m) => m.plan === "insecto").map(insectoHumano);
writeFileSync(process.argv[2], JSON.stringify({ morfologias: [...MORFOLOGIAS, ...HUMANOS], tareas: TAREAS, vrksasana: VRKSASANA_RESUELTA, conductas: CONDUCTAS, categorias: CATEGORIAS, acciones: ACCION_NOMBRE }));
