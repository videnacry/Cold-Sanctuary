---
resumen: "PB-171 M9 (de CodeShip, 85f426f): el santuario 3 (el Aéreo) como montaña hueca en su propia escena Santuario_3, construida por partes: pirámide de 520 × 335 m con tres compuertas a ras del suelo y túneles hasta los muelles, islas de fuera, nave de 1280 m con paneles de la ISS y murales de 7 culturas, la Vía Láctea continua con un sistema por cara y Sagitario A* en la punta, siete glicinias de bloques girados y los pisos del s1 nacidos de los muros. Inventario de lo que hay y de lo que falta."
temas: [santuario3, montana, piramide, compuertas, murales, via-lactea, glicinia, pisos, codeship]
estado: vigente
codigo: [Sanctuary3Rule, Sanctuary3Site, Sanctuary3Gate, Sanctuary3WallFloor, Sanctuary3SceneBuilder, MontanaHuecaTest]
---
# El santuario 3 como montaña hueca (lote M9)

Portado del diseño de CodeShip (`Catravcul/CodeShip`, rama `integracion`, 85f426f): `docs/design/santuario3-estructura.md`
(canónico, §1–§13), `montana-hueca.md`, `edificios-y-pisos.md`, `research/glicinia.md`, `research/cielo-nave-y-pinturas.md` y
`rendimiento-nave.md`. Plan del lote: [portar-codeship-2026-12.md](../sistemas/portar-codeship-2026-12.md) fila M9. La vida
(insectos gigantes, larvas, maestros, abeja, puestos) es el lote M10.

## Cómo se construye (W5, W13)

Escena propia `Assets/Scenes/Santuario_3.unity` (en Build Settings), **por partes**: un menú por parte en
`Tools/Cold Sanctuary/Santuario 3/`, cada una idempotente (borra su raíz y la rehace), con su línea `[S3] <parte>: N objetos
(presupuesto P), M con malla, V k vértices`. Abre la escena si no lo está, la guarda y la cierra. Todo de cubos con las mallas
**juntadas por color** (`Batch`), materiales opacos y mates (`CheapMaterials`), **sin sombras**; solo el lago es transparente.
El mundo del s3 está lejos de todo lo demás (fuera en (−12000, 0, 0), la nave en (−12000, 0, 6000)): se puede cargar encima
de la SampleScene.

| Menú | Parte (raíz) | Presupuesto | Estimado |
|---|---|---|---|
| 1 Montaña y compuertas (fuera) | `S3_Montana` | 150 | ~20 objetos, ~3 k vértices |
| 2 Islas de fuera | `S3_Islas` | 150 | ~35 objetos |
| 3 Nave: muros, murales, lago, isla, túneles y muelles | `S3_Nave` | 900 | ~600 objetos (48 registros × sus colores, 4 estaciones de alfombras), ~160 k vértices |
| 4 Cielo: Vía Láctea, sistemas y Sagitario A* | `S3_Cielo` | 20 | 7 objetos, 1 malla (11 k vértices), 1 lienzo 2048² |
| 5 Árboles colosales (glicinias) | `S3_Arboles` | 800 | ~550 objetos (casi todo, las alfombras de las raíces), ~160 k vértices |
| 6 Pisos de los muros (copia los de la SampleScene abierta) | `S3_Pisos` | 2600 | ~40 por piso (sus colores + colisión + estación) |
| Todo, por partes (1 a 6) | — | — | libera memoria entre partes |

La parte 6 **no abre la SampleScene** (memoria): si no está abierta, lo dice en el log (`[S3] Pisos: no hay edificios-árbol
cargados…`) y no copia nada. La prueba es el **grupo 167** (`MontanaHuecaTest`): carga la escena encima si no lo está.

## Inventario (lo que hay)

