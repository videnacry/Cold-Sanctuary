using UnityEngine;

/// <summary>
/// LOS PUEBLOS GRIEGOS: la ACADEMIA (360 a. C.), CALÍPOLIS (la República) y el LICEO (330 a. C.), con el CATÁLOGO GRIEGO de CodeShip
/// (docs/microcosmos/microcosmos-grecia.md §Catálogo; CodeShip research/catalogo-griego.md y src/modules/microcosmos/data/{catalogo-griego,casa-olinto}.ts).
/// Cada sala con lo que debe tener su tipo (ESTANCIAS de CodeShip: andrón = klinai, trapeza y crátera; cocina = hogar, molino e hidria;
/// biblioteca = estantes de nichos, mesa con tablillas, klismos y lampadario…) y ninguna sala vacía (al menos 3 cosas). La CASA DE OLINTO
/// (<see cref="OlintoHouse"/>) es la casa de patio del s. IV a. C. (Cahill 2002; Olynthos Project): patio con cisterna y altar de Zeus
/// Herkeios, pastas con el telar, andrón con klinai, cocina con hogar y molino, baño con bañera, despensa con pithoi y dormitorio.
/// Muebles a la medida de los insectos-humanos (regla de escala: lo usable, a la altura del pecho o por debajo).
/// </summary>
internal static partial class CivicBuilder
{
    // Adobe sobre zócalo de piedra, enlucido pintado (zócalo rojo, campo claro), teja; suelos de mortero (catálogo: MATERIALES).
    static readonly Style AtticHouse = new Style(C(0.9f, 0.85f, 0.74f), C(0.62f, 0.3f, 0.22f), C(0.7f, 0.36f, 0.24f), Roof.Gable, 3.2f);
    // Mármol del Pentélico de los edificios públicos (palestra, templo, stoa, biblioteca).
    static readonly Style AtticMarble = new Style(C(0.93f, 0.91f, 0.86f), C(0.8f, 0.76f, 0.68f), C(0.7f, 0.36f, 0.24f), Roof.Gable, 4.2f);

    /// <summary>La casa de Olinto (casa-olinto.ts), de 16 a 18 m de lado: las salas de la casa de patio con su mobiliario del catálogo.</summary>
    static Lot OlintoHouse(string name, string title, float side = 16f) => new Lot(name, "Casa", title, side, side, AtticHouse,
        S("pozo", -2f, 0f, 1f, 1f, "Cisterna del patio (aulē)"), S("altar", 2f, 0f, 1f, 1f, "Altar de Zeus Herkeios"),
        S("telar", -5f, 3f, 2f, 1f, "Telar de pesas en la pastas"),
        S("cama", 4f, 5f, 0.9f, 2f, "Kline del andrón"), S("cama", 6f, 3f, 0.9f, 2f, "Kline del andrón"), S("mesa", 5f, 1f, 1.2f, 0.7f, "Trapeza y crátera del andrón"),
        S("fogon", -5f, -3f, 1.2f, 1.2f, "Hogar de la cocina (oikos)"), S("granero", -3f, -5f, 1f, 1f, "Molino de mano e hidria"),
        S("lavabo", 0f, -5f, 1.2f, 0.7f, "Bañera de terracota del baño"), S("armario", 3f, -5f, 1.2f, 0.8f, "Despensa: pithos y ánforas"),
        S("cama", 6f, -4f, 1.2f, 2f, "Cama del dormitorio, con arcón (kibotos)"));

