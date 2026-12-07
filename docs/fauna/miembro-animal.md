---
resumen: "Base común de los animales gigantes miembros del santuario (pulpo del s1, abeja del s3): edad, etapas, tamaño, vida, lecciones en orden, día de cría → jornada, turnos y guardado. Portado de CodeShip (PB-171 M1)."
temas: [fauna, pulpo, abeja, jornada, codeship]
estado: vigente
codigo: [AnimalMember, AnimalMemberStore, WorkRoster, AnimalMemberTest]
---
# Animal miembro del santuario (PB-171, lote M1)

Berón (2026-11-29 para el pulpo, 2026-12-07 para la abeja): «la abeja gigante debe seguir la lógica del pulpo… que luego
sea miembro del santuario, entrenado para realizar tareas adecuadas a su tamaño». Portado de CodeShip
`src/modules/fauna/domain/miembro-animal.ts` (commit `85f426f`), con los mismos casos de prueba.

## Qué es

Un animal gigante que nace en el santuario (el pulpo de su globo, lote M2; la abeja de su celda flotante, lote M10):

- **Edad**: un día del santuario es un día de su vida (`AnimalMember.Now(día, hora)` = día + hora/24).
- **Etapas** de su especie (`Species.stages`, desde una edad en días), **tamaño** que crece `grows` hasta `adultDays`
  y luego se queda (un insecto tras su última muda: `grows = 0`), y **vida** (`lifeDays`).
- **Lecciones en orden**, como un bebé humano (hablar, dibujar, su entrenamiento): solo cuenta la siguiente.
- **Su día**: el de cría (`babyDay`) mientras aprende; cuando sabe todas, **su jornada** (`workday`). Las horas dan
  la vuelta a las 24.
- **Turnos**: las horas de un tramo repartidas entre n sitios (`TurnAt`; p. ej. los árboles que revisa el pulpo).

## Código

- `Assets/Scripts/LifeCycle/AnimalMember.cs`: el miembro y su especie (`Species`, `Stage`, `Segment`), lógica pura y
  su línea de guardado (`Serialize`/`Parse`: `especie|n|nacido|lecciones`).
- `Assets/Scripts/LifeCycle/AnimalMemberStore.cs`: registro de especies, nacimientos (número siguiente por especie),
  lecciones y guardado en PlayerPrefs (`cs_miembros_animales`); en pruebas usa otra lista en memoria y no toca la partida.
- `WorkRoster.AnimalDay(día)` lee el almacén (la única lista; `animalSource` solo para pruebas): cada `DayPlan.animals` lleva el día de los vivos. **No
  ocupan horas de personas** (su jornada es aparte, adecuada a su tamaño).
- Prueba: `AnimalMemberTest` (grupo 151).

## Pendiente (otros lotes)

- M2 (hecho, [pulpo-gigante.md](pulpo-gigante.md)): la especie pulpo (*Octopus vulgaris*, 540 días; 12 lecciones; jornada de guardias, alimentar orcas y focas,
  revisar árboles) y quien llama a `AnimalMemberStore.Born`/`Learn` (el reparto ya los ve). Que la etapa del `Anima` en escena salga de `AnimalMember`, no de otro reloj.
- M10: la especie abeja gigante.
