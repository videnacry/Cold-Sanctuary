---
resumen: "Lote M8 (PB-171): los insectos se yerguen como insecto-humanos de dos piernas (el 3.er par) y cuatro brazos con mano (pares 1 y 2), con 16 tareas (upa-yoga, 4 asanas, andar, coger, señalar, comer, descansar, dormir, volar); sustituye al centauro del microcosmos en las especies que lo tienen. Portado de CodeShip 85f426f."
temas: [insecto-humanos, morfologia, yoga, microcosmos, centauro, codeship, mirmidones]
estado: vigente
codigo: [MorphHumanoid, MorphLibrary, MorphKinematics, MorphFigure, MorphGallery, InsectHumanForm, CubeInsect, InsectHumanTest]
retos: "Probar en el Editor: la galería de morfología (botón Insecto-humano) y un microcosmos con mirmidones (la ropa, la cara y el pelo sobre el cuerpo erguido); [TEST] grupo 165."
---
# Insecto-humanos erguidos (lote M8)

Berón, 2026-12-07 (en CodeShip): «los insectos pueden convertirse en insecto-humanos, pero en lugar de usar centauros como en
Cold Sanctuary, usaremos dos piernas grandes, que serán sus patas traseras (el último par mutado, de modo que sigan pareciendo
sus patas), y el resto de patas serán como brazos con manos; tienen que tener animaciones por tarea, especialmente de clases de
yoga». Origen: CodeShip `integracion` @ `85f426f`, `docs/design/morfologia.md` §Insecto-humanos (T10, T11) y
`src/modules/fauna/data/morfologia/insecto-humano*.ts`. Plan: [portar-codeship-2026-12.md](portar-codeship-2026-12.md), fila M8.
Usa la librería de M7: [morfologia-especies.md](morfologia-especies.md).

## El cuerpo

El tórax y el abdomen, verticales; la cabeza arriba mirando al frente, con sus ojos, antenas y piezas bucales; las alas
plegadas a la espalda. **Piernas**: el 3.er par (coxa y trocánter = cadera, fémur = muslo, tibia = pierna, tarso = pie con
sus uñas), ×2,2 de grueso y alargadas hasta que la cadera quede a 0,53 de la estatura (Winter 2009, de Drillis y Contini 1966)
[real]. **Brazos**: los pares 1 y 2, ×1,35 de grueso; la tibia es el antebrazo y el tarso la palma, con tres dedos y un pulgar
de dos falanges y su uña; la mantis conserva las espinas. Solo los pies tocan el suelo y el centro de masa (bloques de igual
densidad) cae a un tercio del pie, por delante del tobillo.

El esqueleto NO se calcula en el juego: CodeShip lo resuelve (`insectoHumano`, con su ajuste iterativo) y
`tools/morfologia/regen.sh` lo exporta ya hecho a `MorphLibrary.Humanoid.Data.cs` (17 especies, `<id>-humano`, fuera de
`MorphLibrary.All`; `MorphLibrary.HumanoidOf(id)`). Las tareas con su fuente y la Vrksasana resuelta por especie van en
`MorphHumanoid.Data.cs`.

## Las tareas (`MorphHumanoid.Pose`)

Funciones puras del tiempo, portadas línea a línea de `poseTarea`, con el mismo ajuste después de componer: la pierna de atrás
se abre hasta que los dos pies pisen (Virabhadrasana), las caderas llevan los pies bajo el centro de masa, los tobillos dejan la
planta horizontal, el abdomen y las alas se apartan del suelo, las manos llegan al suelo (Balasana) y lo más bajo queda a ras.
El yoga va por respiraciones Ujjayi (8 s + 8 s, como `UpaYoga.cs`): la asana se toma en 3 s, se sostiene 16 y se deshace en 3.

| Tarea | Fuente |
| --- | --- |
| Cuello (barbilla, giro, oreja, círculos) y hombros | `UpaYoga.cs` y `yoga-asanas-spec.md` de este juego [supuesto] |
| Tadasana, Vrksasana, Virabhadrasana I | Iyengar 1966, «Light on Yoga» [real] |
| Balasana | Yoga Journal; `YogaNamaskar.cs` [real] |
| Andar erguido, coger, señalar (enseñar) | nuestro [supuesto] |
| Comer sentado, descansar, dormir, volar (jornada de los maestros, T11) | nuestro; dormir sobre Kaiser 1988 [supuesto] |

`MorphHumanoid.WalkSpeed` (lo que avanza el cuerpo para que el pie no resbale), `Seat` (altura del asiento) y `Stature`.
En escena, `CachedPose` (20 fotogramas/s por especie y tarea dentro de su periodo; W5); la galería calcula cada fotograma.