    // ══ LA ACADEMIA (Atenas, 360 a. C.) ════════════════════════════════════════════════════════════════════════════════════════
    // El gimnasio al noroeste de Atenas, 1,5 km fuera del Dipilón: el Dromos de 40 m entre las tumbas, el muro de Hiparco, el Cefiso al
    // oeste con la acequia de Cimón, el olivar sagrado y Colono Hipio al norte; la Acrópolis, de fondo y más cerca que en realidad (como en
    // CodeShip). Plano APROXIMADO: se conocen el Dromos y el sitio del gimnasio (Pausanias I.29–30; Marchiandi; Caruso 2013), no su trazado.
    const string PlanAcademia = @"
calle Dromos (camino del Dipilón) | 40 | 0 -180, 900 -900
calle Camino de Colono | 6 | 0 220, 250 650
calle Paso al jardín de Platón | 4 | 200 0, 320 60
muralla Muro de Hiparco | 0 | -200 -180, 200 -180, 200 220, -200 220, -200 -180
rio Cefiso | 30 | -900 900, -700 300, -620 -300, -520 -900
canal Acequia de Cimón | 3 | -620 20, -200 40, 180 60
colina Colono Hipio | 150 30 | 300 700
monte Acrópolis de Atenas (de fondo) | 260 90 | 1400 -1200
campo Olivar sagrado (moriai de Atenea) | 320 200 | -380 -400
campo Huertos del Cefiso | 260 200 | -420 500
hito 0 | -60 20
hito 1 | 60 120
hito 2 | 300 60
hito 3 | 120 160
hito 4 | 60 -150
hito 5 | -120 120
Plaza | 0 -100
Pileta | -40 -60
Parque | -300 -150
Entrenamiento | -120 -40
Museo | 80 80
Estudio | 140 140
Monumento | 120 -260
relleno | 24 | 0 0";

    static int AcademiaTown(Transform t)
    {
        var s = Town(t, "Academia", new[]
        {
            new Lot("Palestra de la Academia", "Centro de entrenamiento", "Palestra de la Academia (peristilo del s. IV a. C.)", 22f, 22f, AtticMarble,
                S("pista", 0f, 0f, 8f, 8f, "Patio de arena con el foso (skamma)"), S("banco", -8f, 8f, 3f, 0.6f, "Exedra con bancos"), S("armario", 8f, 8f, 1.2f, 0.6f, "Apodyterion: perchas para la ropa"),
                S("lavabo", 8f, -8f, 1.2f, 1f, "Pilas de los baños (louterion)"), S("granero", -8f, -8f, 1f, 1f, "Konisterion: el arca del polvo"), S("estante", 0f, 9f, 2f, 0.6f, "Elaiothesion: aceite, aríbalos y estrígilos")),
            new Lot("Museo de las Musas", "Escuela", "Museo de Platón (santuario de las Musas)", 14f, 13f, AtticMarble,
                S("estante", -4f, 4f, 2f, 0.6f, "Estante de nichos con rollos"), S("mesa", 0f, 0f, 1.6f, 1f, "Mesa de lectura con tablillas"), S("estatua", 4f, 4f, 1f, 1f, "Las nueve Musas"),
                S("silla", 0f, -2f, 0.6f, 0.6f, "Silla klismos"), S("consola", -4f, -4f, 1f, 1f, "Reloj de agua (clepsidra) que silba al alba")),
            OlintoHouse("Casa de Platón", "Casa de Platón (casa de patio tipo Olinto, con huerto, higueras y parra)", 18f),
            new Lot("Chozas de los discípulos", "Casa", "Chozas de los discípulos (Diógenes Laercio IV 19)", 12f, 10f, Thatch,
                S("cama", -3f, 2f, 1f, 2f, "Jergón de un discípulo"), S("cama", 0f, 2f, 1f, 2f, "Jergón de un discípulo"), S("cama", 3f, 2f, 1f, 2f, "Jergón de un discípulo"), S("mesa", 0f, -2f, 1.2f, 0.7f, "Mesa con tablillas")),
            new Lot("Altar de Prometeo", "Templo", "Altar de Prometeo (de él sale la carrera de antorchas)", 10f, 8f, AtticMarble,
                S("altar", 0f, 0f, 1.6f, 1f, "Altar de Prometeo, con fuego"), S("estatua", 3f, 2f, 1f, 1f, "Herma de Hermes"), S("altar", -3f, 2f, 1.2f, 0.8f, "Altar de Eros, a la entrada")),
            new Lot("Pista de la Academia", "Centro de entrenamiento", "Pista de un estadio (~185 m) bajo los plátanos", 24f, 10f, AtticMarble,
                S("pista", 0f, 0f, 20f, 4f, "Pista de arena (dromos)"), S("banco", 0f, 4f, 3f, 0.6f, "Banco bajo los plátanos"), S("fuente", 10f, 3f, 1.6f, 1.6f, "Pilón para beber y lavarse")),
        }, new[]
        {
            OlintoHouse("Casa ateniense", "Casa de una familia ateniense del gimnasio"),
            new Lot("Huerto del Cefiso", "Huerto", "Huerto regado por el Cefiso", 12f, 10f, AtticHouse, S("bancal", 0f, 0f, 4f, 6f, "Habas, coles y ajos"), S("pozo", 4f, 3f, 1f, 1f, "Acequia de Cimón"), S("granero", -4f, 3f, 1.2f, 1.2f, "Cesto de higos")),
            new Lot("Alfarería del Cerámico", "Alfarería", "Taller de un alfarero ático", 10f, 8f, AtticHouse, S("torno_alfarero", 0f, 0f, 1f, 1f, "Torno"), S("horno", 3f, 2f, 1.4f, 1.4f, "Horno de cerámica"), S("estante", -3f, 2f, 1.6f, 0.6f, "Ánforas e hidrias")),
        }, C(0.74f, 0.68f, 0.56f));
        int n = 0;
        n += W(t, "Paidotriba de la Academia", s[0], "entrenador", s[2], s[0], s[2]);
        n += W(t, "Copista del Museo", s[1], "sabio", s[2], s[0], s[3]);
        n += W(t, "Sacerdotisa de Prometeo", s[4], "", s[2], s[5], null);
        n += Townsfolk(t, s, 6, "Ateniense del gimnasio", "Ateniense del gimnasio", s[2], s[0]);
        return n;
    }