**Fuera (`S3_Montana`, `S3_Islas`)** — §1, §2
- Isla de las alturas de 1600 × 1200 m en el mar; la **pirámide escalonada** (capas de 8 m) de **520 × 335 m**, maciza, nieve desde 200 m.
- **Tres compuertas** en la cara sur (suroeste, sur, sureste; x = −150, 0, 150), **a ras del suelo**: hoja de acero de 40 × 13,8 m
  (E14) en su **portal de hormigón** de 12 m (3 m más ancho y alto que el paso) con tierra amontonada detrás; botón naranja.
  `Sanctuary3Gate` «Entrar» (al acercarse, el diálogo) → al pie de su túnel, mirando a la nave.
- **Helipuerto del campus** en la explanada de la compuerta sur (despejada), `Llegada_helipuerto`.
- **Islas de fuera** (`Sanctuary3Rule.Islands`): entrenamiento (helipuerto y hangares), lanzadera (torre y cohete), parque
  energético (6 turbinas y placas), glaciar (hielo en capas con grietas), muelle aéreo, plataforma de tripulación.

**La nave (`S3_Nave`)** — §2, §3
- 1280 m de lado, excavada 40 m bajo el lago, muros hasta 200 m, techo en punta a 1025 m (caras a ~52°; marca `Vertice`).
- **Paneles de la ISS** de 40 m del lago a la cornisa (bastidor blanco roto, juntas, asidero amarillo, rejilla); **greca** de 12 m a 160–172 m.
- **Murales**: 4 por muro de 160 × 120 m en 3 registros de 40 m (40–160 m), pared desnuda entre ellos. Norte Egipto (12 escenas:
  figuras de perfil, dioses con cabeza de animal, columnas y línea de jeroglíficos); sur Grecia (olímpicos sentados, procesión
  con vacas y jinetes; mármol sobre azul) y China Song (el rollo de Qingming en sus 6 secciones: el río, barcos, el Puente Arco
  Iris, la multitud); este Bonampak (corte con penachos, Serie Inicial) y Teotihuacan (jaguares, coyotes, Tláloc con sus gotas);
  oeste Ajanta (el Buda en padmasana con aureola) y Dunhuang (feitian con cintas, los mil budas). Las **49 escenas** con su fuente
  están en `Sanctuary3Rule.Scenes`; `Sanctuary3Site.registerScenes` dice cuáles lleva cada registro.
- **keepOut**: un registro que toca un piso del muro (de su suelo a 8 m encima) se apaga y sus escenas pasan a otros de su
  cultura (ninguna se pierde); lo hacen la parte 3 y la 6.
- **Lago** claro (transparente) sobre arena a −40 m; **isla central** de hierba de 280 m con su estación de alfombras al sur;
  el **posadero** de la abeja (tarima de 0,18 m) en el centro libre (E16) y la **celda** de cera flotando a media altura (~513 m).
- **Túneles** de 48 m (40 × 13,8 m, marco cada 8 m, tres filas de luces) tras cada compuerta, abiertos en el muro sur, hasta su
  **muelle** con su estación de alfombras; «Salir» junto a la hoja del fondo → delante de su compuerta de fuera.
- Alfombras: red propia de la nave (`S3 · Nave`: muelles, isla, raíces), no la del santuario 1.

**El cielo (`S3_Cielo`)** — §3
- **Una malla** de la greca (172 m) al vértice, sin luz, con un lienzo de 2048² (`Assets/Generated/Santuario3/S3_ViaLactea.asset`),
  proyectado como un planetario (azimutal equidistante desde la isla, `Sanctuary3Rule.DomeUV`): continua, sin costuras.
- La **Vía Láctea de frente**: bulbo, barra, brazos mayores y menores (espirales de 12°), el brazo de Orión con el Sol, polvo,
  nebulosas rosas, estrellas. El Sol cae en el centro de la ventana del sistema solar (cara norte, ~40°); el borde en los muros (~75°).
