/// <summary>
/// LOS MAPAS A MANO DE LOS MICROCOSMOS GRIEGOS (docs/microcosmos/microcosmos-grecia.md; regla M9). Metros desde la «Historia», x al este y z al norte,
/// el marco de su plano (Assets/Editor/CivicBuilder.Grecia.cs). Las plantas empiezan como en su bioma (MicroBiome.Atica). Calípolis es la ciudad
/// del libro (ficción): su mapa es el de un ámbito ático con su cuadrícula, campos y pastos.
/// </summary>
public static partial class MicroStoryMaps
{
    public static readonly Map[] Grecia = { MapAcademia(), MapCalipolis(), MapLiceo() };

    // ══ LA ACADEMIA, verano de ~360 a. C. (Platón): sobre el Aula ═════════════════════════════════════════════════════════════
    // El Cefiso al oeste con sus huertos, el olivar sagrado (las moriai de Atenea) al suroeste, Colono Hipio al norte y el Dromos hacia la ciudad;
    // plátanos, olmos y álamos blancos del gimnasio (Aristófanes, Las nubes 1005–1008); cigarras en los plátanos y abejas en el tomillo.
    static Map MapAcademia() => new Map
    {
        display = "Academia", place = "La Academia de Atenas: el gimnasio, el Dromos, el Cefiso y Colono Hipio, verano de ~360 a. C.", status = Status.Hecho,
        source = "Pausanias I.29–30 (el Dromos y los altares); Plutarco, Cimón 13.8 (los plátanos y el agua); Aristófanes, Las nubes 1005–1008; Caruso, Akademia (2013); el plano del pueblo",
        floor = Natural(
            new Piece("mesa", Como, "pupitres y mesas: las manzanas de casas atenienses junto al gimnasio", "mesa"),
            new Piece("pared", Como, "las pizarras: el muro de Hiparco y las estelas del Dromos", "pared"),
            new Piece("libro", Como, "los libros: las terrazas de caliza de Colono Hipio", "libro")),
        flora = new[]
        {
            new Plant("Olivo", -380f, -400f, 14, 160f), new Plant("Olivo", 120f, -120f, 4, 40f),
            new Plant("Plátano de oriente", 0f, 120f, 6, 60f), new Plant("Plátano de oriente", -620f, 0f, 6, 120f),
            new Plant("Álamo blanco", -650f, 300f, 6, 120f),
            new Plant("Higuera", 300f, 60f, 3, 20f), new Plant("Vid", 300f, 60f, 2, 15f), new Plant("Habas", -420f, 500f, 6, 100f),
            new Plant("Tomillo", 300f, 700f, 8, 120f), new Plant("Hierba seca", 500f, -500f, 8, 200f), new Plant("Caliza", 300f, 700f, 4, 80f),
        },
        fauna = new[]
        {
            new Animal("Cicada", "Cigarra del fresno, en los plátanos del gimnasio", 0f, 120f, 4, 2.5f, 60f),
            new Animal("Cicada", "Cigarra del fresno, en el olivar sagrado", -380f, -400f, 3, 2.5f, 120f),
            new Animal("SnowBee", "Abeja de la miel, en el tomillo de Colono", 300f, 700f, 3, 1.3f, 80f),
            new Animal("Ant", "Hormiga segadora (Messor), en la hierba seca", 500f, -500f, 3, 0.8f, 100f),
            new Animal("Grasshopper", "Saltamontes de alas azules, en el Dromos", 450f, -450f, 2, 3f, 80f),
        },
        buildings = new[]
        {
            new Building("Palestra de la Academia", -60f, 20f), new Building("Museo de las Musas", 60f, 120f), new Building("Casa de Platón", 300f, 60f),
            new Building("Altar de Prometeo", 60f, -150f), new Building("Pista de la Academia", -120f, 120f),
        },
        todo = new[] { "en vivo: que el Dromos llegue a la puerta del muro y el olivar quede fuera del gimnasio" },
    };