    // ══ CALÍPOLIS (la República: ficción con arquitectura real del s. IV a. C.) ══════════════════════════════════════════════════════
    // Cuadrícula hipodámica (Aristóteles, Política II 8; el Pireo, Olinto) de 300 × 250 m con muralla y una puerta al sur, a los campos;
    // el campamento de los guardianes y la casa de los gobernantes al norte, como una acrópolis (III 415d–e). INVENTADO (es la ciudad del libro).
    const string PlanCalipolis = @"
muralla Muralla de Calípolis | 0 | -140 -140, 140 -140, 140 110, -140 110, -140 -140
calle Plateia del ágora | 10 | -140 0, 140 0
calle Plateia norte | 8 | -140 70, 140 70
calle Plateia sur | 8 | -140 -70, 140 -70
calle Stenopos 1 | 6 | -70 -140, -70 110
calle Stenopos 2 | 6 | 0 -140, 0 110
calle Stenopos 3 | 6 | 70 -140, 70 110
calle Camino de los campos | 8 | 0 -140, 0 -600
campo Campos de cereal | 500 300 | 0 -450
campo Pastos de las manadas | 300 200 | 400 -350
colina Acrópolis de los guardianes | 160 20 | 0 300
monte Montes del Ática (de fondo) | 600 300 | -900 900
hito 0 | -40 90
hito 1 | 40 90
hito 2 | -100 40
hito 3 | 100 40
hito 4 | -40 30
hito 5 | 40 -30
hito 6 | 110 -100
hito 7 | -100 -30
hito 8 | 0 -100
hito 9 | 100 -40
Plaza | 0 10
Mercado | 20 -20
Pileta | -20 -10
Entrenamiento | 100 40
Guarderia | 110 -100
Milicia | -40 100
Estudio | 40 100
Taller | -100 -100
Carpinteria | -60 -110
relleno | 30 | 0 0";

