---
resumen: "Lote M7 (PB-171): librería de morfología por especie (esqueleto de bloques con fuente, cara, gestos y emociones) para el s1 y el s3 con sus larvas, pupas y ninfas, y la galería de 276 conductas con filtros; portada de CodeShip 85f426f."
temas: [morfologia, fauna, conductas, galeria, codeship, metamorfosis]
estado: vigente
codigo: [MorphLibrary, MorphPose, MorphGestures, MorphKinematics, MorphActions, MorphBehaviours, MorphFigure, MorphBehaviourStage, MorphShapes, MorphGallery, MorphologyGallerySceneBuilder]
retos: "Probar la galería en el Editor (Tools/Cold Sanctuary/Build Galería de morfología, Play, [TEST] Morfologia); usar la librería en las escenas (T9b) y en los insecto-humanos (M8)."
---
# Morfología por especie y galería de conductas (lote M7)

Berón, 2026-12-07 (en CodeShip): «deberíamos tener una librería realista de la morfología de cada especie para recrear sus
huesos… los animales de sanctuary1 son creados con bloques para realizar movimientos naturales y expresar emociones» y «sería
ideal que la galería muestre más comportamientos del animal: cómo es de madre, cómo se defiende, cómo ataca… fases de
metamorfosis; se pueden poner filtros». Origen: CodeShip `integracion` @ `85f426f`, `docs/design/morfologia.md` y
`src/modules/fauna/data/morfologia/*` (plan: [portar-codeship-2026-12.md](portar-codeship-2026-12.md), fila M7).

## Qué hay

| Archivo (`Assets/Scripts/Morphology/`) | Qué |
| --- | --- |
| `MorphLibrary.cs` | El modelo (`Species`, `Bone`, `Movement`, `Phase`, `Source` real/supuesto) y el acceso: `All`, `Get(id)`, `PhaseOf`, `CycleOf`, `Rot` (Euler XYZ de three.js) |
| `MorphLibrary.Data.cs` | **Generado**: 83 especies, 5049 huesos, medidas con fuente |
| `MorphPose.cs` | La pose: giro desde el reposo por hueso, escala de lo que se estira, cuerpo entero; `Put` refleja el lado izquierdo; `Clamp` a los rangos |
| `MorphGestures*.cs`, `MorphKinematics.cs` | Los 10 gestos (andar, volar, nadar, comer, alerta, calma, correr, planear, cernirse, trepar) de insectos, vertebrados, fases y pulpo; la cinemática directa para asentar en el suelo |
| `MorphActions.cs` | Las 19 acciones de las conductas (dormir, tumbado, mamar, excavar, morder, erguido, luchar, saltar, coletazo, danzar, vibrar, poner, acicalar, incubar, escupir, amenaza, quieto, embestir, abalanzarse) |
| `MorphBehaviours.cs` + `.Data.cs` (**generado**) | 276 conductas de 50 especies en 10 categorías, con reparto, pasos, momentos y fuente; `StateOf` interpola cada actor; `Filter(santuario, plan, categoría)` |
| `MorphFigure.cs` | Dibuja cualquier especie en cubos articulados (un Transform por hueso) y la anima |
| `MorphBehaviourStage.cs`, `MorphShapes.cs` | La escena de una conducta: reparto, formas simples en cubos (huevo, nido, guarida en corte, ola, banco de peces…), medio (suelo, agua, techo de hielo) y asentado en el suelo |
| `MorphGallery.cs`, `Assets/Editor/MorphologyGallerySceneBuilder.cs` | La galería: ◀ ▶, Gestos, Conductas (n), Huesos, Ficha, Filtros; escena `Galeria_Morfologia` |

**Especies:** s1: ballena jorobada, orca, delfín mular, foca de Weddell, oso polar, petrel níveo, pulpo, morsa, lobo y
zorro árticos, liebre ártica, reno, buey almizclero, pingüinos de Adelia y emperador. s3: los 17 insectos de la nave, sus
13 larvas, 13 pupas y 4 ninfas, y los 18 de fuera (8 mamíferos con las hembras de las tres cabras, 10 aves).

## Cómo se regeneran los datos

Los datos no se escriben a mano: `tools/morfologia/regen.sh <clon de CodeShip>` ejecuta `export.ts` (con `tsx`) sobre la
librería de CodeShip y `gen.py` escribe los dos `*.Data.cs` (una línea por registro, campos con «|»). Los insecto-humanos
(plan `insecto-humano`, lote M8) van a `MorphLibrary.Humanoid.Data.cs` y sus tareas a `MorphHumanoid.Data.cs`. Los archivos de `tools/morfologia/` se añaden con `git add -f`
(la lista blanca del `.gitignore` solo deja `tools/*.py|sh`).

## Decisiones del port

- **Mismos números, mismos ejes**: x a la derecha del animal, y arriba, z delante; los giros de Euler XYZ de three.js se
  componen Rx·Ry·Rz (`MorphLibrary.Rot`). El rumbo de los actores, en orden YXZ.
- **Todo opaco** (regla del proyecto): las alas membranosas van en un tono aclarado; el agua es un fondo azul con el borde de
  su superficie, no un volumen translúcido. Materiales de `CubeCreature.Mat`.
- **Convive con `InsectMorphology`** (fichas de los insectos del microcosmos): el lote M8 pone los insecto-humanos de esta
  librería en lugar del centauro donde la especie lo tiene ([insecto-humanos-erguidos.md](insecto-humanos-erguidos.md)).
- Los cuerpos blandos (el pulpo) van en esferas, como los elipsoides de CodeShip; lo demás en cubos.
- Las fuentes de cada medida y conducta se ven en la Ficha con su etiqueta [real]/[supuesto].

## Probar (en el PC de Berón, el probador)

1. `tools/sync-to-unity.sh` y `tools/verify-compile.sh`.
2. `Tools/Cold Sanctuary/Build Galería de morfología` y Play en `Galeria_Morfologia`: en la consola,
   `[TEST] Morfologia PASS: 83 especies, 5049 huesos, … 276 conductas`.
3. Mirar: el oso polar con cara (ojos fuera del cráneo), la abeja volando con las alas en su ritmo visible, la mantis en
   alerta, la ballena comiendo con la garganta hinchada, la osa pariendo en la guarida, la metamorfosis de la libélula.

## Pendiente

- Usar la librería en las escenas del santuario (CodeShip T9b: cerca el esqueleto, lejos la figura simple) y en el s3 (M10).
- Los insecto-humanos sobre esta librería: hechos en M8 ([insecto-humanos-erguidos.md](insecto-humanos-erguidos.md)).
- El pulpo: aquí solo el adulto de la galería (esqueleto de los datos, posturas de `posePulpo` en `MorphGestures.Octopus.cs`) para sus 7 conductas; las proporciones por edad y el cuerpo del miembro vivo son de M2 (`GiantOctopusBody`, PR #342). Si ambos se quedan, unificar las posturas en uno.
- Fase 2: las mismas especies en Blender con los mismos huesos (los ids sirven de nombres del rig).
