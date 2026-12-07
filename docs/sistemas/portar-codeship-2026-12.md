---
resumen: "PB-171 (Berón 2026-12-07): migrar de CodeShip todo lo nuevo desde 63a5b86 hasta 85f426f (245 commits, 24-11 → 07-12): pulpo gigante miembro del santuario 1, santuario 3 (montaña hueca con insectos gigantes), iniciación por pasos, microcosmos griegos, duelo amistoso, grimorio, morfología. Repartido en lotes con archivos propios para hilos en paralelo."
temas: [codeship, pulpo, santuario3, iniciacion, microcosmos, morfologia, duelo, grimorio]
estado: vigente
codigo: [ArrivalExam, NewcomerInitiator, CubeInsect, InsectGallerySceneBuilder]
---
# Migrar CodeShip, ola de diciembre (PB-171)

Petición de Berón (2026-12-07 17:49): «¿has recogido los cambios hasta el pulpo gigante? … misiones para el pulpo
gigante y su permanencia en el sanctuary1, también se ha creado sanctuary3 y se ha transformado la iniciación en un
proceso interactivo por pasos, mígralo todo; distribuye el trabajo de modo que se pueda incrementar el número de tareas
realizadas y disminuir tokens».

**Origen:** `Catravcul/CodeShip`, rama `integracion`, de `63a5b86` (2026-11-24, lo último portado en
[portar-codeship-s1.md](portar-codeship-s1.md)) a **`85f426f`** (2026-12-07 18:40). Respuesta: **no**, nada de esto
estaba portado; el pulpo solo existe aquí como la fase F5 del [plan de pisos](../areas/rediseno-pisos-arboles.md).

Clonar: `git clone --filter=blob:none -b integracion https://github.com/Catravcul/CodeShip` (fuera del alcance del
MCP de GitHub, pero el clon público funciona). En CodeShip el índice de todo esto es `docs/plan-2026-12-07.md`
(tareas T1–T23) y `docs/relevo.md`; el santuario 3 tiene un inventario canónico, `docs/design/santuario3-estructura.md`.

## Cómo se trabaja (para gastar menos)

- **Un hilo corto por lote**, rama `claude/<lote>` desde `master`. Cada hilo lee **solo**: este documento (su fila),
  los docs de CodeShip de su fila y los `.cs` de su fila. No lee el resto de CodeShip ni este repo a ciegas.
- **Archivos propios**: dos lotes en marcha no tocan el mismo `.cs`. Lo compartido (`docs/checklist.md`,
  `docs/PENDIENTES.md`, `CHANGELOG.md`, `docs/CODEMAP.md`) se toca con una línea; si choca al fusionar, se regenera
  CODEMAP (`python3 tools/gen_codemap.py`) y se unen las líneas.
- **CodeShip es TypeScript/three.js**: se porta el **diseño, los datos con fuente y la lógica de dominio**, no el
  dibujo. El dibujo es de cubos (estilo Minecraft) con `Anima`/`Body`, NavMesh y los *SceneBuilder* del Editor.
- Lo que solo es código (dominio, datos, retos) se hace y empuja en la nube; lo que pide escena (Blockout, builders)
  se programa en la nube y lo prueba **el único probador** en el PC de Berón (regla 2, manual W3).
- Cada lote, al terminar: su fila aquí (estado y PR), su doc en `docs/`, una línea en CHANGELOG, PR fusionado en verde
  tras la revisión de otra sesión (regla 9).

## Lotes

Estados: ⬜ por hacer · 🟨 en marcha · 🟩 hecho · ⛔ espera a otro.