    static int CalipolisTown(Transform t)
    {
        var s = Town(t, "Calípolis", new[]
        {
            new Lot("Campamento de los guardianes", "Casa", "Campamento de los guardianes: dormitorios comunes (III 415d–417b)", 18f, 14f, AtticHouse,
                S("cama", -6f, 4f, 1f, 2f, "Jergón común"), S("cama", -3f, 4f, 1f, 2f, "Jergón común"), S("cama", 0f, 4f, 1f, 2f, "Jergón común"), S("cama", 3f, 4f, 1f, 2f, "Jergón común"),
                S("armario", 6f, 4f, 1.4f, 0.7f, "Arcón común (sin oro ni plata)"), S("fogon", 0f, -3f, 1f, 1f, "Brasero"), S("armero", -6f, -3f, 1.6f, 0.6f, "Mantos colgados y armas")),
            new Lot("Casa de los gobernantes", "Escuela", "Casa de los gobernantes: consejo, dialéctica y biblioteca (VII 521c–541b)", 18f, 14f, AtticMarble,
                S("mesa", 0f, 2f, 2.4f, 1f, "Mesa del consejo"), S("banco", 0f, 5f, 4f, 0.6f, "Gradas del consejo"), S("estante", -6f, -3f, 2f, 0.6f, "Estante de nichos: aritmética y geometría"),
                S("estante", -3f, -3f, 2f, 0.6f, "Estante de nichos: astronomía y armonía"), S("mesa", 3f, -3f, 1.4f, 0.8f, "Mesa con tablillas"), S("consola", 6f, -4f, 1f, 1f, "Gnomon y arena para la geometría")),
            new Lot("Syssition", "Restaurante", "Syssition: la mesa común de los guardianes", 16f, 12f, AtticHouse,
                S("mesa", -3f, 2f, 4f, 1f, "Mesa larga"), S("mesa", -3f, -2f, 4f, 1f, "Mesa larga"), S("fogon", 5f, 3f, 1.2f, 1.2f, "Cocina común"), S("estante", 5f, -3f, 1.6f, 0.6f, "Vajilla común")),
            new Lot("Gimnasio de Calípolis", "Centro de entrenamiento", "Gimnasio: guardianes y guardianas entrenan juntos (V 452a–457b)", 22f, 18f, AtticMarble,
                S("pista", 0f, 0f, 8f, 7f, "Patio de arena"), S("armario", -8f, 6f, 1.4f, 0.6f, "Perchas, estrígilos y aríbalos"), S("lavabo", 8f, 6f, 1.2f, 1f, "Cuatro pilas del baño"),
                S("muneco", 8f, -6f, 1f, 1f, "Saco de golpear (korykos)"), S("granero", -8f, -6f, 1f, 1f, "Arca del polvo"), S("estatua", 0f, 8f, 1f, 1f, "Herma de Hermes")),
            new Lot("Escuela de música", "Escuela", "Escuela de música: lira y cítara, modos dorio y frigio (II 376e–III 403c)", 14f, 10f, AtticHouse,
                S("silla", 0f, 3f, 0.6f, 0.6f, "Klismos del maestro"), S("banco", 0f, 0f, 3f, 0.6f, "Taburetes de los alumnos (copa de Duris)"), S("estante", -4f, -3f, 1.6f, 0.6f, "Liras, cítaras y tablillas"), S("pizarra", 4f, -3f, 1.6f, 0.4f, "Rollos que se pueden contar")),
            new Lot("Templo de Apolo", "Templo", "Templo de Apolo con su altar (IV 427b–c)", 14f, 12f, AtticMarble,
                S("altar", 0f, -4f, 1.6f, 1f, "Altar de Apolo"), S("mesa", 0f, 0f, 1.4f, 0.8f, "Mesa de ofrendas"), S("armario", 4f, 3f, 1.2f, 0.6f, "Tesoro y exvotos"), S("estatua", 0f, 4f, 1.2f, 1.2f, "Apolo")),
            new Lot("Crianza común", "Casa", "Crianza común: cunas y sala de las nodrizas (V 460c–d)", 16f, 12f, AtticHouse,
                S("cuna", -4f, 3f, 1f, 0.6f, "Cuna"), S("cuna", -2f, 3f, 1f, 0.6f, "Cuna"), S("cuna", 0f, 3f, 1f, 0.6f, "Cuna"), S("silla", 3f, 3f, 0.6f, 0.6f, "Taburete de la nodriza"),
                S("telar", -4f, -3f, 2f, 1f, "Telar"), S("armario", 4f, -3f, 1.2f, 0.6f, "Arcón de mantas")),
            new Lot("Stoa del ágora", "Mercado", "Stoa y mercado: puestos, cambista y la balanza oficial (II 371b–d)", 24f, 10f, AtticMarble,
                S("puesto", -8f, 0f, 2f, 1f, "Puesto de cereal"), S("puesto", -4f, 0f, 2f, 1f, "Puesto de aceite y vino"), S("puesto", 0f, 0f, 2f, 1f, "Puesto de cerámica"),
                S("mesa", 4f, 0f, 1.4f, 0.8f, "Mesa del cambista (trapeza)"), S("consola", 8f, 0f, 1f, 1f, "Balanza oficial de los agoranomoi")),
            new Lot("Calle de los talleres", "Taller", "Calle de los talleres: herrería, zapatería y carpintería (II 370c–d)", 22f, 10f, AtticHouse,
                S("banco_taller", -7f, 2f, 2f, 0.9f, "Herrería de Polemarco: yunque y fragua"), S("banco_taller", 0f, 2f, 2f, 0.9f, "Zapatería: horma y cuero"),
                S("banco_taller", 7f, 2f, 2f, 0.9f, "Carpintería: arados y telares"), S("puesto", 0f, -3f, 2f, 1f, "Mostrador junto a la puerta")),
            OlintoHouse("Casa de labradores", "Casa de labradores y artesanos (los productores sí tienen casa y familia, III 417a)", 18f),
        }, new[]
        {
            OlintoHouse("Casa de artesanos", "Casa de patio de una familia de productores"),
            new Lot("Alfarería de Calípolis", "Alfarería", "Alfarería", 10f, 8f, AtticHouse, S("torno_alfarero", 0f, 0f, 1f, 1f, "Torno"), S("horno", 3f, 2f, 1.4f, 1.4f, "Horno"), S("estante", -3f, 2f, 1.6f, 0.6f, "Ánforas")),
            new Lot("Taller de tejedoras", "Taller", "Taller de las tejedoras", 10f, 8f, AtticHouse, S("telar", -2f, 0f, 2f, 1f, "Telar de pesas"), S("telar", 2f, 0f, 2f, 1f, "Telar de pesas"), S("estante", 0f, 3f, 1.6f, 0.6f, "Lana teñida")),
        }, C(0.76f, 0.7f, 0.58f));
        int n = 0;
        n += W(t, "Guardiana de la puerta", s[0], "", s[2], s[3], s[0]);
        n += W(t, "Gobernante filósofo", s[1], "sabio", s[2], s[3], s[0]);
        n += W(t, "Cocinero del syssition", s[2], "cocinero", s[2], null, s[9]);
        n += W(t, "Maestro de música", s[4], "", s[2], null, s[9]);
        n += W(t, "Nodriza", s[6], "", s[6], null, s[6]);
        n += W(t, "Comerciante del ágora", s[7], "comerciante", s[9], null, s[9]);
        n += Townsfolk(t, s, 10, "Labradora de Calípolis", "Artesano de Calípolis", s[9], s[3]);
        return n;
    }

