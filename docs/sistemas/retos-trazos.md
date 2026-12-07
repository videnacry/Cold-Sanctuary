---
resumen: "Retos de trazos (PB-171 M11, CodeShip retos-trazos.md en 85f426f): en el santuario 3 los retos se hacen dibujando con el dedo un compuesto químico real, glifo a glifo, como con una varita; al terminar aparece su molécula 2D."
temas: [codeship, retos, trazos, quimica, santuario3, pubchem]
estado: vigente
codigo: [TraceChallengeSheet, TraceRun, StrokeTracker, TraceFormula, TraceGlyphs, TraceCompounds, TraceChallengeTest]
retos: [TR-01..TR-27]
---
# Retos de trazos: dibujar compuestos químicos

Pedido de Berón en CodeShip (2026-11-25): «en sanctuary3 los retos son diferentes, en lugar de selección de opciones se deben
dibujar compuestos químicos, imagino que es como una varita mágica […] se muestra de una en una la forma de la letra que toca
dibujar y lo que se debe hacer es pasar el dedo por la figura […] hasta terminar un compuesto químico que represente al reto».
Portado aquí en el lote M11 de [portar-codeship-2026-12.md](portar-codeship-2026-12.md) (PB-171) desde `Catravcul/CodeShip`
`85f426f`: `docs/design/retos-trazos.md`, `src/modules/trazos/*`, `src/modules/aerial-sanctuary/data/retos-trazos.ts`.

## Qué hace

- La **hoja de trazos** ocupa el sitio de la hoja de opciones (solo hoja y escena, como en `CodeChallengeSheet`): arriba la fórmula
  con el glifo que toca resaltado; en grande ese glifo con su guía (punto de inicio numerado y pulsante, un punto que marca el
  sentido, la línea punteada que se llena) y el rastro del dedo con la **paleta y las partículas del compuesto** (gotas que caen,
  burbujas que suben, llamas, humo, chispas, cristales, fibras, polvo). Todo dibujado en cubitos (estilo del juego).
- Al terminar la fórmula aparece su **molécula 2D** (átomos uno a uno en colores CPK, luego enlaces; las grandes sin H; las sales y
  minerales, un trozo de red) con su aspecto real y el porqué del reto; «Hecho ✓», Intro, «×» o Esc cierran con éxito, y si no se cierra sola a los 2,6 s; a medias, «×» o Esc salen sin éxito.
- **Sin vidas**: un trazo mal hecho se repite y dice por qué (al revés, empieza en el punto, te faltó parte, te saliste); tras 2
  fallos la guía se ensancha ×1,4 y tras 4 ×1,8 con un 75 % de cobertura.
- **Comprobación**: tolerancia = 12 % del alto del glifo en pantalla (≥ 18 px CSS); el dedo debe cubrir en orden ≥ 85 % de las
  muestras del trazo, con ≤ 30 % de su recorrido lejos de la línea.
- **Pasos del reto**: con N pasos y G glifos, al terminar el glifo i se dan por hechos los pasos hasta ⌈(i+1)·N/G⌉ y cada uno llama
  a `beat(paso, parte)` (un paso de ordenar, todas sus partes) para su animación. El pie dice «Pasos 2/5».
- Mientras está abierta, el teclado del juego está mudo (`GameKeys`).

## Código

| Pieza | Dónde |
| --- | --- |
| Geometría, comprobación de un trazo, fórmula → glifos, dibujar con ayuda, pasos por glifo | `CodeShip/TraceChallenge.cs` (`TraceShape`, `StrokeTracker`, `TraceFormula`, `TraceRun`, `TraceSteps`) |
| Los 60 glifos (dibujo propio, licencia) | `CodeShip/TraceChallengeGlyphs.cs` (`TraceGlyphs`) |
| Los 21 compuestos (fórmula, PubChem, aspecto real y del juego, molécula 2D) y la tabla reto → compuesto | `CodeShip/TraceChallengeCompounds.cs` (`TraceCompounds`) |
| La hoja (IMGUI, tema CodeShip de `CsUi`) | `CodeShip/TraceChallengeSheet.cs` |
| Pruebas de lógica TR-01…TR-27 (grupo 119) | `Tests/TraceChallengeTest.cs` |

**Cómo se abre.** `TraceChallengeSheet.OpenForChore(choreTemplate, beat, done)` abre el reto si `TraceCompounds.RetoFor(id)` le da
compuesto y devuelve false si no (esa tarea sigue con la hoja de opciones). `Open(title, compuesto, porqué, partes, beat, done)`
sirve a cualquier santuario. Pruebas: `Ideal()` da el trazo de ahora en px de pantalla y `Feed(recorrido)` lo entrega como el dedo.

**Pendiente (otros lotes).** Aquí aún no existen las tareas del santuario 3: las crean M9/M10 con los **mismos ids** que CodeShip
(`s3:puesto-1…13`, `s3:lanzamiento-*`, `s3-vuelo:*`, los del bioma y los servicios del campus); su punto de apertura debe llamar a
`OpenForChore` antes de abrir la hoja de opciones, y encuadrar la cámara en la franja libre (CodeShip `retoLens`, «Vista HUD»).

## La tabla: el compuesto de cada reto

Los compuestos y sus datos son **reales** (PubChem); qué compuesto representa a cada reto es **nuestro** (licencia), cada uno con
su porqué en `TraceCompounds.Retos`. Ejemplos: selección → celulosa (el papel), reconocimiento médico → AgCl (electrodos del ECG),
natación → fluoresceína (tinte marcador), centrífuga → glucosa (G-LOC), piscina NBL → agua, simuladores → N₂O₄ (hipergólico de
los Draco), cuenta atrás → trietilaluminio (TEA-TEB, el destello verde de los Merlin), cita con la Starship → metano, vuelos del
S-92 → dodecano (modelo del Jet A). La tabla completa está en CodeShip `docs/design/retos-trazos.md` §Tabla.

**Fuente.** PubChem (pubchem.ncbi.nlm.nih.gov): fórmula, nombre y «Physical Description». Los CID se escribieron de memoria en
CodeShip y **siguen por confirmar**: el 2026-12-07 PubChem tampoco era accesible desde la nube (el proxy lo bloquea). Donde no
había certeza solo va el nombre con que PubChem lo registra (`cid = 0`).

## Preguntas abiertas para Berón (de CodeShip)

1. ¿Valen los compuestos de licencia (LiCoO₂ para el Electron, PET para el traje, CO para el frío)?
2. Las fórmulas cortas (O₂, CO, N₂) son retos de 2–3 glifos y las largas (C₂₁H₂₄O₄) de 8: ¿se iguala la duración o vale así?
