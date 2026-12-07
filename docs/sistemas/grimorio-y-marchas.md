---
resumen: "PB-171 lote M6 (Berón 2026-12-07, portado de CodeShip T23 y de sus marchas): el Grimorio como conmutador abajo al centro que cambia los botones de la derecha por hechizos, el hechizo de talla (los insectos gigantes entran a las áreas humanas a su talla; la jugadora crece donde cabe), las marchas x1–x9 en L/R mientras se corre o se nada, y B «Correr»/«Acelerar»."
temas: [ui, magia, grimorio, controles, nado, codeship, santuario3]
estado: vigente
codigo: [Grimorio, JoyConMap, TouchControls, Gears, PlayerController, Talla, TallaBody, SpellConsole, SurfaceWalker]
retos: [JoyConTest]
---
# El grimorio, la talla y las marchas (PB-171 M6)

Petición de Berón en CodeShip (2026-12-07 17:53): «agrega el hechizo de tamaño para que los insectos puedan entrar en las
áreas humanas con un tamaño adecuado… implementa el grimorio: lo que imagino es que podemos tener un toggle que podría ser
un botón al tope bajo de la pantalla y en medio de los pads, y reemplaza los controles actuales por los botones de
hechizos»; «debería poder cambiar marchas mientras me muevo, por lo cual imagino que el cambio de marchas debería pasar a
los botones de la derecha»; «al nado le falta su versión de correr… ¿o lo llamamos acelerar?». Origen: CodeShip
`integracion` 85f426f, `docs/design/grimorio.md`, `ux-acciones.md`, `src/modules/magia/`, `src/ui/gear-pad.ts`,
`aerial-sanctuary/domain/gears.ts`, `sanctuary-one/domain/effort.ts`. Plan: [portar-codeship-2026-12.md](portar-codeship-2026-12.md).

**Se integró, no se duplicó** (regla 5): CodeShip copió su grimorio de este repo (`Grimoire.Knows`, `MagicReserves`), así que
aquí no entra su `Grimorio` de energía 0–1; se usa el `Grimoire` y el lanzador (`SpellConsole`) que ya había, y el
Grimorio de la ventana ([mandos-tactiles.md](mandos-tactiles.md) §5) gana el modo hechizos.

## 1. El conmutador del Grimorio (`Grimorio.PadMode`, `TouchControls`)

- Un botón redondo de 44 px CSS **abajo en el centro, entre los dos joysticks** (`TouchControls.Layout.grimorio`), con «≡» y
  «Grimorio»; tecla **F8** (H, la de CodeShip, ya es del upa-yoga). A 750 px CSS de ancho en horizontal cabe justo entre
  captura e inicio.
- Al tocarlo se vuelve violeta («Mando») y **X, A, B, Y, R y ZR** pasan a ser los hechizos que conoce el poseído, en el
  orden del lanzador (sin los de prueba): su número 1–6 y su nombre; el hueco vacío, apagado. **◄ ►** pasan la página;
  **inicio** es «Todos» (la ventana del Grimorio, también con los no aprendidos). Los joysticks y la izquierda siguen igual.
- Tocar un hechizo abre **su reto de código** y al acertarlo se lanza (la regla de Berón del 2026-11-20 sigue).
- Teclado: F8 pone el modo; **teclado numérico 1–6** lanzan, **0** «Todos», **RePág/AvPág** la página (los números de arriba
  ya son de `CombatAbilityBar` y `GuardBoard`). Sin mando táctil se ve una barra abajo.
- Al entrar en el modo, **Correr se apaga** (B pasa a ser un hechizo y no habría cómo quitarlo).
- Se cierra solo al cambiar de escena. La lista de conocidos se recalcula cada 0,5 s como mucho (regla 10).
- **Diferencias con CodeShip (adaptación al mando de aquí):** allí son 8 huecos (1–8; su anillo de fuera tiene ZL y L a la
  derecha), con el enfriamiento dibujado en cada botón, botón de 48 px y tecla H. Aquí son 6 huecos (L/ZL están a la izquierda),
  44 px (a 750 px CSS no cabe más entre captura e inicio), F8 (H es del upa-yoga) y sin enfriamiento común: cada hechizo lleva el suyo.

## 2. Las marchas y «Acelerar» (`Gears`, `PlayerController`, `JoyConMap`)

- Escalera **x1, x3, x6, x9** (CodeShip: x1 el paso real; x3–x9 ficción). Carrera y nado tienen cada uno la suya
  (`runGear`, `swimGear`). Se cambian **solo corriendo o nadando**, con **L «Marcha −»** y **R «Marcha +»** (teclas `[` `]`):
  el pulgar derecho cambia mientras el izquierdo mueve. La marcha se ve sobre el joystick de andar («x3»).