- **Sagitario A\*** en el vértice como la imagen del EHT (anillo naranja y sombra; marca `Sagitario_A*`).
- Un **sistema por cara**: norte el **solar** (8 planetas en su sitio el 12-11-2026 con los elementos medios de JPL, órbitas
  circulares; Polana y Bennu; cinturón y Kuiper; raíz cuadrada 40·√a m; flechas a los tres vecinos con su longitud galáctica),
  este **Alfa Centauri** (A y B con e = 0,52; A b a trazos; Próxima en recuadro), oeste **Barnard** (4 planetas, 7 km por UA),
  sur **Épsilon Eridani** (Ægir, anillo de ALMA).

**Árboles colosales (`S3_Arboles`)** — §4
- Siete **glicinias** (Servicios, Entrenamiento, Ciencias, Producción, Árbol de los Campos, Entrenamiento de astronautas I y II)
  en el lago, a 440 m del centro: tres tallos enroscados (0,9 vueltas, ×1,8 en el fondo), horquilla al 22 %, seis brazos
  (0,41 del tronco) que suben, se arquean y caen, el primero (hacia el centro) **hasta 8 m del techo** (cada bloque se baja si una
  esquina pasaría), 5 ramas colgantes por brazo, follaje y **racimos rosas** (pálido arriba, púrpura en la punta); raíces en el
  fondo; bloques de tamaños distintos, cada uno girado. Madera sólida (una malla de colisión por árbol).
- Su **estación del pie sobre una raíz** a ras del agua («Raíz de …»): una alfombra de la red de la nave y otra de la de su edificio.

**Pisos de los muros (`S3_Pisos`)** — §4, E1–E5, E10, E13
- Copia cada piso (`TreeLevel.Kind.Floor`) de los edificios-árbol de la SampleScene abierta (menos la lanzadera y el parque, que
  son del Aéreo): sus mallas juntadas por color y sus sólidos en una malla de colisión; el lado del tronco contra el muro (0,5 m).
- Bloques (`Sanctuary3Rule.WallBlocks`): Servicios norte (este), Entrenamiento y Campos este, Ciencias sur (oeste de las
  compuertas), Producción oeste. 4 columnas a 6 m, 2 pisos por nivel en **molinete**, 22 m por nivel desde 12 m.
- Tornapuntas al muro (sin patas), estación de alfombras como apéndice del borde de fuera, en la red de su edificio.
- `Sanctuary3WallFloor` guarda dónde quedó cada piso (la prueba y el keepOut lo leen).

## Valores por defecto elegidos aquí (revisables)

- Los árboles en un anillo de 440 m (no «a sus distancias del santuario 1»: allí están a ~150–230 m del centro, que aquí caería
  dentro de la isla de 280 m).
- Posiciones de las islas de fuera, ancho del portal y del túnel (los de CodeShip: 40 × 13,8 m).
- Los planetas en órbita circular con elementos medios J2000 (CodeShip usa las efemérides de JPL); Polana y Bennu con fase 0.
- Los colores de los pisos copiados se redondean a 1/16 (menos materiales) y todo pasa a opaco; el vidrio casi invisible no se copia.

## Lo que falta (siguiente vuelta o M10)

- **Probar en vivo** (el probador único): construir las 6 partes, la prueba 167 y mirar rendimiento (fps) en la nave.
- Pantalla de carga al pasar una compuerta y cómo se llega al s3 desde el juego (progresión: superar el s1 con el duelo, M4).
- La **cima de Ciencias** (el piso de los castillos, la residencia) en el muro oeste a 30 m, y el **piso especial del entrenamiento**
  (E18) en el muro norte: no se copian aún (no son `Kind.Floor`).
- Los pisos copiados son solo forma: sus áreas, puestos y muebles que funcionan no (M10, jornada y reparto W9).
- Isla de las alturas con su flora y fauna real a tamaño real, cabaña de investigación, senderos; helicóptero S-92 y vuelos entre islas.
- Los rótulos de los sistemas y de las escenas (texto en el cielo y en los murales); el dibujo de cada escena es un motivo por
  cultura, no la escena concreta.
- Control gravitatorio (volar, andar por los muros), alfombras que rodeen los árboles (`carpetRoute`), caídas sin límite.
- La vida: insectos gigantes, larvas del lago, plantas del Carbonífero, maestros, abeja (M10).
