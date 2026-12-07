---
resumen: "PB-171 M3: la iniciación como 15 pasos (CodeShip 85f426f). El examen de llegada son 8 retos de equipo en el hospital con el médico de turno, cada paso del reto con su animación en su sitio; luego virtualización, Magnate → yoga, República, Magnate → cocina, Liceo (los griegos, con M5)."
temas: [iniciacion, retos, hospital, codeship, examen, jornada]
estado: vigente
codigo: [InitiationSteps, ArrivalExam, NewcomerInitiator, AreaInitiator]
retos: [ini-recepcion, ini-biocontrol, ini-constantes, ini-auscultacion, ini-frotis, ini-ecg, ini-vacuna, ini-apto]
---
# La iniciación por pasos (PB-171, lote M3)

Portada de CodeShip (`integracion` 85f426f): `src/modules/sanctuary-one/data/iniciacion.ts` (los pasos y sus retos) y
`domain/iniciacion.ts` (en qué paso va; `santuario1.md` #135–#140, #145). Berón (2026-11-29, en CodeShip): «la iniciación…
ahora mismo solo son animaciones, pero debería pasar al modelo del microcosmos de Platón… por medio de retos se realizarían
las animaciones… animaciones que involucren a varios personajes… ya existen las jornadas para decidir al compañero».
El examen en sí (qué se hace al llegar a una base polar y por qué) sigue en
[iniciacion-medica-investigacion.md](../areas/iniciacion-medica-investigacion.md).

## Los 15 pasos (`InitiationSteps.All`)

| # | Paso | Dónde | Quién | Cómo se hace aquí |
|---|---|---|---|---|
| 1 | Bienvenida, expediente y cuestionario | Mesa del médico, de pie | médico de turno | reto de 5 pasos |
| 2 | Biocontrol: botas, ropa y manos | Lavabotas, de pie | médico de turno | reto de 5 pasos |
| 3 | Constantes: temperatura, oxígeno y tensión | Silla de exámenes | médico de turno | reto de 5 pasos |
| 4 | Auscultación | **sentado en el borde de la camilla** | médico de turno | reto de 4 pasos |
| 5 | Frotis nasal | Silla de exámenes | médico de turno | reto de 5 pasos |
| 6 | Electrocardiograma de 12 derivaciones | tumbado en la camilla | médico de turno | reto de 6 pasos |
| 7 | La vacuna que falte | Silla de exámenes | médico de turno | reto de 5 pasos |
| 8 | Apto: las tres reglas | Mesa del médico, de pie | médico de turno | reto de 5 pasos |
| 9 | Primera virtualización | tanque | — | hoy **Ambrosio**; con M5, la Academia de Platón |
| 10 | La Magnate lo lleva a la sala de yoga | | Magnate | `Magnate` → `AreaInitiator` (ya existía) |
| 11 | Upa-yoga de cuello y hombros | esterilla | quien esté de turno | `AreaInitiator.Kind.Yoga` (ya interactivo: lanza cada asana) |
| 12 | La República (segundo nivel) | tanque | — | **se salta** hasta M5 |
| 13 | La Magnate lo lleva a la cocina | | Magnate | `AreaInitiator` |
| 14 | Guiso por mayor para el personal | cocina | cocinero de turno | `AreaInitiator.Kind.Kitchen` (ya interactivo: lanza cada paso) |
| 15 | El Liceo de Aristóteles | tanque | — | **se salta** hasta M5 |

Un paso de virtualización sin escena (`scene` vacío) se salta (`InitiationSteps.Skipped`): el HUD cuenta los que existen
(«Iniciación 3 de 13»). Cuando M5 tenga las escenas, basta con poner su nombre en `scene`.

## Cómo se juega un paso del examen

- Cada paso tiene su **reto** (`ChoreTemplate` con `ChoreKit.StepChain`: un reto por paso del procedimiento real, `{bien|mal|mal}`
  pide el valor; fuentes de CodeShip: USAP, COMNAP/SCAR, CDC, Bates, ACT Ambulance, NSF/IAATO…).
- El recién llegado va solo a su sitio (orquesta), se sienta, se tumba o se queda de pie, y el médico de turno (el de la
  jornada: `WorkdayDirector` fija `NewcomerInitiator.Current`; sin jornada, Linduarda) va al suyo.
- **Jugador:** se abre la hoja de retos (`CodeChallengeSheet.OpenRun`). Cada acierto pone **su animación**
  (`ArrivalExam.Beat.subs`: fotogramas A/B del que examina y del examinado, y sus herramientas: tablet, linterna, cepillo,
  termómetro, pinza, manguito, estetoscopio, hisopo, electrodos, jeringa, credencial). Hecho el último, se ve 2,5 s y sigue.
  Si falla, «Reintentar»; si cierra la hoja a medias, se vuelve a abrir a los 3 s; a los 240 s el médico termina el paso con él.
- **IA o pruebas:** los pasos se animan solos, uno tras otro (`seconds / pasos`, mínimo 2,5 s cada uno).
- De un paso al siguiente siempre cambia lo que hace uno de los dos (como `iniciacion.test.ts` de CodeShip); una
  herramienta `null` es tener las manos vacías. La misión virtual `enf_iniciacion` (`VirtualInPlace`) enseña cada paso con
  su animación del medio (`Beat.Main`).
- Cada paso hecho se apunta (`InitiationSteps.Mark`): el examen en `NewcomerInitiator`, la virtualización al meterlo en el
  tanque, y la Magnate y el área en `AreaInitiator` (al empezar y al terminar; solo si viene de la iniciación por pasos).
  El progreso vive en memoria durante la partida (no se guarda).

## Pendiente para el probador (PC de Berón)

- Sentado en la camilla (auscultación): `ArrivalExam.PatientSpot` lo sienta **de través**, en el costado largo que da al área
  (`SideFront`: de los dos lados ±x de la camilla), mirando afuera, sobre el «Acolchado»; el médico, delante y a un lado de
  sus rodillas. Comprobar que las piernas cuelgan y no se solapan.
- Que la hoja de retos no tape del todo la animación (en el examen no se recoge como en `StepAnimator`).
- Las 8 pruebas en cadena (`ExperienciaJugadorTest`) y `[CS-99]` en `ChoreLibraryTest`.

## Prueba en vivo (2026-12-07, master 6fe95eb)

- La cadena pasa y la hoja de retos no tapa la animación.
- **Fallaba la auscultación:** «se sienta» y aparecía de pie junto a la camilla (H17). A la IA, `Teleport` le hacía
  `ag.Warp` y el `NavMeshAgent` la dejaba en el suelo: ahora se le apaga mientras está sentada o tumbada (`HoldDown`).
- **Re-test (378f348):** nadie mueve al jugador (0 avisos con `LogTeleports`), pero queda a 1,46 m sobre el pivote y a
  ~0,35 m de él en planta: la altura de sentado, en el mismo borde. `Center()` mide todo el mueble y el taburete (x +0,7) y
  el rótulo lo desplazaban ~0,2 m hacia un costado. Ahora `Center()` de un mueble sin asiento con acolchado es el centro del **acolchado** (vale para sentarse, tumbarse, acercarse, el sitio del médico y levantarse). `KeepSeated` se
  quitó (no hacía falta). Un segundo después de sentarlo, el registro dice cómo quedó: «cómo quedó en «Camilla»: cadera a …,
  rodilla … por debajo de la cadera (sentado ≈ 0, de pie ≈ 0,45)…». Si sigue de pie, esa línea dice si es la postura.

## Diferencias con CodeShip

- En CodeShip la paciente es Doménica; aquí, el recién llegado (Kushal) o cualquiera sin certificar.
- El lavado de manos ya no es un paso aparte: es el último del biocontrol (como en CodeShip). Temperatura y tensión van
  juntas en «Constantes».
- Con M5 (PR #343) la República y el Liceo serán `GreekMicrocosmos.Republica` y `GreekMicrocosmos.Liceo`: se enganchan
  en un cambio aparte cuando se fusione.
- Tras el yoga, aquí la Magnate aún lo lleva al río de Sakshi y al huerto (`Magnate`); CodeShip no los tiene. Se deciden con M5.
