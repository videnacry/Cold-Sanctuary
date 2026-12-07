---
resumen: "Los microcosmos griegos portados de CodeShip (lote M5, PB-171): la Academia de Platón, la República (Calípolis) y el Liceo de Aristóteles, con un compañero que responde haciendo, 25 retos y 4 diálogos con fuente, el catálogo griego y la casa de Olinto."
temas: [microcosmos, historia, codeship, retos]
estado: vigente
codigo: [GreekMicrocosmos, CodeChallenges, StorySceneBuilder, CivicBuilder, MicroBiome, MicroStoryMaps, GreciaDatosTest]
retos: [aca-lucha, aca-tragedias, aca-cuadrado, aca-jardin, aca-reloj, aca-comida, aca-caverna, rep-manadas, rep-necesidades, rep-metales, rep-guardianes, rep-musica, rep-gimnasio, rep-crianza, rep-caverna, rep-filosofos, lic-bien, lic-habito, lic-medio, lic-deliberar, lic-justicia, lic-prudencia, lic-akrasia, lic-amistad, lic-contemplar]
---
# Microcosmos griegos: la Academia, la República y el Liceo (2026-12-07)

Lote **M5** de [portar-codeship-2026-12.md](../sistemas/portar-codeship-2026-12.md) (PB-171). Origen: CodeShip `integracion` @ `85f426f`,
`docs/design/microcosmos.md` (§La Academia, §Platón compañero y la República, §El Liceo, §Revisión completa y catálogo griego),
`docs/research/catalogo-griego.md` y `src/modules/microcosmos/data/{academia,republica,liceo,retos-academia,dialogos-academia,catalogo-griego,casa-olinto}.ts`.

Se porta el **diseño, los datos con fuente y la lógica**; el dibujo es el de Cold Sanctuary (cubos, `StorySceneBuilder` + `CivicBuilder`).

## Las tres escenas

| Escena | Pueblo (display) | Piso | Máquina | Año | Historia |
|---|---|---|---|---|---|
| `Microcosmos_Academia` | Academia | Aula (`Classroom_Area`) | Aula | −360 | La vida de Platón: 8 pasos, 7 retos, 4 diálogos |
| `Microcosmos_Republica` | Calípolis | Sala de asambleas (`Assembly_Area`) | Aula y Sala de asambleas | −375 (ficción) | La República: 9 pasos, 9 retos, uno por pasaje |
| `Microcosmos_Liceo` | Liceo | Aula (`Classroom_Area`) | Aula | −330 | La Ética a Nicómaco: 9 pasos, 9 retos, uno por libro |

- **El compañero** (Berón 2026-11-29): en cada paso el jugador pregunta y Platón (o Aristóteles) responde haciéndolo. En Cold Sanctuary cada
  paso es un `Reach` al sitio (Platón dice la escena y la primera pregunta) y tras él `CodeChallenges.Inject` mete el reto: **ordenar las
  respuestas** del compañero. Sobran lo que nunca diría y, en los pasos con número de CodeShip (`{3|2|5}`), el mismo paso con el valor falso.
  Al acertar, se cuenta la conversación entera, pregunta y respuesta.
- **Diálogos** (PB-166): en la Academia, Aristóteles, Espeusipo, Filipo de Opunte y Axiotea tienen su reto de diálogo (ordenar lo que dicen;
  sobra lo que nunca dirían). Los otros ocho de CodeShip (Jenócrates, Lastenia, Ártemis…) están en su escena como gente, sin reto aún.
- **La puerta a la República**: el último paso de la Academia (la caverna) termina con Platón invitando a entrar en su mente; la escena
  de la República se abre desde la máquina de simulación (Aula o Sala de asambleas). **M3 (iniciación por pasos)** puede usar
  `GreekMicrocosmos.Republica` y `GreekMicrocosmos.Liceo` como destinos de sus pasos.

## El catálogo griego y la casa de Olinto

`CivicBuilder.Grecia.cs` amuebla cada sala con lo que debe tener su tipo (las `ESTANCIAS` de CodeShip) y ninguna queda vacía (≥ 3 cosas):
andrón con klinai, trapeza y crátera; cocina con hogar, molino e hidria; biblioteca con estantes de nichos, mesas, klismos y pinax; palestra
con foso, sala del aceite, arca del polvo y pilas (Vitruvio V.11); templo con altar, mesa de ofrendas y tesoro. **`OlintoHouse`** es la casa de
patio del s. IV a. C. (Cahill 2002; Olynthos Project): cisterna, altar de Zeus Herkeios, telar en la pastas, andrón, cocina, baño con bañera,
despensa con pithos y dormitorio. La usan la casa de Platón, las casas de Calípolis y la casa junto al jardín del Liceo.

Estilos: `AtticHouse` (adobe enlucido, zócalo rojo, teja) y `AtticMarble` (mármol del Pentélico). Bioma: `MicroBiome.Atica` (olivo, plátano
de oriente, álamo blanco, tomillo, higuera, vid, habas; cigarras, abejas del Himeto, hormigas segadoras; ovejas y perros como pulgones y
cochinillas). Mapas a mano hechos en `MicroStoryMaps.Grecia.cs`.

## Datos

Los retos y diálogos se generan de los `.ts` de CodeShip, no se copian a mano:

```bash
git clone --filter=blob:none -b integracion https://github.com/Catravcul/CodeShip /tmp/CodeShip
python3 -I tools/codeship/grecia_extract.py /tmp/CodeShip/src/modules/microcosmos/data /tmp/grecia.json
python3 -I tools/codeship/grecia_emit.py /tmp/grecia.json   # sustituye el bloque «DATOS GENERADOS» de CodeChallenges.Grecia.cs
```

Los nombres de los sitios (lo que el reto busca en la escena) están en `grecia_emit.py` (`LABEL`).

## Fuentes

Diógenes Laercio III–V; Pausanias I.29–30; Platón, Menón y República; Aristóteles, Ética a Nicómaco (referencias de Bekker en cada reto);
Estrabón XIII 1.54; Vitruvio V.11; Cahill (2002); Lynch (1972); Lygouri-Tolia (2002); Andrianou (2006, 2009); Richter (1966). Cada reto lleva
su fuente en `CodeExercise.source`.

## Pendiente (para el probador)

- [ ] Generar las tres escenas (`Tools/Cold Sanctuary/Build Microcosmos griegos`), añadirlas a Build Settings y probar en vivo: los
      retos se ofrecen en su sitio, los diálogos al hablar, se sale por el portal. Test de datos: grupo 158 (`GreciaDatosTest`).
- [ ] Animación por paso (CodeShip `PASOS`: el compañero hace, ella pregunta) y el compañero que la sigue a su lado: no portados (falta el
      sistema de compañero de historia en Cold Sanctuary).
- [ ] Los 3 retos de equipo antiguos de la Academia (`RETOS_ACADEMIA`: aca-riego, aca-gnomon, aca-antorcha) no se portan: CodeShip los sustituyó
      por la vida de Platón (`RETOS_PLATON`) y ya no están en su historia.
- [ ] Fases 2 y 3 de CodeShip (gente de la República como célula-humana; su flora y fauna): solo diseño allí.
