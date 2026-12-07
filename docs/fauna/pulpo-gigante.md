---
resumen: "El pulpo gigante del santuario 1: nace del huevo del globo (estadios de Naef, dos inversiones, sale por la boquilla), es miembro del santuario con el ciclo de Octopus vulgaris, aprende 12 lecciones como un bebé humano y luego tiene su jornada. Portado de CodeShip (PB-171 M2)."
temas: [fauna, pulpo, globo, jornada, lecciones, codeship]
estado: vigente
codigo: [MorphFigure, MorphGestures, GiantOctopus, GiantOctopusLessons, GiantOctopusBody, GiantOctopusDirector, GiantOctopusTest, AnimalMember, AnimalMemberStore]
retos: [pul-balbuceo, pul-palabras, pul-frases, pul-conversar, pul-garabatos, pul-formas, pul-ballena, pul-camuflaje, pul-frasco, pul-brazos, pul-fuera, pul-tinta]
---
# El pulpo gigante del santuario 1 (PB-171, lote M2)

Berón (2026-11-29): «este pulpo será un miembro del santuario y tendrá su ciclo de vida de pulpo pero tendrá inteligencia
humana… se le enseñará como a un bebé humano, a hablar, a dibujar, y se le dará un entrenamiento especial… cuando aprenda
todo pasará a tener su propia jornada… no nacerán más pulpos gigantes hasta dentro de una hora». Portado de CodeShip
`85f426f`: `docs/design/pulpo-gigante.md`, `docs/research/pulpo-desarrollo.md`, `sanctuary-one/domain/pulpo*.ts`,
`data/pulpo-lecciones.ts`, `fauna/data/morfologia/pulpo.ts`. La base común con la abeja es [miembro-animal.md](miembro-animal.md) (M1).

## El huevo en el globo (`GiantOctopus.LookAt`, `GiantOctopusDirector`)

- **Real** (*Octopus vulgaris*; Deryckere et al. 2020, BMC Dev. Biol. 20: 7, estadios de Naef 1928): nace tras ~1 mes a 19 °C,
  que aquí dura los minutos del ajuste (`eggMinutes`, 3 por defecto; CodeShip: 1, 3, 10 o 120). El huevo cuelga con el
  pedúnculo arriba; el blastodisco empieza abajo y en el estadio VII pasa arriba (**primera inversión**); el embrión gasta el
  vitelo; en el XIX se enrosca, se da la vuelta y se estira (**segunda inversión**); nace por abajo, **el manto primero**.
- **Nada encoge**: un solo modelo de por vida con las proporciones reales de su edad (`GiantOctopus.ProportionsAt`): nace con
  los brazos de un tercio del manto (3 ventosas), algo más que el manto a los 60 días, tres veces de adulto (Fernández-Gago et
  al. 2017; Jereb et al. 2016). El manto crece un 20 % (ficción). De joven abarca **dos tercios del globo** (Berón 2026-11-28).
- **Ficción**: el tamaño (el recién nacido, 0,4 del globo; el huevo, medio globo y algo más ancho que el real).
- **Sale por abajo**: baja a chorro hasta la boquilla y por ella al mar; ahí nace el miembro (`AnimalMemberStore.Born`).
- **Sin caja invisible**: ni el huevo ni el pulpo llevan colisionadores. El corion se dibuja con cuatro aristas opacas (en
  CodeShip es transparente; aquí todo es opaco) que se desvanecen al nacer.
- **El globo queda vacío una hora real** y luego otro huevo; cerca del globo se lee el estadio o cuánto falta.

## Miembro del santuario (`GiantOctopus.Species`)

- **Ciclo de vida** (Mangold 1983; Iglesias et al. 2007; Anderson et al. 2002): bebé (dos meses, como la paralarva), joven
  (60 d), adulto (300 d), mayor (450 d); vive 540 días. Un día del santuario es un día suyo. Se guarda con `AnimalMemberStore`.
- **Cuerpo** (`GiantOctopusBody`): una sola versión del pulpo, la de la [librería de morfología](../sistemas/morfologia-especies.md)
  (M7): `MorphFigure` con el esqueleto de su edad (`GiantOctopus.SkeletonAt`: el adulto de la librería con los brazos, el grosor,
  las ventosas, la cabeza, los ojos y el manto de esa edad) y las posturas de `MorphGestures.OctopusPose`: **chorro**, **paraguas**
  (flota con los brazos abiertos y las puntas hacia arriba, nunca caídos), **enroscado** (duerme), **agarrado** (en un tronco),
  plegado (en el huevo), mezcladas sin saltos.
- **12 lecciones en orden** (`GiantOctopusLessons`), cada una una misión de retos (`ChoreKit.StepChain`, un reto por paso,
  los errores como respuestas malas), con el botón «Enseñar al pulpo…» cuando está cerca y no duerme:
  - **Hablar** (CDC, «Learn the Signs. Act Early»): balbuceo por turnos, primeras palabras, dos palabras, conversar.
  - **Dibujar** (Lowenfeld y Brittain 1987; Gesell): garabatos con tinta, círculo-cruz-cuadrado, una ballena.
  - **Entrenamiento**: camuflaje a voluntad (Hanlon y Messenger 2018), abrir un frasco (Fiorito et al. 1990), cada brazo una
    tarea (Young 1971; Hochner 2012), salir del agua y volver (Huffard 2006), tinta y chorro para avisar (Derby 2014).
  Mientras aprende responde a su modo: colores que cambian, nubes de tinta, el brazo R1 trabajando, el camuflaje.
- **Su jornada** cuando sabe todo (horas: supuesto): 0 h duerme en su guarida bajo el globo · 6 h guardia por el mar · 9 h da
  de comer a orcas y focas · 11 h come · 13 h **revisa y repara los edificios-árbol**, uno tras otro (`GiantOctopus.TreeAt`) ·
  17 h guardia · 20 h duerme. La lleva el plan del día (`WorkRoster.AnimalDay`); no ocupa horas de personas.

## Para el probador (escena)

`GiantOctopusDirector` va en un objeto del santuario 1. Campos: `globe` (centro del huevo), `globeAcross`, `nozzle`, `den`,
`sea` + `seaRadius`, `feeding`, `trees` (troncos), `waterY`, `eggMinutes`. Sin globo asignado, el huevo está en el propio
objeto. El globo real es el lote M12 (F5 de [rediseno-pisos-arboles.md](../areas/rediseno-pisos-arboles.md)). Avisos: `[Pulpo]`
y `[Miembro]`. Prueba sin escena: `GiantOctopusTest` (grupo 152).

## Pendiente

- Colocado por el globo de M12 (`SampleSceneBuilder.Globo.cs`, menú «Build globo de agua del s1»; prueba g166): falta probarlo en vivo; compilar en el PC de Berón (`tools/verify-compile.sh`).
- De CodeShip sin portar aún: la animación de Doménica en cada paso de la lección (`PASOS_LECCIONES`: pedir, respirar, dar la mano) y la recompensa «compañía» de cada lección; una tecla de `GameKeys` para «Enseñar».
- Fase 2 de CodeShip: domesticar a los demás animales marinos, su criadero marino, desviar el iceberg, ayudar en la obra.