- **B** se llama «Correr» a pie y **«Acelerar»** nadando o volando. Volando (el avatar volador del microcosmos, `SurfaceWalker`)
  también hay marcha (`flyGear`, L/R) y Acelerar (Mayús): «volando, la marcha × el mismo factor», como en CodeShip.
- Acelerar nadando: **×2,2**, la **razón real** del crol rápido al tranquilo (`Gears.AccelerateX` = 2,0 / 0,9 m/s: un adulto medio
  nada ~0,9 m/s; 100 m libres en récord 1,93–2,16 m/s). Antes era ×1,5 sin fuente. El paso de nado del juego (`swimSpeed`, 3 m/s)
  es licencia de juego (más que el récord, como los 2,2 m/s del s1 de CodeShip): real es la razón, no la velocidad.
- **X** es «Usar» y, nadando o volando, **«Bajar»** mantenido (bucear; antes en L, que pasó a las marchas). **Cambio respecto a
  CodeShip**, donde X es «Trepar» y solo volando pasa a «Bajar»: aquí nadando también, porque L ya no baja; nadando se pierde «Usar».
- El R ya no abre el Grimorio: lo abre el botón del centro.

## 3. El hechizo de talla (`Talla`, `TallaBody`, hechizo `talla`)

**La regla** (`Talla`, pura): talla humana **1,85 m** (ficción); un cuerpo pasa por la puerta si su ancho (por metro de
alto) + 15 cm a cada lado cabe en ella y su alto + 20 cm cabe bajo la puerta (**2,10 m, real**: 2,03 m EE. UU., 2,10 m
UNE 56803) y el techo de la sala (`QueCabe`, `Cabe`); si a la talla humana no cabe, encoge a la que cabe (`ParaEntrar`).
Ej.: el escarabajo enterrador (0,99 m de ancho por metro) por una puerta de 0,9 m → 0,61 m.

**El cuerpo** (`TallaBody`): escala el ser entero (cubos, cápsula/CharacterController y anclajes de la cámara) con los pies
donde estaban, en la animación del hechizo (1,5 s); enfriamiento 8 s; cuesta **un cuarto de la energía** (`CharacterLevel`,
como CodeShip 0,25). La base se toma de la escala de ahora, así que un cambio de etapa (`LifeStage`) o de grosor (`StatPhysique`)
mientras está crecida no se pierde al volver. A diferencia de CodeShip, **cambia también los choques**: por eso antes de crecer
comprueba que la cápsula nueva no toca paredes ni muebles.
- **La jugadora** (`talla()` en el lanzador o el Grimorio; hay que **aprenderlo**, `Grimoire` «talla»): crece **×2,5** (la
  talla de la hormiga y la abeja del s3) si no está en el agua, en el aire ni bajo un techo más bajo que su nueva altura;
  otra vez, vuelve. Crecida, si entra bajo un techo bajo o en el agua, **el hechizo la devuelve sola** («para entrar en el
  área humana»).
- **Con el cuerpo de insecto del microcosmos** (`InsectForm.Shrink`, que ya encoge por componentes y velocidades) no se lanza.
- **Los insectos gigantes** (santuario 3, lote M10): usarán la regla `Talla.ParaEntrar` con **uno** de los dos cuerpos
  (`TallaBody` o `InsectForm`), sin crear un tercero; M10 elige cuál.

## Pendiente (de otros lotes)

- Quién enseña la talla: en CodeShip, la recepción del santuario 3 (M9/M10). Hoy: el lanzador admin o `teach({skill:"talla"})`
  de quien la sepa (la Magnate lo sabe todo).
- Los 17 hechizos de los insectos encargados del s3 y el vuelo de la jugadora con control gravitatorio (y **«pasar de nadar a
  volar»**, de la fila M6): M9/M10. `Gears.Medium.Air` ya está.
- Lo de `hud.md` de CodeShip (marchas en ◀ ▶ del HUD) no aplica: aquí las marchas están en L/R.
- La energía y el enfriamiento comunes a todos los hechizos: aquí los da `MagicReserves` (metabolismo), no la reserva 0–1 de CodeShip.

## Pruebas (`JoyConTest`, en escena)

UI-04 (el botón del Grimorio cabe y no pisa nada), UI-11 (centro = F8; R/L = marchas), UI-16 (marchas), UI-17 (Correr/Acelerar
y ×2,2), UI-18 (talla), UI-19 (páginas del modo hechizos). Falta probar en vivo: crecer y volver con `talla()`, la marcha
nadando, y el modo hechizos en el móvil (probador único).
