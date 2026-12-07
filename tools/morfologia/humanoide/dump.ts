// Vuelca las poses de los insecto-humanos de CodeShip a ts.json (check.sh cambia CODESHIP/ por la raíz del clon).
import { MORFOLOGIAS } from "CODESHIP/src/modules/fauna/data/morfologia/index.ts";
import { insectoHumano } from "CODESHIP/src/modules/fauna/data/morfologia/insecto-humano.ts";
import { TAREAS, poseTarea, velocidadAndar, asientoDe } from "CODESHIP/src/modules/fauna/data/morfologia/insecto-humano-tareas.ts";
import { writeFileSync } from "node:fs";
const H = MORFOLOGIAS.filter((m) => m.plan === "insecto").map(insectoHumano);
const o: any = {};
for (const m of H) for (const t of TAREAS) for (const tt of [0, 1.3, 5, 11.7]) { const p = poseTarea(m, t.id, tt); o[`${m.id}|${t.id}|${tt}`] = { y: p.cuerpo.y, pitch: p.cuerpo.pitch, roll: p.cuerpo.roll, giro: p.giro }; }
o._speed = Object.fromEntries(H.map((m) => [m.id, velocidadAndar(m)]));
o._seat = Object.fromEntries(H.map((m) => [m.id, asientoDe(m)]));
writeFileSync("ts.json", JSON.stringify(o));