    // ══ CALÍPOLIS, la ciudad de la República (ficción): sobre la Sala de asambleas ══════════════════════════════════════════════════
    static Map MapCalipolis() => new Map
    {
        display = "Calípolis", place = "Calípolis, la ciudad de la República: una cuadrícula ática con su muralla, sus campos y sus pastos (en la mente de Platón)", status = Status.Hecho,
        source = "Platón, República II–VII (la ciudad); Aristóteles, Política II 8 (Hipódamo y la cuadrícula); Cahill, Household and City Organization at Olynthus (2002); el plano del pueblo (inventado: es ficción)",
        floor = Natural(
            new Piece("mesa", Como, "las mesas: las manzanas de la cuadrícula hipodámica", "mesa"),
            new Piece("pared", Como, "las pizarras: la muralla de Calípolis", "pared"),
            new Piece("alfombra", Apilar, "las alfombras, apiladas: la acrópolis de los guardianes al norte")),
        flora = new[]
        {
            new Plant("Olivo", 400f, -350f, 10, 150f), new Plant("Olivo", -300f, -300f, 8, 120f),
            new Plant("Plátano de oriente", 0f, 10f, 4, 30f), new Plant("Habas", 0f, -450f, 10, 200f),
            new Plant("Higuera", -100f, -100f, 4, 40f), new Plant("Vid", -100f, -100f, 3, 30f),
            new Plant("Hierba seca", 400f, -350f, 8, 150f), new Plant("Tomillo", 0f, 300f, 6, 80f),
        },
        fauna = new[]
        {
            new Animal("Cicada", "Cigarra del fresno, en los plátanos del ágora", 0f, 10f, 3, 2.5f, 40f),
            new Animal("SnowBee", "Abeja de la miel, en el tomillo de la acrópolis", 0f, 300f, 3, 1.3f, 60f),
            new Animal("Ant", "Hormiga segadora, en los campos de cereal", 0f, -450f, 3, 0.8f, 150f),
            new Animal("Grasshopper", "Saltamontes, en los pastos de las manadas", 400f, -350f, 2, 3f, 100f),
        },
        buildings = new[]
        {
            new Building("Campamento de los guardianes", -40f, 90f), new Building("Casa de los gobernantes", 40f, 90f), new Building("Stoa del ágora", -40f, -30f),
            new Building("Templo de Apolo", 40f, -30f), new Building("Crianza común", 110f, -100f), new Building("Calle de los talleres", -100f, -30f),
        },
        todo = new[] { "en vivo: que la puerta sur de la muralla dé a los campos y el redil quede fuera" },
    };

    // ══ EL LICEO, ~330 a. C. (Aristóteles): sobre el Aula ══════════════════════════════════════════════════════════════════════
    static Map MapLiceo() => new Map
    {
        display = "Liceo", place = "El Liceo de Atenas: la palestra, el perípato, el jardín y el Iliso, ~330 a. C.", status = Status.Hecho,
        source = "Lynch, Aristotle's School (1972); Lygouri-Tolia (2002, la palestra de la calle Rigillis); Platón, Fedro 229a–230c (el Iliso y sus plátanos); el plano del pueblo",
        floor = Natural(
            new Piece("mesa", Como, "las mesas: las manzanas de casas al este de Atenas", "mesa"),
            new Piece("pared", Como, "las pizarras: las laderas del Licabeto", "pared"),
            new Piece("libro", Como, "los libros: las terrazas de caliza del Himeto", "libro")),
        flora = new[]
        {
            new Plant("Plátano de oriente", 100f, -160f, 10, 120f), new Plant("Álamo blanco", -300f, -230f, 6, 120f),
            new Plant("Olivo", -200f, 300f, 8, 150f), new Plant("Olivo", 300f, 200f, 6, 120f),
            new Plant("Higuera", 220f, 40f, 3, 20f), new Plant("Habas", 60f, -80f, 6, 60f),
            new Plant("Tomillo", -200f, 800f, 8, 150f), new Plant("Caliza", -200f, 800f, 4, 100f), new Plant("Hierba seca", 500f, 300f, 6, 150f),
        },
        fauna = new[]
        {
            new Animal("Cicada", "Cigarra del fresno, en los plátanos del Iliso (Fedro 230c)", 100f, -160f, 4, 2.5f, 100f),
            new Animal("SnowBee", "Abeja de la miel del Himeto", 600f, -100f, 3, 1.3f, 120f),
            new Animal("Ant", "Hormiga segadora, en la hierba seca", 500f, 300f, 2, 0.8f, 100f),
            new Animal("Grasshopper", "Saltamontes de alas azules, en el Licabeto", -200f, 800f, 2, 3f, 120f),
        },
        buildings = new[]
        {
            new Building("Palestra del Liceo", -80f, -30f), new Building("Biblioteca de Aristóteles", 40f, 90f), new Building("Mouseion del Liceo", 140f, 90f),
            new Building("Casa junto al jardín", 220f, 40f), new Building("Jardín del Liceo", -160f, 60f),
        },
        todo = new[] { "en vivo: que la arboleda quede entre la palestra y el Iliso, con su pasarela" },
    };
}