| Id | Qué | CodeShip (docs · src) | Cold Sanctuary (archivos propios) | Depende | Estado |
|---|---|---|---|---|---|
| **M1 miembro-animal** | Base común de los animales **miembros del santuario** (edad, etapas, tamaño, vida, lecciones en orden, día de cría → jornada, turnos, guardado). La usan el pulpo y la abeja | `fauna/domain/miembro-animal.ts` | nuevo `Assets/Scripts/LifeCycle/AnimalMember*.cs`; enganche mínimo en `WorkRoster` para darle jornada | — | 🟩 `AnimalMember`, `AnimalMemberStore`, `WorkRoster.AnimalDay`, prueba g151; [miembro-animal.md](../fauna/miembro-animal.md) |
| **M2 pulpo** | El **pulpo gigante del s1**: ciclo de *Octopus vulgaris* (18 meses; bebé, joven, adulto, mayor), **12 lecciones** como a un bebé humano (hablar: CDC; dibujar: Lowenfeld/Gesell; entrenamiento: camuflaje Hanlon y Messenger, abrir frasco Fiorito 1990, un brazo por tarea, salir del agua, tinta), botón «Enseñar al pulpo…», **su jornada** (guarida bajo el globo, guardias, alimentar orcas y focas, revisar y reparar edificios-árbol), nacimiento real (estadios de Naef, dos inversiones, nace manto primero y sale por abajo), **1 h real** hasta el siguiente huevo, sus **misiones** | `pulpo-gigante.md`, `research/pulpo-desarrollo.md` · `sanctuary-one/domain/pulpo*.ts`, `data/pulpo-lecciones.ts`, `fauna/data/morfologia/pulpo.ts` | nuevo `Assets/Scripts/Fauna/GiantOctopus*.cs` (cuerpo de cubos, posturas: chorro, paraguas, enroscado, agarrado), `docs/fauna/pulpo-gigante.md` | M1; el globo (F5) para el huevo en su sitio | 🟩 #342 · [pulpo-gigante.md](../fauna/pulpo-gigante.md) |
| **M3 iniciacion-pasos** | La **iniciación interactiva por pasos**: el examen de llegada como **8 retos de equipo** en el hospital (expediente, biocontrol de botas, constantes, auscultación, frotis, ECG, vacuna, «apta»), con **el médico de turno** según la jornada; cada paso con su **sitio** (asiento, camilla a lo largo, de lado) y **su animación**; luego la Magnate → upa-yoga de cuello y hombros con quien esté de turno → la República → cocina (guiso por mayor con el cocinero de turno) → el Liceo: **15 pasos** | `santuario1.md` #135–#140, #145 · `sanctuary-one/data/iniciacion.ts`, `domain/iniciacion.ts` | `ArrivalExam.cs`, `NewcomerInitiator.cs`, nuevo `Assets/Scripts/World/InitiationSteps.cs` (datos de los pasos) | M5 para la República y el Liceo (hasta entonces, saltarlos) | 🟨 código hecho ([iniciacion-por-pasos.md](iniciacion-por-pasos.md)); falta prueba en vivo |
| **M4 duelo-amistoso** | El **duelo amistoso** común a todos los santuarios: jugar con la criatura poderosa (bloquear, esquivar, recibir a propósito, responder con caricias, juego, alabanza, premios) hasta que se vincula; superar a las poderosas abre el santuario siguiente. En el s1: **ballena, orca, morsa, oso polar** (`progresion-santuarios.md`) | `duelo-amistoso.md` · `duelo-amistoso/domain/duelo.ts`, T22 | `Combat/FriendlyDuel.cs` (reglas), `FriendlyDuelCreatures.cs` (las 4 del s1 con fuentes, llave), `FriendlyDuelSession.cs` (tecla T, barras), prueba 156; enganche en `SanctuaryPlacement.PositionOf` (el jugador sube solo tras vincularlas). Doc: [duelo-amistoso.md](duelo-amistoso.md). Falta el probador (animaciones) | — | 🟩 |
| **M5 microcosmos-griegos** | **Academia** de Platón (Doménica pregunta, él lo hace; compañero en cada reto), **la República** (Calípolis, dentro de la mente de Platón, segundo nivel), **el Liceo** de Aristóteles (la Ética), con el **catálogo griego** (arquitectura, mobiliario y salas reales con fuente), entradas por las que se pasa y muebles alcanzables | `microcosmos.md`, `research/catalogo-griego.md` · `microcosmos/data/{republica,liceo,catalogo-griego,retos-academia,casa-olinto}.ts` | nuevo `Assets/Editor/CivicBuilder.Grecia.cs`, retos en `CodeShip/`, `docs/microcosmos/microcosmos-grecia.md` | — | ⬜ |
| **M6 grimorio-talla** | El **grimorio** como conmutador abajo al centro (cambia los botones del mando por hechizos), el **hechizo de talla** (los insectos gigantes entran a las áreas humanas a su talla), **cambiar de marcha andando**; «**Acelerar**» al nadar y volar, y pasar de nadar a volar | `grimorio.md`, `ux-acciones.md`, `hud.md` · `ui/action-pad.ts`, `magia/` | `UI/` del mando táctil y del grimorio (`mandos-tactiles.md`), `Control/` del nado | — | 🟨 PR #340 ([grimorio-y-marchas.md](grimorio-y-marchas.md)); falta «pasar de nadar a volar» (con el vuelo del s3, M9/M10), quién enseña la talla y la prueba en vivo |
| **M7 morfologia** | **Librería de morfología por especie** (huesos/segmentos con proporciones con fuente; caras, ojos, antenas; emociones) para la fauna del s1 (incluidos morsa, zorro y lobo árticos, liebre, reno, buey almizclero, pingüinos) y del s3 (insectos de la nave, 8 mamíferos y 10 aves de fuera), **fases** (larva, ninfa, pupa) y la **galería de conductas** (madre y cría, defenderse, atacar, nido, poner huevos, nacer, metamorfosis; filtros) | `morfologia.md` · `fauna/data/morfologia/*` | datos en `Assets/Scripts/Microcosmos/InsectMorphology*.cs` y `Body/`; galería en `InsectGallerySceneBuilder.cs` y `GalleryExplorer.cs` | — | 🟩 #344 [morfologia-especies.md](morfologia-especies.md) |
| **M8 insecto-humanos** | Los insectos se vuelven **insecto-humanos erguidos**: el último par de patas, dos piernas grandes; las demás, **brazos con mano** (sustituye a los centauros de aquí, regla 5), con sus animaciones por tarea empezando por el yoga | `morfologia.md` (T10) · `insecto-humano*.ts` | `CubeInsect*.cs`, `Microcosmos/` de los mirmidones | M7 | 🟨 PR (falta probar) [insecto-humanos-erguidos.md](insecto-humanos-erguidos.md) |
| **M9 s3-montana** | El **santuario 3 (el Aéreo)** como **montaña hueca**: pirámide de 520 × 335 m, compuertas a ras de suelo con túneles hasta los muelles, islas de fuera (entrenamiento con helipuerto, lanzadera, parque energético, glaciar), muros de paneles ISS con **murales de 7 culturas** (rollo de Qingming), **Vía Láctea continua** con el sistema solar, tres sistemas cercanos y **Sagitario A\*** en la punta; los **edificios-árbol del s1 tal cual** dentro, pisos que nacen de los muros (E1–E16), **árboles colosales tipo glicinia** de bloques girados | `santuario3-estructura.md` (canónico, §1–§13), `montana-hueca.md`, `edificios-y-pisos.md`, `research/{glicinia,cielo-nave-y-pinturas}.md`, `rendimiento-nave.md` | nuevo `Assets/Editor/Sanctuary3SceneBuilder*.cs` (por partes, W5/W13), `docs/areas/santuario3.md` con su inventario | M2 no; F-pisos del s1 sí (los edificios se copian) | ⬜ |
| **M10 s3-vida** | La vida del s3: **bioma** (insectos gigantes ×400 de su largo real, 1 por persona, rutinas por especie: vuelan, comen, se posan), **Carbonífero**, **larvas del lago**, plantas; los **17 insectos encargados** (solo bajo la Magnate) que dirigen el **entrenamiento de astronauta** por puestos, inician a los nuevos y tienen jornada; la **abeja gigante** que nace en su celda flotante y es miembro como el pulpo; superar a los 17 en duelo abre el **santuario 4** | `bioma-s3.md`, `carbonifero.md`, `larvas-lago.md`, `maestros-s3.md`, `santuario3-puestos.md`, `pupa-abeja.md` · `aerial-sanctuary/{data,application,domain}` | nuevo `Assets/Scripts/World/Sanctuary3*.cs`, `Fauna/GiantBee*.cs`; puestos en `WorkRoster` | M1, M4, M7, M9 | ⛔ |
| **M11 retos-trazos** | En el s3 los retos se hacen **dibujando con el dedo un compuesto químico real**, glifo a glifo (varita) | `retos-trazos.md` · `trazos/*` | `CodeShip/TraceChallenge*.cs`, `Tests/TraceChallengeTest.cs`; doc [retos-trazos.md](retos-trazos.md). Lo abren M9/M10 con `OpenForChore` | — | 🟩 #341 |
| **M12 globo (F5)** | El globo de agua del s1 con su boquilla y fauna somera, donde nace el pulpo (ya planeado) | `rediseno-pisos-arboles.md` F5 · `data/globo.ts`, `layout.ts aquarium()` | `World/WaterGlobe.cs` (forma, luz por profundidad, correa de la fauna), `Editor/SampleSceneBuilder.Globo.cs` (menú «Build globo de agua del s1 (F5, sin rehacer el Blockout)»; en el Blockout solo con `GlobeInBlockout`), `WaterZone.above`/`ColumnSurface` (se nada de la boquilla a la cima), prueba `GloboAguaTest` (g166). Falta el probador: construirlo con el menú en la SampleScene, guardar, grupo 166, medir rendimiento (W5/W13), nadar dentro, ver al pulpo nacer y salir por la boquilla | Blockout en el PC | ✅ construido en SampleScene y g166 28/0 (2026-12-07); falta a mano: nadar a la cima, ver nacer el huevo, fps/memoria |

## Olas

- **Ola 1 (en paralelo, solo código, en la nube):** M1, M3, M4, M5, M6, M7, M11.
- **Ola 2:** M2 (tras M1), M8 (tras M7).
- **Ola 3 (en el PC de Berón, una a la vez):** M12, M9; después M10.
- Probar en vivo lo de cada ola lo hace el probador único.

## Registro

| Fecha | Qué |
|---|---|
| 2026-12-07 | Revisado 63a5b86..85f426f, plan escrito y ola 1 repartida |
| 2026-12-07 | M7 hecho: librería de morfología (83 especies), gestos, 276 conductas y galería `Galeria_Morfologia` (falta probar en el Editor) |
| 2026-12-07 | M8: insecto-humanos erguidos (17 esqueletos, 16 tareas comprobadas contra CodeShip) en la galería y en el microcosmos (`InsectHumanForm`, sustituye al centauro en 6 especies); prueba g165 |
| 2026-12-07 | M12 en código: globo de agua del s1 (capas de `WaterZone`, boquilla al mar, luz por profundidad, fauna somera, pulpo cableado), menú propio sin rehacer el Blockout; prueba g166 (falta probar en el Editor) |