    // ══ EL LICEO (Atenas, 330 a. C.) ═════════════════════════════════════════════════════════════════════════════════════════════
    // El gimnasio de Apolo Licio al este de Atenas, fuera de la puerta de Diocares: la palestra excavada en la calle Rigillis (1996), el
    // Iliso al sur, el Licabeto al norte. Plano APROXIMADO (Lynch 1972; Lygouri-Tolia 2002); el resto, supuesto.
    const string PlanLiceo = @"
calle Camino de la puerta de Diocares | 10 | -900 -100, -150 0
calle Perípato | 6 | -100 40, 160 40
calle Camino del Iliso | 6 | 0 0, 40 -200
rio Iliso | 20 | -900 -260, -300 -220, 300 -230, 900 -300
colina Licabeto | 260 120 | -200 800
monte Himeto (de fondo) | 700 300 | 1400 -200
monte Acrópolis de Atenas (de fondo) | 220 80 | -1200 -300
campo Arboleda de plátanos | 260 120 | 100 -160
hito 0 | -80 -30
hito 1 | 40 90
hito 2 | 140 90
hito 3 | 220 40
hito 4 | 60 -80
hito 5 | -160 60
Plaza | 0 40
Entrenamiento | -80 -30
Pileta | 20 -40
Parque | 100 -160
Museo | 140 90
Estudio | 40 90
relleno | 24 | 0 0";

