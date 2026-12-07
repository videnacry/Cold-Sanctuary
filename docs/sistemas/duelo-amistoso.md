---
resumen: "Berón 2026-12-07 (PB-171 M4, de CodeShip): superar a las criaturas poderosas de un santuario es jugar con ellas como con un gatito (bloquear, esquivar, dejarse atinar, caricias, juego, alabanzas, premios) hasta que descargan su tensión vinculadas. En el s1: ballena, orca, morsa y oso polar; superarlas abre el santuario siguiente."
temas: [combate, fauna, progresion, vinculo, santuario]
estado: vigente
codigo: [FriendlyDuel, FriendlyDuelCreatures, FriendlyDuelSession, FriendlyDuelTest, SanctuaryPlacement, Progress]
retos: [jugar con la criatura poderosa hasta vincularla]
---
# El duelo amistoso: superar a las criaturas poderosas jugando con ellas

> Berón, 2026-12-07 16:30 (en CodeShip): «en sanctuary1 se va de jugar con los osos polares de modo que ellos aplican toda su
> fuerza y el jugador con los hechizos logra dominar a los animales resistiendo sus ataques y devolviéndoles respuestas
> amistosas, como jugar con un gatito: se le alienta a cazar la mano, se esquiva o bloquea sus ataques y se le devuelven
> caricias o juegos o bromas, también se reciben voluntariamente algunos ataques para que el gatito pueda liberar su deseo de
> atinar y no se frustre, y se le alaba y engrandece además de ofrecerle premios comestibles».

Portado de CodeShip `integracion` 85f426f: `docs/design/duelo-amistoso.md` y `src/modules/duelo-amistoso/domain/duelo.ts`
(mismas reglas y números), con las poderosas del s1 de su tarea T22 (en CodeShip aún en marcha). Es el «combate como juego»
de [world-topology-and-planes.md](world-topology-and-planes.md) §4.1: no se quita vida sino **tensión**.

## Reglas (`FriendlyDuel`, lógica pura)

| Qué | Cómo |
|---|---|
| La criatura | **tensión** (lo que descarga), **ritmo** (s de calma entre ataques), **paciencia**, y sus **ataques**: golpes (se bloquean o esquivan) y hechizos (solo se esquivan), con fuerza, aviso (s para responder), lado y gesto |
| Defensa (con ataque en el aire) | **bloquear** (un golpe; amortigua el 90 %), **esquivar** al otro lado del que viene (de frente, cualquiera), **recibir a propósito** (la mitad del daño; baja mucho su frustración y sube el vínculo). Sin respuesta golpea **sin control** (×1,3) |
| Cariño (entre ataques) | caricia, juego (moverle la mano: excita y descarga), broma, alabar, premio comestible (3 por duelo). Repetir la misma seguida vale la mitad cada vez |
| Frustración | sube con cada ataque que no atina (÷ paciencia), baja al atinar, al recibir, con alabanzas, bromas y premios; a 1 se va |
| Excitación | sube con cada ataque y con el juego: descarga antes, ataca antes (hasta un 40 %) y golpea más fuerte |
| Fin | **vinculada** (tensión 0 con vínculo ≥ 0,8), **cansada** (tensión 0 sin vínculo: otro día), **agotada** (sin energía), **frustrada** |

## Las poderosas del santuario 1 (`FriendlyDuelCreatures`)

Su tensión es su poder (`SanctuaryPower.OfSpecies`; si no está entre 1 y 4, la tabla de
[progresion-santuarios.md](progresion-santuarios.md): ballena 2,37, orca 2,24, morsa 2,13, oso polar 1,93). Los ataques son
conductas reales; el hechizo de cada una es un sonido real de su especie (que haga daño es licencia de juego). Fuerza, aviso,
ritmo y paciencia son licencia, calibrados con la prueba: jugando bien, 33–53 s; sin hacer nada te agotan en ~20 s.