**Comprobado contra CodeShip** (`tools/morfologia/humanoide/check.sh <clon>`): 17 especies × 16 tareas × 4 instantes = 1.088
poses, más la velocidad y el asiento, con una diferencia máxima de 0,00003 rad.

## En el juego

- **Galería de morfología** (`Galeria_Morfologia`): en cada insecto adulto, **Insecto-humano** / **Insecto**; sus 16 tareas
  en una fila (las de yoga en azul) y, en la Ficha, la tarea con su fuente.
- **Microcosmos** (`InsectHumanForm`): sustituye al centauro de `CubeInsect` en las especies con insecto-humano en la librería:
  hormiga (mirmidones), mantis, langosta (`Grasshopper`), mariquita, pelotero y abeja (`SnowBee`). `CubeInsect.Dress` lo
  engancha al adulto y apunta qué es cuerpo; cuando la mente manda (`Lucidity`, o el vecino de era, siempre erguido) se ve la
  figura erguida a la estatura del centauro erguido (la que fija `FitHeight`), andando al moverse y en Tadasana parado (o la
  tarea de `task`); cuando el cuerpo manda, el animal a seis patas. La ropa, la cara humana y el pelo pasan al pecho y a la
  cabeza de la figura (de caja a caja) y vuelven al bajar. `InsectHumanForm.UprightHumanoids = false` devuelve los centauros. Al salir del microcosmos, `InsectForm.Restore` quita la figura y el componente (`InsectHumanForm.Remove`): la figura cuelga del ser, no del «Insecto» (re-test 2026-12-07: se quedaba dentro de Kushal).
  La ropa puesta estando erguido (uniforme de jornada, sombrero, `Humanize`) también: `CubeInsect.Anchors` devuelve antes la
  ropa al centauro (así `Humanize` quita la cara vieja) y la figura la recoge en su Update. Mientras se ve la figura, el cuerpo
  de cubos no se anima (W5). `CubeInsect.Footprint` mide la figura (de pie y barriendo una zancada). Las formas marciales de la
  mantis (`CubeInsect.Martial`: Bruce Lee, `MantisFist`) se hacen con el cuerpo de CubeInsect mientras duran.
  Re-test del 2026-12-07 (Hawthorne): lo que quedaba colgando del centauro sin ser cuerpo (un útil en la mano, los manguitos
  del uniforme, el muñón de una herida) flotaba donde estaba el cuerpo oculto: ahora se esconde mientras se ve la figura, y
  lo que se coge después va a la mano de la figura (`ActivityKit.Hand` → `InsectHumanForm.Hand`). Las alas membranosas, que
  aquí son opacas, se veían como placas sueltas: se esconden las de debajo de los élitros (mariquita, pelotero) y, en el vecino
  vestido de era civilizada, todas (van bajo la ropa). Lo que tiene cogido (`Utensilio_*`) pasa de la mano de un cuerpo a la
  del otro al erguirse o bajar (`ActivityKit.MoveProps`; prueba g165, paso 7). Lo que se cuelgue del centauro oculto (no del
  torso ni del cuello) estando ya erguido no se esconde hasta el siguiente cambio: pendiente si aparece.
- Prueba: `InsectHumanTest` (**grupo 165**), la de CodeShip `insecto-humano.test.ts`: árbol, dos pies y cuatro manos, de pie
  solo los pies y el centro de masa encima, rangos y suelo en cada tarea, equilibrio, las tres asanas, andar y asiento.

## Pendiente

- Probar en el Editor (el probador): galería y un microcosmos con mirmidones y vecinos de era vestidos; FolkScaleTest (g121)
  mide ahora el ancho de la figura erguida (la hormiga de la fauna, a seis patas).
- Siguen de centauro las especies sin insecto-humano en CodeShip: pulgón (Ambrosio), termita, grillo, hormiga león, araña y la
  fauna de las eras; cuando CodeShip las añada, regenerar y añadirlas a `InsectHumanForm.LibraryId`.
- Los muebles del microcosmos (`MicroBody`, plan «Centauro»: se sientan a horcajadas, duermen de vientre) se pensaron para el
  centauro: con dos piernas se sientan como personas (`MorphHumanoid.Seat`) y duermen acurrucados (W9: reajustar muebles).
- Las heridas (`BodyInjuries`: sin antebrazo, cojera), el empujar (`Push`) y las formas marciales solo se ven en el cuerpo de
  CubeInsect; portarlas a tareas de la figura.
- Que las clases de yoga del microcosmos y las jornadas pongan su tarea (`InsectHumanForm.task`).
- La galería antigua de insecto-humanos (`InsectGallerySceneBuilder`) enseña los centauros en el editor.