    static int LiceoTown(Transform t)
    {
        var s = Town(t, "Liceo", new[]
        {
            new Lot("Palestra del Liceo", "Centro de entrenamiento", "Palestra del Liceo (calle Rigillis, 1996)", 24f, 22f, AtticMarble,
                S("pista", 0f, 0f, 8f, 8f, "Patio de la palestra"), S("lavabo", 9f, 8f, 1.2f, 1f, "Cinco pilas de los baños"), S("piscina", 9f, -8f, 3f, 2f, "Tanque frío"),
                S("estante", -9f, 8f, 2f, 0.6f, "Sala del aceite: aríbalos y estrígilos"), S("granero", -9f, -8f, 1f, 1f, "Arca del polvo"), S("banco", 0f, 9f, 4f, 0.6f, "Exedra con bancos")),
            new Lot("Biblioteca de Aristóteles", "Escuela", "Biblioteca de Aristóteles (Estrabón XIII 1.54)", 18f, 14f, AtticMarble,
                S("estante", -6f, 5f, 2f, 0.6f, "Estante de nichos: física y biología"), S("estante", -2f, 5f, 2f, 0.6f, "Estante de nichos: ética y política"), S("estante", 2f, 5f, 2f, 0.6f, "Estante de nichos: lógica y retórica"),
                S("estante", 6f, 5f, 2f, 0.6f, "Las 158 constituciones"), S("mesa", -3f, -2f, 1.6f, 0.8f, "Mesa de leer"), S("mesa", 3f, -2f, 1.6f, 0.8f, "Mesa de copiar"),
                S("pizarra", 7f, -4f, 1.6f, 0.4f, "Pinax: el mapa de la tierra habitada"), S("silla", 0f, -4f, 0.6f, 0.6f, "Klismos")),
            new Lot("Mouseion del Liceo", "Templo", "Mouseion: las Musas y la mesa de los constructores (testamento de Teofrasto)", 14f, 12f, AtticMarble,
                S("estatua", -3f, 4f, 1f, 1f, "Estatuas de las diosas"), S("mesa", 0f, 0f, 1.6f, 0.8f, "Mesa con la regla de plomo de Lesbos"), S("altar", 3f, -3f, 1.2f, 0.8f, "Altar de las Musas")),
            OlintoHouse("Casa junto al jardín", "Casa junto al jardín de Herpilis, Pitias y Nicómaco (casa de patio, 24 m)", 20f),
            new Lot("Altar de Apolo Licio", "Templo", "Altar de Apolo Licio (Pausanias I 19.3)", 10f, 8f, AtticMarble,
                S("altar", 0f, 0f, 2.4f, 1.4f, "Altar de Apolo Licio, con fuego"), S("estatua", 3f, 2f, 1f, 1f, "Apolo Licio apoyado en una columna")),
            new Lot("Jardín del Liceo", "Huerto", "Jardín de Teofrasto (plantas para estudiar)", 16f, 12f, AtticHouse,
                S("bancal", -4f, 0f, 3f, 6f, "Plantas para la Historia de las plantas"), S("bancal", 2f, 0f, 3f, 6f, "Hierbas y frutales"), S("banco", 6f, 4f, 2f, 0.6f, "Banco del jardín")),
        }, new[]
        {
            OlintoHouse("Casa ateniense", "Casa de una familia ateniense del Liceo"),
            new Lot("Huerto del Iliso", "Huerto", "Huerto junto al Iliso", 12f, 10f, AtticHouse, S("bancal", 0f, 0f, 4f, 6f, "Habas y coles"), S("pozo", 4f, 3f, 1f, 1f, "Pozo"), S("granero", -4f, 3f, 1.2f, 1.2f, "Cesto de higos")),
        }, C(0.74f, 0.68f, 0.56f));
        int n = 0;
        n += W(t, "Paidotriba del Liceo", s[0], "entrenador", s[3], s[0], s[3]);
        n += W(t, "Copista de la biblioteca", s[1], "sabio", s[3], s[0], null);
        n += W(t, "Jardinero de Teofrasto", s[5], "hortelano", s[3], null, null);
        n += Townsfolk(t, s, 6, "Ateniense del Liceo", "Ateniense del Liceo", s[3], s[0]);
        return n;
    }
}