| Criatura | Golpes | Hechizo | Fuentes |
|---|---|---|---|
| Ballena | golpe de cola, palmada de aleta pectoral, salto | canto | Dunlop et al. 2008, *Marine Mammal Science* 24 (conducta de superficie de la jorobada); Payne y McVay 1971, *Science* 173 (los cantos) |
| Orca | coletazo, embestida | ola que barre el témpano | Domenici et al. 2000, *J. Exp. Biol.* 203 (coletazos a los arenques); Pitman y Durban 2012, *Marine Mammal Science* 28 (*wave-washing*) |
| Morsa | colmillazo, empujón | campana | Fay 1982, *North American Fauna* 74 (colmillos y peleas de rango); Stirling et al. 1987, *Can. J. Zool.* 65 (cantos de golpes y campanas) |
| Oso polar | zarpazo, abrazo de lucha, salto | resoplido | Latour 1981, *Can. J. Zool.* 59 (juego de lucha de machos adultos); Stirling 1974, *Can. J. Zool.* 52 (caza de focas) |

## En el juego (`FriendlyDuelSession`)

Cerca (≤ 6 m) de una de ellas, **T** la reta (sin diálogo abierto). Mientras dura, el teclado del juego está mudo (`GameKeys.MenuOpen`, como el Grimorio) y las teclas del duelo se leen con `GameKeys.UiKeyDown`. Espacio bloquear · ← / → esquivar · ↓ recibir · 1 caricia · 2 jugar · 3 broma ·
4 alabar · 5 premio · Esc salir. Arriba, las barras (tu energía, su tensión, frustración, vínculo con el umbral) y en rojo el
aviso del ataque (gesto, lado, qué vale, tiempo). Vinculada, se guarda con `Progress` (misión `duelo:s1:<especie>`) y cuenta
«Poderosas superadas n/4».

**Sujetos (re-test 2026-12-07):** durante el duelo el jugador y la criatura quedan en su sitio: `PathMover.StepToward` no da pasos a
quien `FriendlyDuelSession.Holds` (ni la jornada, ni el horario libre, ni una misión los llevan); el cuerpo del jugador se sujeta
con `PlayerController.HoldBody` (el contador del proyecto: sin `HandleMovement`), el agente de la criatura se para (`isStopped`,
y al soltarla `Warp` a su ancla), y en `LateUpdate` los dos vuelven a su ancla. Encima va la coreografía de cubos: ella se echa atrás hasta 0,4 m mientras carga el ataque y se lanza hasta quedar a 1,2 m
al golpear (0,35 s); él da un paso de 0,9 m al lado al que esquiva, retrocede 0,5 m si le alcanza y un poco si bloquea o recibe.
El registro `[Duelo]` dice por qué acabó (resultado, Esc, sin criatura o sin jugador).

**La llave:** `SanctuaryPlacement.PositionOf` deja subir al **jugador** («Player» en la plantilla de la jornada, Kushal en los diálogos: `FriendlyDuelCreatures.IsPlayer`) de su santuario solo si, además de superar en
poder al jefe, venció en duelo a **todas** las poderosas de ese santuario (`FriendlyDuelCreatures.Cleared`). Los demás humanos
siguen subiendo solo por poder (sus duelos no se simulan). Un santuario sin poderosas definidas no cierra el paso.

Prueba: grupo 156 `FriendlyDuelTest` (lógica pura, sin escena; la de CodeShip más las 4 del s1 y la llave).

## Pendiente

- **Probador:** las poses de cubos encima de la coreografía (el gesto propio de cada ataque; el jugador se protege, abre los
  brazos, tiende la mano) y probar «T» junto a una orca o un oso en SampleScene. La ballena y la orca están en el agua: decidir
  si se juega desde el borde del hielo o nadando.
- Los hechizos aprendidos (grimorio, lote M6) como respuestas; la energía de partida desde las aptitudes del jugador.
- El s3 (17 insectos, lote M10) añade su fila a `FriendlyDuelCreatures.Of`; la abeja y el pulpo no cuentan.
- Tras vincular: darle de comer y beber (§4.1) y subir el vínculo con ese animal (`Bond`).
