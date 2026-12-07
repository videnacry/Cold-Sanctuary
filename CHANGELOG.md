# Changelog

Resumen por PR fusionado en `master`, el más reciente arriba. Una línea por cambio; el detalle está en
el PR, en `git log` y en [`docs/checklist.md`](docs/checklist.md) (Historial).
Al fusionar un PR, añade su línea en «Sin publicar» o en el mes en curso.

## Sin publicar
- PB-171 M12: el globo de agua del s1 (F5): capas de agua de CodeShip sobre una boquilla al mar, luz por profundidad, fauna somera y el pulpo gigante cableado; menú propio sin rehacer el Blockout (en el Blockout, apagado); piel azul translúcida sin niebla; probado en SampleScene, g166 28/0; solo se nada en las celdas que dibuja la piel.
- Re-test del duelo: al salir del microcosmos, Kushal ya no se queda con su insecto-humano erguido (pequeño y vestido como él) dentro del cuerpo.
- Hawthorne (re-test 12-07): cada personaje en su sitio: los 12 oficios de la nave en su puesto y los vecinos en su casa, a ≥ 2 m (los que comparten mueble se reparten alrededor, `MicroJornada.SpotOf`; `CivicBuilder.SpreadFolk` en todos los pueblos); prueba MIC-100.
- M4 re-test: en el duelo amistoso el jugador y la criatura quedan sujetos (nada los mueve) y se ven la embestida, la esquiva y el retroceso.
- H17, re-test: en la camilla, el sitio sale del centro del acolchado (el taburete lo desplazaba); fuera `KeepSeated`.
- PB-171 M8 (re-test): el insecto-humano erguido ya no deja útiles ni manguitos flotando donde estaba el centauro, coge con su propia mano y esconde las alas bajo la ropa o los élitros.
- PB-171 M3, re-test (H17): sentado o tumbado en el examen, la IA sin NavMeshAgent y el jugador devuelto a su sitio si algo lo saca (con aviso de quién).
- PB-171 M8: insecto-humanos erguidos de CodeShip (dos piernas y cuatro brazos con mano, 16 tareas de yoga y jornada) en la galería de morfología y en el microcosmos, en lugar de los centauros.
- PB-171 M2: el pulpo gigante del s1 (huevo con los estadios de Naef, miembro con 12 lecciones y su jornada; cuerpo y posturas de la librería de morfología de M7, con las proporciones de su edad), portado de CodeShip.
- PB-171 M7: librería de morfología por especie de CodeShip (83 especies del s1 y s3 con fases, 10 gestos), 276 conductas con reparto y la galería `Galeria_Morfologia` con filtros y ficha.
- PB-171 M3: la iniciación por pasos de CodeShip: el examen de llegada son 8 retos de equipo con el médico de turno y una animación por paso; 15 pasos con su progreso (`InitiationSteps`).
- PB-171 M11: retos de trazos de CodeShip: dibujar con el dedo un compuesto químico real, glifo a glifo, con su molécula 2D al final (hoja nueva, 21 compuestos, tabla de retos del s3, pruebas TR-01…27).
- PB-171 M6: Grimorio como botón central que pone el mando en modo hechizos, hechizo de talla (`talla()`, `TallaBody`), marchas x1–x9 en L/R y B «Acelerar» nadando (×2,2, real).
- PB-171 M4: duelo amistoso (de CodeShip): jugar con ballena, orca, morsa y oso polar hasta vincularlas; superarlas abre al jugador el santuario siguiente (prueba 156).
- PB-171 M1: base común de los animales miembros del santuario (`AnimalMember`, guardado, su día en el reparto), portada de CodeShip.
- PB-171: plan para migrar la ola de diciembre de CodeShip (pulpo, santuario 3, iniciación por pasos…) en 12 lotes paralelos.
- PB-170 F1b: salas de yoga de 20 m (2 pisos, 8 esterillas) y conciertos en el círculo de la asamblea (D4); el piso de conciertos, sin butacas, con 2 salas de ensayo y el almacén de instrumentos.
- Revisión de #334: fuera el código muerto de las butacas de Música (`SeatRow`, `SeatRed`, `MusicRows`, `MusicRowSeats`), el «concierto» del horario libre ya no pasa por Música y piso-musica.md con las plazas nuevas.
- Revisión de #332 (laboratorios): fusionado; comentario de la torre de Ciencias al día y restos menores en PENDIENTES.
- PB-170 F1b: laboratorios de Química y Biología, cada uno en un piso (antes dos cada uno); Ciencias de 4 niveles a 2.
- PB-170 F1b (W9, #330): la sala de bailes es el primer sitio de «Bailar» en el horario libre (si su piso no está en obras).
- Revisión de #328 (piso «Salas»): fusionado; restos menores en PENDIENTES y checklist.
- PB-170 F1b: piso «Salas» (Ballet en obras y sala de bailes en el último piso de estudios de Música; Entrenamiento con un piso menos); la prueba 64 compara pisos de yoga por índice.
- Revisión de #326: la caja del gimnasio, de 40 × 38 (`FitAreaBox`, compartido con el Textil); sin restos de «Cardio y zona libre» en `AreaCapacity`; `GymCarpetSpot` (sin uso) fuera; gimnasio de 20 plazas también en `FloorOrganization`.
- PB-170 F1b: piso «Gimnasio y cardio» (10 máquinas × 2, cardio y zona libre en un piso de 40 × 40; Gimnasio 20 plazas); TankSpot fuera de las zonas de otras áreas; la guardia ya no sale del piso.
- Revisión de #324: la caja del piso del Textil, de 40 × 38 (sus bordillos cruzaban el huerto y el estudio; su «Mat» dejaba fuera parte del estudio).
- PB-170 F1b: piso mixto «Textil y huerto vertical» (el huerto, zona de 18 × 30 m del piso del Textil).
- PB-170 F1b: piso mixto «Asambleas y guardia» (la guardia, zona de 16,5 × 18 m del piso de Asambleas; Servicios, 4 → 3 niveles).
- PB-170 F1b: piso mixto «Cría y carne cultivada» (el laboratorio, zona de 18 × 30 m del piso de la Cría; Servicios con un piso libre).
- PB-170 F1b: piso mixto «Mecánica y garaje» (Producción, 3 → 2 niveles); `AreaCapacity.Check` da línea a las actividades con todos sus puestos en obras (prueba 75); detalle en la prueba 113.
- PB-170 F1a del rediseño de pisos: losas de 40 × 40 m en todas las torres-árbol (Entrenamiento y Producción apartados 5 y 3 m), regla T27 y avisos `[Pisos]` de pisos a medias (`FurnitureSpacing.FillOf`), un piso por centro de entrenamiento (`Amplios` apagado), ocio de los centros por plazas y prueba 143.
- PB-170 F0 del rediseño de pisos: J16/S13/J36 y T1 reescritas (un piso por actividad, entrenamiento por plazas), regla T26 y `FloorOrganization` (marcas de cada piso y reorganización por cálculo), reparto del entrenamiento por plazas en `WorkRoster` y prueba 142.
- PB-170: plan del rediseño de pisos y edificios-árbol portado de CodeShip, en [`docs/areas/rediseno-pisos-arboles.md`](docs/areas/rediseno-pisos-arboles.md) (espera decisión).
- PB-170: propuesta para portar los cambios del santuario 1 de CodeShip (listas 6.ª–16.ª) en [`docs/sistemas/portar-codeship-s1.md`](docs/sistemas/portar-codeship-s1.md).
- Docs organizados por carpeta (191 movidos con `git mv`, 3568 referencias reescritas en docs y `.cs`), cabecera `resumen/temas/estado/codigo` en cada doc, índice generado y buscador `tools/docs.py` (`find`, `de`, `temas`, `check`) con su CI `docs.yml`.
- Documentación para ahorrar tokens: `CLAUDE.md` corto, [`docs/ARQUITECTURA.md`](docs/ARQUITECTURA.md) (mapa de carpetas y sistemas), [`docs/README.md`](docs/README.md) (índice de docs) y este `CHANGELOG.md`.

## 2026-11
- #306 Edificios: 10 edificios-árbol, gimnasio de 3 plantas, dojo y ballet en obra, 25 pueblos de microcosmos desde mapas reales, horario libre, submarinos de obra y hospital, jardines frutales, reparto de jornada, alimentador de depredadores.
- #301 Microcosmos del río, sala de yoga y gimnasio.

## 2026-10
- #300 Alfombras voladoras en vez de escaleras/puentes, plantilla de microcosmos, iniciación y muebles a medida.
- #299 Experiencia del jugador: examen de llegada, tanque e historia de Ambrosio.
- #298 Hechizo «progreso»: checklist de historias y misiones.
- #297 Revisión del código: 5 fallos y 2 limpiezas.
- #296 Edificios de investigación (Química, Biología, Física) y central nuclear de producción.
- #295 Arranque jugable: pruebas a petición, lanzador sin selección por defecto, mallas combinadas.
- #293, #294 Restaurante real: cocina en toda la planta, comedor en anillo y servicio con camarero.
- #292 Microcosmos: suelo navegable sin islas.
- #290 Hospital v2 (capacidad ×4) + hospital veterinario.
- #287 Hábitos naturales en el mundo principal (LOD, descanso, censo marino, ordeño).
- #286, #288, #289, #291 Fauna y conducta de las eras: 13 insectos-humanos con ciclo de vida, prefabs automáticos.
- #272, #276–#278 Enfermería → Hospital de 2 plantas; huerto asiático; microcosmos sin escenas huérfanas.
- #258 Escaleras verticales en todas las plataformas.
- #247–#256 Yoga por respiraciones, Ashtanga primaria, enseñanza interactiva, hechizos aprendibles, iniciaciones de Linduarda y Goluis, salto temporal al dormir.
- #205–#212 UI de pensamiento, control por necesidad, campo de pensamientos, charlas, restaurante jugable, hechizos por teclado + colas tipo Sims, AnymaFactory, Saludo al Sol, 22 platillos.

## 2026-09
- #204 Manual de Unity + nivel de los peloteros.
- #197–#203 Percepción por órganos sensoriales, HUD declarativo, fauna de la era del fuego, Linduarda.
- #181–#196 Era pre-Ambrosio (origen de Sakshi), Guardián/apremios/observación, modelos científicos (PAD, Big Five), Anima concreta (adiós `SimpleAnima`), CODEMAP + CI.
- #174–#180 Microcosmos como escena propia; Ambrosio en 4 rebanadas.
- #164–#173 Santuario 1 a fauna de hielo: krill, pingüino, orca, fitoplancton, bancos de peces, LOD, sueño día/noche.

## 2026-08
- #135–#163 Motor de volición, navegación por rastros (`TraceField`), `TestProbe`/`TestRunner`, celo, reproducción, enfermedad, inanición: ciclo de vida completo y mundo vivo.
- #126 Se borra la jerarquía `Carnivore`/`Herbivore`.
- #62–#86 `SpellBase` unificada, alma por mezcla, alma compartida, `BondPillar`, retirada de `CompanionBase`, humores y estrés químico.
- #44–#55 Reservas de magia, coste real de hechizos, `QuarkReserve`, minijuego de descomposición.
- #23–#43 Stats como verdad, `CreatureRig`, modelo de emoción, transformación, depredación por stats, composición, química y metabolismo.

## 2026-07
- #1–#22 Plano mágico y meditación, mundo mob, avatares, tríada Micro/Meso/Macrocosmos, farming, aptitudes y margas, mente, control intercambiable, Forja/Mecánica, upa-yoga.