public static partial class MicroBiome
{
    // El Ática en el s. IV a. C.: olivos (las moriai de Atenea), plátanos de oriente, olmos y álamos blancos del gimnasio (Aristófanes, Las nubes
    // 1005–1008), higueras y vid; tomillo y salvia en las colinas (Teofrasto, Historia de las plantas). Cigarras en los plátanos (Platón, Fedro
    // 230c, 258e), abejas del Himeto, hormigas segadoras. Rebaños de ovejas y perros (República II 370d–e; 375a–376c).
    static Biome Atica(string title) => new Biome { title = title, ground = C(0.62f, 0.54f, 0.4f), plants = new[] {
            new Plant(Kind.Shrub, 7, "Olivo (Olea europaea)", 600, C(0.5f, 0.58f, 0.42f), C(0.45f, 0.4f, 0.32f)),
            new Plant(Kind.Shrub, 5, "Plátano de oriente (Platanus orientalis)", 2500, C(0.3f, 0.48f, 0.25f), C(0.62f, 0.58f, 0.48f)),
            new Plant(Kind.Shrub, 3, "Álamo blanco (Populus alba)", 2000, C(0.55f, 0.65f, 0.5f), C(0.85f, 0.85f, 0.8f)),
            new Plant(Kind.Shrub, 6, "Tomillo (Thymus capitatus)", 30, C(0.45f, 0.5f, 0.38f), C(0.75f, 0.55f, 0.75f)),
            new Plant(Kind.Grass, 12, "Hierba seca del verano ático", 40, C(0.75f, 0.68f, 0.45f), C(0.7f, 0.62f, 0.4f)),
            new Plant(Kind.Stone, 8, "Caliza del Ática", 0, C(0.8f, 0.76f, 0.68f), Stone) },
          town = new[] {
            new Plant(Kind.Shrub, 4, "Higuera (Ficus carica)", 450, C(0.3f, 0.5f, 0.28f), C(0.45f, 0.3f, 0.4f)),
            new Plant(Kind.Shrub, 3, "Vid en su parra (Vitis vinifera)", 250, C(0.35f, 0.52f, 0.28f), C(0.4f, 0.2f, 0.35f)),
            new Plant(Kind.Grass, 6, "Habas del huerto (Vicia faba)", 80, C(0.35f, 0.5f, 0.3f), C(0.9f, 0.9f, 0.85f)) },
          bugs = new[] {
            new Bug("Cicada", 4, 25, C(0.35f, 0.32f, 0.25f), "Cigarra del fresno (Cicada orni), en los plátanos"),
            new Bug("SnowBee", 4, 15, C(0.75f, 0.55f, 0.2f), "Abeja de la miel del Himeto (Apis mellifera)"),
            new Bug("Ant", 5, 8, C(0.3f, 0.18f, 0.12f), "Hormiga segadora (Messor), en la hierba seca"),
            new Bug("Grasshopper", 3, 30, C(0.55f, 0.5f, 0.3f), "Saltamontes de alas azules (Oedipoda caerulescens)") },
          townFauna = new[] {
            new Pet("Aphid", 3, 1.6f, C(0.88f, 0.85f, 0.78f), "Oveja del rebaño (en el microcosmos, un pulgón de lana)"),
            new Pet("Woodlouse", 2, 0.7f, C(0.5f, 0.42f, 0.32f), "Perro guardián (en el microcosmos, una cochinilla hormiguera)") } };

    static Biome AcademiaBiome() => Atica("La Academia: el Cefiso, el olivar sagrado y los plátanos (verano de 360 a. C.)");
    static Biome CalipolisBiome() => Atica("Calípolis: los campos y pastos de una ciudad del Ática (la República)");
    static Biome LiceoBiome() => Atica("El Liceo: el Iliso y la arboleda de plátanos (330 a. C.)");
}
