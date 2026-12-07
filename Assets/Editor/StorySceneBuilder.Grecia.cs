using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// LOS MICROCOSMOS GRIEGOS: LA ACADEMIA, LA REPÚBLICA Y EL LICEO (docs/microcosmos/microcosmos-grecia.md; lote M5 de
/// docs/sistemas/portar-codeship-2026-12.md, portado de CodeShip integracion @ 85f426f, docs/design/microcosmos.md).
/// Tres escenas seguidas con un COMPAÑERO que responde haciendo: en cada paso el jugador pregunta y Platón (o Aristóteles) responde con
/// sus actos; los retos (GreekMicrocosmos, en CodeChallenges.Grecia.cs) se meten tras cada «llegar» al arrancar la escena.
///  · Academia (verano de 360 a. C.): la vida de Platón, de la lucha de su juventud a la caverna, que abre la República.
///  · Calípolis (la República, «dentro de la mente de Platón»): ficción, el diseño del libro, con arquitectura real del s. IV a. C.
///  · Liceo (330 a. C.): Aristóteles enseña la Ética a Nicómaco paseando, un libro en cada sitio.
/// Aquí, los sitios de la historia (claro de ~26 m) y su gente; el pueblo de alrededor, con el catálogo griego, va en CivicBuilder.Grecia.cs.
/// </summary>
public static partial class StorySceneBuilder
{
    /// <summary>Genera los tres, uno tras otro (con poca memoria, mejor uno a uno con su menú).</summary>
    [MenuItem("Tools/Cold Sanctuary/Build Microcosmos griegos (los tres, uno tras otro)")]
    public static void BuildGrecia() { foreach (string sc in GreekMicrocosmos.Scenes) { try { BuildOne(sc); } catch (System.Exception e) { Debug.LogWarning($"[Grecia] {sc}: {e.Message}"); } } }
    [MenuItem("Tools/Cold Sanctuary/Build Microcosmos griegos/La Academia de Platón (360 a. C.)")] public static void BuildAcademia() => BuildOne(GreekMicrocosmos.Academia);
    [MenuItem("Tools/Cold Sanctuary/Build Microcosmos griegos/La República: Calípolis")] public static void BuildRepublica() => BuildOne(GreekMicrocosmos.Republica);
    [MenuItem("Tools/Cold Sanctuary/Build Microcosmos griegos/El Liceo de Aristóteles (330 a. C.)")] public static void BuildLiceo() => BuildOne(GreekMicrocosmos.Liceo);

    // Materiales griegos (catálogo griego de CodeShip, research/catalogo-griego.md: estuco pintado, mármol, terracota, madera, bronce).
    static Material GrMarble => M("Marmol_pentelico", 0.93f, 0.91f, 0.86f);
    static Material GrStucco => M("Estuco_rojo_pompeyano", 0.66f, 0.24f, 0.18f);
    static Material GrWood => M("Madera_de_olivo", 0.5f, 0.38f, 0.26f);
    static Material GrClay => M("Terracota_atica", 0.72f, 0.4f, 0.24f);
    static Material GrSand => M("Arena_del_foso", 0.86f, 0.78f, 0.58f);
    static Material GrBronze => M("Bronce", 0.6f, 0.45f, 0.25f);
    static Material GrLeaf => M("Hoja_de_platano", 0.3f, 0.48f, 0.25f);
    static Material GrBark => M("Corteza_de_platano", 0.62f, 0.58f, 0.48f);
    static Material GrWater => M("Agua_del_Cefiso", 0.3f, 0.5f, 0.62f);
    static Material GrFire => M("Fuego_del_hogar", 1f, 0.55f, 0.15f);
    static Material GrScroll => M("Papiro", 0.9f, 0.85f, 0.68f);

    /// <summary>El sitio de un paso de la historia: se llama como <see cref="GreekMicrocosmos.Paso.place"/> (así lo encuentra el reto).</summary>
    static Transform GrSpot(Transform t, string scene, string id, Vector3 at, float h = 3f)
    {
        foreach (GreekMicrocosmos.Paso p in GreekMicrocosmos.Historia(scene)) if (p.id == id) return Spot(t, p.place, at, p.place, h);
        Debug.LogWarning($"[Grecia] {scene}: no hay paso «{id}»");
        return Spot(t, id, at, id, h);
    }

    /// <summary>Un paso de llegar por cada paso de la historia (tras él, CodeChallenges mete su reto).</summary>
    static List<StoryMission.StoryStep> GrSteps(string scene, Dictionary<string, Transform> spots)
    {
        var steps = new List<StoryMission.StoryStep>();
        foreach (GreekMicrocosmos.Paso p in GreekMicrocosmos.Historia(scene))
        {
            GreekMicrocosmos.Reto r = string.IsNullOrEmpty(p.reto) ? null : GreekMicrocosmos.FindReto(p.reto);
            if (!spots.TryGetValue(p.id, out Transform where)) { Debug.LogWarning($"[Grecia] {scene}: sin sitio para «{p.id}»"); continue; }
            steps.Add(Reach(GreekMicrocosmos.ReachGoal(p), where, p.partner, r != null ? $"{r.intro}. {(r.asks.Length > 0 ? $"Pregúntame: «{r.asks[0]}»" : "")}" : p.text));
        }
        return steps;
    }

    static void Columns(Transform p, Vector3 from, Vector3 to, int n, float h, Material m)
    {
        for (int k = 0; k < n; k++) Prop(p, "Columna dórica", Vector3.Lerp(from, to, n == 1 ? 0f : k / (float)(n - 1)) + new Vector3(0f, h / 2f, 0f), new Vector3(0.5f, h, 0.5f), m);
    }

    // ══ LA ACADEMIA DE PLATÓN · Atenas, verano de 360 a. C. ══════════════════════════════════════════════════════════════════════════
    static int GrAcademia(Transform t)
    {
        const string sc = GreekMicrocosmos.Academia;
        var spots = new Dictionary<string, Transform>();
        // 0 · LA PUERTA, al final del Dromos (el camino de 40 m entre las tumbas; Pausanias I.29), con el muro de Hiparco y una herma.
        Transform gate = spots["llegar"] = GrSpot(t, sc, "llegar", new Vector3(0f, 0f, -8f), 3.4f);
        Prop(gate, "Pilar de la puerta", new Vector3(-2f, 1.4f, 0f), new Vector3(0.7f, 2.8f, 0.7f), GrMarble);
        Prop(gate, "Pilar de la puerta", new Vector3(2f, 1.4f, 0f), new Vector3(0.7f, 2.8f, 0.7f), GrMarble);
        Prop(gate, "Herma de Hermes", new Vector3(3.4f, 0.8f, 0.6f), new Vector3(0.4f, 1.6f, 0.4f), GrMarble);
        Prop(gate, "Altar de Eros (a la entrada)", new Vector3(-3.6f, 0.5f, 0.8f), new Vector3(1f, 1f, 0.8f), GrMarble);
        // 1 · LA PALESTRA: patio de arena con el foso, la sala del aceite, el arca del polvo y las pilas (Vitruvio V.11).
        Transform pal = spots["lucha"] = GrSpot(t, sc, "lucha", new Vector3(-15f, 0f, -1f));
        Prop(pal, "Foso de arena (skamma)", new Vector3(0f, 0.04f, 0f), new Vector3(5f, 0.08f, 5f), GrSand, false);
        Prop(pal, "Banco de la sala del aceite (eleoteso)", new Vector3(-3.8f, 0.25f, 2.5f), new Vector3(2f, 0.5f, 0.6f), GrWood);
        Prop(pal, "Arca del polvo (konisterion)", new Vector3(-3.8f, 0.35f, -2.5f), new Vector3(1f, 0.7f, 0.8f), GrWood);
        Prop(pal, "Pila de los baños (louterion)", new Vector3(3.8f, 0.5f, 2.5f), new Vector3(0.9f, 1f, 0.9f), GrMarble);
        Prop(pal, "Percha con estrígilos y aríbalos", new Vector3(3.8f, 0.9f, -2.5f), new Vector3(1.4f, 1.8f, 0.2f), GrBronze);
        Columns(pal, new Vector3(-4.5f, 0f, 4.2f), new Vector3(4.5f, 0f, 4.2f), 5, 3.2f, GrMarble);
        // 2 · LA CASA DE PLATÓN, tipo Olinto: el patio con la cisterna y el altar de Zeus Herkeios; la cocina con el hogar y el molino.
        Transform yard = spots["caverna"] = GrSpot(t, sc, "caverna", new Vector3(-14f, 0f, 14f));
        Prop(yard, "Brocal de la cisterna", new Vector3(-1.6f, 0.4f, 0f), new Vector3(1f, 0.8f, 1f), GrMarble);
        Prop(yard, "Altar de Zeus Herkeios", new Vector3(1.6f, 0.5f, 1.2f), new Vector3(0.9f, 1f, 0.9f), GrMarble);
        Prop(yard, "Mesa de tres patas con rollos y tablillas", new Vector3(0.8f, 0.4f, -1.6f), new Vector3(1.2f, 0.8f, 0.7f), GrWood);
        Prop(yard, "Rollo de la República", new Vector3(0.8f, 0.85f, -1.6f), new Vector3(0.5f, 0.1f, 0.1f), GrScroll, false);
        Transform kitchen = GrSpot(t, sc, "tragedias", new Vector3(-21f, 0f, 7f));
        spots["tragedias"] = kitchen; spots["comida"] = kitchen;
        Prop(kitchen, "Hogar (eschara)", new Vector3(0f, 0.2f, 0f), new Vector3(1.2f, 0.4f, 1.2f), GrClay);
        Prop(kitchen, "Fuego del hogar", new Vector3(0f, 0.5f, 0f), new Vector3(0.5f, 0.3f, 0.5f), GrFire, false);
        Prop(kitchen, "Molino de mano (cebada)", new Vector3(1.8f, 0.4f, 0.6f), new Vector3(0.8f, 0.8f, 0.6f), M("Basalto", 0.3f, 0.3f, 0.3f));
        Prop(kitchen, "Hidria", new Vector3(-1.6f, 0.4f, 0.8f), new Vector3(0.5f, 0.8f, 0.5f), GrClay);
        Prop(kitchen, "Crátera (vino con agua)", new Vector3(-1.6f, 0.4f, -0.8f), new Vector3(0.6f, 0.8f, 0.6f), GrClay);
        // 3 · LA EXEDRA bajo los plátanos (Diógenes Laercio IV 19): banco semicircular y la arena para dibujar (Menón 82b).
        Transform ex = spots["cuadrado"] = GrSpot(t, sc, "cuadrado", new Vector3(-3f, 0f, 11f));
        for (int k = 0; k < 7; k++) { float a = Mathf.PI * k / 6f; Prop(ex, "Banco de la exedra", new Vector3(Mathf.Cos(a) * 3.6f, 0.25f, Mathf.Sin(a) * 3.6f), new Vector3(1.5f, 0.5f, 0.6f), GrMarble); }
        Prop(ex, "Arena para dibujar (el cuadrado y su diagonal)", new Vector3(0f, 0.03f, 0.6f), new Vector3(2.4f, 0.06f, 2.4f), GrSand, false);
        Tree(t, "Plátano de oriente", new Vector3(-7f, 0f, 16f), GrBark, GrLeaf, 9f);
        Tree(t, "Plátano de oriente", new Vector3(2f, 0f, 17f), GrBark, GrLeaf, 9f);
        // 4 · EL HUERTO DE PLATÓN junto al gimnasio (Diógenes Laercio III 20), con el olivo de Atenea y la acequia de Cimón.
        Transform garden = spots["jardin"] = GrSpot(t, sc, "jardin", new Vector3(16f, 0f, -2f));
        for (int k = 0; k < 3; k++) Prop(garden, "Bancal (habas, coles y ajos)", new Vector3(-1.5f + k * 1.5f, 0.12f, 0f), new Vector3(1f, 0.24f, 3.4f), M("Tierra_del_Cefiso", 0.36f, 0.26f, 0.18f), false);
        Prop(garden, "Acequia de Cimón", new Vector3(3f, 0.02f, 0f), new Vector3(0.6f, 0.04f, 8f), GrWater, false);
        Tree(t, "Olivo sagrado (moria)", new Vector3(20f, 0f, 3f), M("Corteza_de_olivo", 0.45f, 0.4f, 0.32f), M("Hoja_de_olivo", 0.5f, 0.58f, 0.42f), 5f);
        // 5 · EL MUSEO, el santuario de las Musas (Diógenes Laercio IV 1): crepidoma con gradas, estantes de rollos y el reloj de agua.
        Transform mus = spots["reloj"] = GrSpot(t, sc, "reloj", new Vector3(12f, 0f, 13f), 3.6f);
        Prop(mus, "Grada del crepidoma", new Vector3(0f, 0.15f, -3.2f), new Vector3(6f, 0.3f, 0.8f), GrMarble);
        Prop(mus, "Suelo del Museo", new Vector3(0f, 0.3f, 0.4f), new Vector3(6f, 0.6f, 6.4f), GrMarble);
        Columns(mus, new Vector3(-1.6f, 0.6f, -2.6f), new Vector3(1.6f, 0.6f, -2.6f), 2, 3.4f, GrMarble);
        Prop(mus, "Estante de nichos con rollos", new Vector3(0f, 1.5f, 3.2f), new Vector3(3.6f, 1.8f, 0.5f), GrWood);
        Prop(mus, "Clepsidra: vasija de arriba", new Vector3(-2f, 1.6f, 1f), new Vector3(0.6f, 0.6f, 0.6f), GrClay);
        Prop(mus, "Clepsidra: vasija de abajo", new Vector3(-2f, 0.95f, 1f), new Vector3(0.7f, 0.7f, 0.7f), GrClay);
        Prop(mus, "Tubo que silba al alba", new Vector3(-1.5f, 1.6f, 1f), new Vector3(0.1f, 0.8f, 0.1f), GrBronze, false);
        for (int k = 0; k < 3; k++) Prop(mus, "Musa de mármol", new Vector3(1.4f + k * 0.8f, 1.4f, 2.4f), new Vector3(0.45f, 1.6f, 0.45f), GrMarble);

        // La gente (Diógenes Laercio III–IV): insectos-humanos con quitón y manto; el maestro y sus discípulos, Axiotea y Lastenia (III 46).
        Color robe = new Color(0.92f, 0.89f, 0.8f), red = new Color(0.55f, 0.24f, 0.2f), blue = new Color(0.3f, 0.4f, 0.6f), ochre = new Color(0.75f, 0.6f, 0.35f);
        GameObject platon = Ancient(t, "Platón", new Vector3(1.2f, 0f, -6f), false, robe, true, 1.8f, "Mantis");
        GameObject aristoteles = Ancient(t, "Aristóteles", new Vector3(-1f, 0f, 9f), false, blue, true, 1.72f, "Grasshopper"); Routine(aristoteles, ex, mus);
        GameObject espeusipo = Ancient(t, "Espeusipo", new Vector3(10f, 0f, 9f), false, ochre, true, 1.7f, "Cicada"); Routine(espeusipo, mus, garden);
        GameObject filipo = Ancient(t, "Filipo de Opunte", new Vector3(14f, 0f, 9f), false, robe, true, 1.68f, "Firefly"); Routine(filipo, mus, ex);
        GameObject axiotea = Ancient(t, "Axiotea de Fliunte", new Vector3(-6f, 0f, 9f), true, red, false, 1.62f, "Ladybug"); Routine(axiotea, ex, mus);
        GameObject lastenia = Ancient(t, "Lastenia de Mantinea", new Vector3(-5f, 0f, 13f), true, blue, false, 1.6f, "Firefly"); Routine(lastenia, ex, yard);
        GameObject jenocrates = Ancient(t, "Jenócrates", new Vector3(6f, 0f, 14f), false, ochre, true, 1.74f, "DungBeetle"); Routine(jenocrates, mus, ex);
        GameObject artemis = Ancient(t, "Ártemis (de la casa)", new Vector3(-19f, 0f, 9f), true, ochre, false, 1.58f, "Ant"); Routine(artemis, kitchen, yard);
        GameObject paido = Ancient(t, "Paidotriba de la palestra", new Vector3(-12f, 0f, -3f), false, red, true, 1.78f, "Cricket"); Routine(paido, pal);
        GameObject gardener = Ancient(t, "Jardinero de la Academia", new Vector3(18f, 0f, -5f), false, ochre, true, 1.65f, "Termite"); Routine(gardener, garden);
        Label(platon.transform, "Platón (67 años)", 2.3f);
        int n = 10;

        List<StoryMission.StoryStep> steps = GrSteps(sc, spots);
        steps.Insert(0, Talk("Platón te recibe al final del Dromos: habla con él", platon.transform, "Platón", "Bienvenida a la Academia. Ven a mi lado: te enseño mi vida, y tú pregúntame. Yo responderé haciéndolo."));
        var people = new Dictionary<string, GameObject> { ["Aristóteles"] = aristoteles, ["Espeusipo"] = espeusipo, ["Filipo de Opunte"] = filipo, ["Axiotea de Fliunte"] = axiotea };
        int at = steps.Count - 1;   // los diálogos, antes de la caverna (el último paso abre la República)
        foreach (GreekMicrocosmos.Dialogo d in GreekMicrocosmos.DialogosAcademia)
            steps.Insert(at++, Talk(GreekMicrocosmos.TalkGoal(d), people[d.person].transform, d.person, d.intro));

        Mission(t, "La Academia de Platón (Atenas, 360 a. C.)", StoryMission.Marga.Bonds, 70f, steps.ToArray(),
            "La Academia de Atenas, un verano de hacia 360 a. C., sobre el Aula del santuario a escala de hormiga. Platón, con 67 años, te recibe al final del Dromos y va a tu lado: en cada sitio tú preguntas y él responde haciéndolo (ordena sus respuestas). Habla también con sus discípulos. Al acabar, la caverna abre la puerta de su mente: la República (en la máquina de simulación).",
            new[]
            {
                "La Academia era un gimnasio público al noroeste de Atenas, junto al río Cefiso, con un bosque sagrado de olivos de Atenea y un muro que levantó Hiparco. Se llegaba por el Dromos, un camino de unos 40 m de ancho bordeado por las tumbas de los caídos (Pausanias I.29–30).",
                "Platón (428/427–348/347 a. C.) compró un jardín junto al gimnasio con el dinero de Aníceris de Cirene, quien lo había rescatado cuando lo vendieron como esclavo en Egina, y allí abrió su escuela hacia 387 a. C. (Diógenes Laercio III 18–20).",
                "Fundó un santuario de las Musas (el Museo), enseñaba en una exedra bajo los plátanos y comía con sencillez. Entre sus discípulos hubo dos mujeres, Axiotea de Fliunte y Lastenia de Mantinea (Diógenes Laercio III 46; IV 1–2, 19).",
                "La alegoría de la caverna (República VII 514a–517a) cuenta cómo se pasa de las sombras a la verdad. En 360 a. C. Aristóteles, con 24 años, llevaba ya 7 años en la Academia; se quedó 20, hasta la muerte de Platón.",
            },
            new[]
            {
                "Diógenes Laercio, Vidas de los filósofos ilustres, libros III (Platón) y IV (Espeusipo, Jenócrates).",
                "Pausanias, Descripción de Grecia I.29–30 (el Dromos, el muro de Hiparco y los altares de la Academia).",
                "Platón, Menón 82b–85b y República VII 514a–517a.",
                "Vitruvio, De architectura V.11 (la palestra); Caruso, A., Akademia (2013).",
                "Cahill, N., Household and City Organization at Olynthus (2002) (la casa de patio).",
                "CodeShip, docs/design/microcosmos.md y src/modules/microcosmos/data/{academia,retos-academia,dialogos-academia}.ts (integracion @ 85f426f).",
            },
            "Platón", "Ahora ven: entra en mi mente. Te enseño la ciudad que estoy escribiendo, la República.");
        return n;
    }

    // ══ LA REPÚBLICA: CALÍPOLIS, dentro de la mente de Platón (ficción con arquitectura real del s. IV a. C.) ══════════════════════════════
    static int GrRepublica(Transform t)
    {
        const string sc = GreekMicrocosmos.Republica;
        var spots = new Dictionary<string, Transform>();
        // El redil (II 370d–e): cercado, rebaño y perro guardián.
        Transform fold = spots["manadas"] = GrSpot(t, sc, "manadas", new Vector3(18f, 0f, -6f));
        for (int k = 0; k < 4; k++) Prop(fold, "Cerca del redil", new Vector3(-2.4f + k * 1.6f, 0.5f, 2.6f), new Vector3(1.5f, 1f, 0.15f), GrWood);
        Prop(fold, "Pesebre", new Vector3(0f, 0.35f, -2f), new Vector3(2f, 0.7f, 0.6f), GrWood);
        // El mercado del ágora (II 371b–d): puestos, la balanza y el cambista.
        Transform market = spots["necesidades"] = GrSpot(t, sc, "necesidades", new Vector3(4f, 0f, -5f));
        for (int k = 0; k < 3; k++) Prop(market, "Puesto del mercado", new Vector3(-3f + k * 3f, 0.45f, 0f), new Vector3(2f, 0.9f, 1f), GrWood);
        Prop(market, "Balanza oficial (agoranomoi)", new Vector3(0f, 1.1f, 1.4f), new Vector3(0.8f, 0.6f, 0.2f), GrBronze);
        Prop(market, "Mesa del cambista (trapeza)", new Vector3(3.6f, 0.4f, 1.8f), new Vector3(1.2f, 0.8f, 0.7f), GrWood);
        // El templo de Apolo con su altar (IV 427b–c).
        Transform temple = spots["metales"] = GrSpot(t, sc, "metales", new Vector3(-15f, 0f, -5f), 3.6f);
        Prop(temple, "Crepidoma del templo", new Vector3(0f, 0.3f, 2f), new Vector3(6f, 0.6f, 5f), GrMarble);
        Columns(temple, new Vector3(-2.4f, 0.6f, -0.3f), new Vector3(2.4f, 0.6f, -0.3f), 4, 3.6f, GrMarble);
        Prop(temple, "Altar de Apolo", new Vector3(0f, 0.5f, -2.2f), new Vector3(1.6f, 1f, 1f), GrMarble);
        Prop(temple, "Exvotos: oro, plata, bronce y hierro", new Vector3(1.6f, 0.4f, -2.2f), new Vector3(0.8f, 0.4f, 0.4f), GrBronze, false);
        // El campamento de los guardianes: la mesa común (III 416e).
        Transform mess = spots["guardianes"] = GrSpot(t, sc, "guardianes", new Vector3(-17f, 0f, 8f));
        for (int k = 0; k < 2; k++) { Prop(mess, "Mesa larga del syssition", new Vector3(0f, 0.4f, -1.2f + k * 2.4f), new Vector3(5f, 0.8f, 0.8f), GrWood); Prop(mess, "Banco corrido", new Vector3(0f, 0.22f, -0.5f + k * 2.4f), new Vector3(5f, 0.44f, 0.4f), GrWood); }
        Prop(mess, "Arcón común (sin oro ni plata)", new Vector3(3.4f, 0.35f, 2.4f), new Vector3(1f, 0.7f, 0.6f), GrWood);
        // La escuela de música (II 376e–III 403c): taburetes y klismos como en la copa de Duris, las liras.
        Transform music = spots["musica"] = GrSpot(t, sc, "musica", new Vector3(-5f, 0f, 9f));
        for (int k = 0; k < 4; k++) Prop(music, "Taburete (diphros)", new Vector3(-2.4f + k * 1.6f, 0.22f, 0f), new Vector3(0.5f, 0.44f, 0.5f), GrWood);
        Prop(music, "Silla klismos del maestro", new Vector3(0f, 0.45f, 2f), new Vector3(0.6f, 0.9f, 0.6f), GrWood);
        Prop(music, "Lira de caparazón", new Vector3(0.9f, 0.6f, 2f), new Vector3(0.4f, 0.6f, 0.1f), GrBronze, false);
        // El gimnasio (V 452a–457b): hombres y mujeres entrenan juntos.
        Transform gym = spots["gimnasio"] = GrSpot(t, sc, "gimnasio", new Vector3(8f, 0f, 9f));
        Prop(gym, "Patio de arena del gimnasio", new Vector3(0f, 0.04f, 0f), new Vector3(6f, 0.08f, 5f), GrSand, false);
        Prop(gym, "Saco de golpear (korykos)", new Vector3(3.6f, 1.4f, 0f), new Vector3(0.5f, 0.9f, 0.5f), M("Cuero", 0.5f, 0.35f, 0.2f));
        // La crianza común (V 460c–d): cunas y la sala de las nodrizas.
        Transform nursery = spots["crianza"] = GrSpot(t, sc, "crianza", new Vector3(20f, 0f, 9f));
        for (int k = 0; k < 4; k++) Prop(nursery, "Cuna de mimbre", new Vector3(-2.4f + k * 1.6f, 0.3f, 1.4f), new Vector3(0.9f, 0.6f, 0.6f), GrWood);
        Prop(nursery, "Taburete de la nodriza", new Vector3(0f, 0.22f, -1f), new Vector3(0.5f, 0.44f, 0.5f), GrWood);
        // La caverna (VII 514a–517a): el fondo, los presos, el muro bajo y el fuego; la subida a la luz.
        Transform cave = spots["caverna"] = GrSpot(t, sc, "caverna", new Vector3(-9f, 0f, 21f), 3.4f);
        Material rock = M("Roca_de_la_cueva", 0.32f, 0.3f, 0.28f);
        Prop(cave, "Pared del fondo (las sombras)", new Vector3(0f, 1.6f, 3f), new Vector3(7f, 3.2f, 0.4f), rock);
        Prop(cave, "Banco de los presos", new Vector3(0f, 0.25f, 1.6f), new Vector3(5f, 0.5f, 0.5f), rock);
        Prop(cave, "Muro bajo (por donde pasan los objetos)", new Vector3(0f, 0.6f, -1f), new Vector3(6f, 1.2f, 0.3f), rock);
        Prop(cave, "Fuego de la caverna", new Vector3(0f, 0.4f, -2.6f), new Vector3(0.8f, 0.8f, 0.8f), GrFire, false);
        Prop(cave, "Subida a la luz", new Vector3(4.2f, 0.3f, -2f), new Vector3(1.6f, 0.6f, 3f), rock);
        // La casa de los gobernantes (V 473c–d; VII 521c–541b): sala del consejo, biblioteca y gnomon.
        Transform council = spots["filosofos"] = GrSpot(t, sc, "filosofos", new Vector3(9f, 0f, 21f), 3.4f);
        Prop(council, "Gradas del consejo", new Vector3(0f, 0.2f, 1.6f), new Vector3(6f, 0.4f, 1.2f), GrMarble);
        Prop(council, "Mesa del consejo", new Vector3(0f, 0.4f, -0.6f), new Vector3(2.4f, 0.8f, 1f), GrWood);
        Prop(council, "Estante de nichos: aritmética, geometría, astronomía y armonía", new Vector3(-3.4f, 0.9f, 0f), new Vector3(0.5f, 1.8f, 3f), GrWood);
        Prop(council, "Gnomon", new Vector3(3.4f, 0.8f, -1.6f), new Vector3(0.12f, 1.6f, 0.12f), GrBronze);

        Color robe = new Color(0.91f, 0.88f, 0.8f), red = new Color(0.54f, 0.23f, 0.16f), brown = new Color(0.42f, 0.32f, 0.24f), cream = new Color(0.72f, 0.66f, 0.56f);
        GameObject platon = Ancient(t, "Platón", new Vector3(1.6f, 0f, -7f), false, robe, true, 1.8f, "Mantis");
        GameObject socrates = Ancient(t, "Sócrates (gobernante)", new Vector3(7f, 0f, 18f), false, cream, true, 1.66f, "DungBeetle"); Routine(socrates, council, market);
        GameObject glaucon = Ancient(t, "Glaucón (guardián)", new Vector3(-15f, 0f, 6f), false, red, true, 1.82f, "Ant"); Routine(glaucon, mess, gym);
        GameObject adimanto = Ancient(t, "Adimanto (guardián)", new Vector3(-14f, 0f, 10f), false, red, true, 1.8f, "Ant"); Routine(adimanto, gym, mess);
        GameObject hipareta = Ancient(t, "Hipareta (guardiana)", new Vector3(6f, 0f, 7f), true, red, false, 1.74f, "Ant"); Routine(hipareta, gym, mess);
        GameObject cefalo = Ancient(t, "Céfalo (anciano)", new Vector3(-12f, 0f, -3f), false, cream, true, 1.6f, "Cicada"); Routine(cefalo, temple, market);
        GameObject polemarco = Ancient(t, "Polemarco (herrero)", new Vector3(2f, 0f, -2f), false, brown, true, 1.76f, "Termite"); Routine(polemarco, market);
        GameObject nurse = Ancient(t, "Nodriza de la crianza", new Vector3(19f, 0f, 7f), true, cream, false, 1.6f, "Ladybug"); Routine(nurse, nursery);
        GameObject shepherd = Ancient(t, "Pastor del redil", new Vector3(16f, 0f, -4f), false, brown, true, 1.7f, "Cricket"); Routine(shepherd, fold);
        Label(platon.transform, "Platón (52 años, escribiendo la República)", 2.3f);
        int n = 9;

        Mission(t, "La República: Calípolis, en la mente de Platón", StoryMission.Marga.Bonds, 80f, GrSteps(sc, spots).ToArray(),
            "Dentro de la mente de Platón, hacia 375 a. C., mientras escribe la República: Calípolis, «la ciudad bella» (VII 527c), sobre la Sala de asambleas del santuario a escala de hormiga. Es ficción, el diseño del libro, hecho con arquitectura real de su siglo. Platón va contigo: en cada sitio tú preguntas y él responde haciéndolo (ordena sus respuestas).",
            new[]
            {
                "La República es un diálogo de Platón escrito hacia 375 a. C. Sócrates y los hermanos de Platón, Glaucón y Adimanto, buscan qué es la justicia y, para verla en grande, imaginan una ciudad desde sus necesidades (libro II).",
                "En ella hay tres clases: los gobernantes, los guardianes (auxiliares) y los productores. Los guardianes viven en un campamento, comen juntos y no tienen oro ni casa propia (III 416d–417b); mujeres y hombres reciben la misma educación (V 451c–457b).",
                "La justicia, dice el libro, es que cada uno haga lo suyo (IV 433a). Gobiernan los filósofos, que estudian aritmética, geometría, astronomía y armonía, y luego dialéctica (VII 521c–541b). La alegoría de la caverna (VII 514a–517a) explica por qué.",
                "Esta ciudad nunca existió. Platón la llamó un modelo «en el cielo» (IX 592b). Muchas de sus ideas (la crianza común de los hijos, la censura de los poetas) se discuten y critican desde Aristóteles (Política II 1–5).",
            },
            new[]
            {
                "Platón, República (trad. C. Eggers Lan, Gredos, 1986), libros II–VII y IX.",
                "Aristóteles, Política II 1–5 (la crítica de la República) y II 8 (Hipódamo de Mileto).",
                "Cahill, N., Household and City Organization at Olynthus (2002); Camp, J. M., The Athenian Agora (1986).",
                "CodeShip, docs/design/microcosmos.md §La República y src/modules/microcosmos/data/republica.ts (integracion @ 85f426f).",
            },
            "Platón", "Esta ciudad quizá no exista en ninguna parte. Pero quien la ha visto puede vivir según ella.");
        return n;
    }

    // ══ EL LICEO DE ARISTÓTELES · Atenas, 330 a. C. · la Ética a Nicómaco ═════════════════════════════════════════════════════════════
    static int GrLiceo(Transform t)
    {
        const string sc = GreekMicrocosmos.Liceo;
        var spots = new Dictionary<string, Transform>();
        // El perípato (Diógenes Laercio V 2): de pasear enseñando les vino el nombre de peripatéticos.
        Transform peri = spots["bien"] = GrSpot(t, sc, "bien", new Vector3(0f, 0f, -6f));
        Columns(peri, new Vector3(-8f, 0f, 1.6f), new Vector3(8f, 0f, 1.6f), 7, 3.6f, GrMarble);
        Prop(peri, "Banco del perípato", new Vector3(0f, 0.22f, 2.6f), new Vector3(10f, 0.44f, 0.5f), GrMarble);
        // La palestra excavada en 1996 (calle Rigillis; Lygouri-Tolia 2002).
        Transform pal = spots["habito"] = GrSpot(t, sc, "habito", new Vector3(-15f, 0f, 2f));
        Prop(pal, "Foso de arena (skamma)", new Vector3(0f, 0.04f, 0f), new Vector3(5f, 0.08f, 5f), GrSand, false);
        Prop(pal, "Tanque frío del baño", new Vector3(3.6f, 0.3f, 2.4f), new Vector3(1.6f, 0.6f, 1.2f), GrMarble);
        Prop(pal, "Cítara en su soporte", new Vector3(-3.6f, 0.7f, 2.4f), new Vector3(0.5f, 0.9f, 0.2f), GrBronze);
        // La pista (II 6: Milón y la dieta del atleta).
        Transform track = spots["medio"] = GrSpot(t, sc, "medio", new Vector3(17f, 0f, -3f));
        Prop(track, "Pista de arena (dromos)", new Vector3(0f, 0.03f, 0f), new Vector3(2.4f, 0.06f, 14f), GrSand, false);
        Prop(track, "Mesa del entrenador: 10 minas de comida y 2", new Vector3(-2.2f, 0.4f, 0f), new Vector3(1.2f, 0.8f, 0.7f), GrWood);
        // El jardín (testamento de Teofrasto, Diógenes Laercio V 51–53).
        Transform garden = spots["deliberar"] = GrSpot(t, sc, "deliberar", new Vector3(14f, 0f, 9f));
        Prop(garden, "Tierra para trazar figuras", new Vector3(0f, 0.03f, 0f), new Vector3(2.4f, 0.06f, 2.4f), M("Tierra_del_Iliso", 0.38f, 0.28f, 0.2f), false);
        for (int k = 0; k < 2; k++) Prop(garden, "Bancal del jardín", new Vector3(-2.4f + k * 4.8f, 0.12f, 1.6f), new Vector3(1.2f, 0.24f, 2.4f), M("Tierra_del_Iliso", 0.38f, 0.28f, 0.2f), false);
        // El mouseion con la mesa de los constructores y la regla de plomo de Lesbos (V 10).
        Transform mus = spots["justicia"] = GrSpot(t, sc, "justicia", new Vector3(-16f, 0f, 14f), 3.4f);
        Prop(mus, "Suelo del mouseion", new Vector3(0f, 0.3f, 0.6f), new Vector3(5f, 0.6f, 5f), GrMarble);
        Prop(mus, "Grada", new Vector3(0f, 0.15f, -2.3f), new Vector3(5f, 0.3f, 0.6f), GrMarble);
        Prop(mus, "Mesa de los constructores", new Vector3(0f, 1f, 0.4f), new Vector3(1.6f, 0.8f, 0.8f), GrWood);
        Prop(mus, "Regla de plomo de Lesbos", new Vector3(0f, 1.42f, 0.4f), new Vector3(0.9f, 0.04f, 0.1f), M("Plomo", 0.45f, 0.47f, 0.5f), false);
        for (int k = 0; k < 3; k++) Prop(mus, "Estatua de una Musa", new Vector3(-1.6f + k * 1.6f, 1.4f, 2.6f), new Vector3(0.45f, 1.6f, 0.45f), GrMarble);
        // La biblioteca de Aristóteles (Estrabón XIII 1.54): estantes de nichos, mapas (pínakes) y las 158 constituciones.
        Transform lib = spots["prudencia"] = GrSpot(t, sc, "prudencia", new Vector3(-4f, 0f, 16f), 3.4f);
        Prop(lib, "Grada de la biblioteca", new Vector3(0f, 0.1f, -2.4f), new Vector3(4f, 0.2f, 0.6f), GrMarble);
        Prop(lib, "Suelo de la biblioteca", new Vector3(0f, 0.2f, 0.6f), new Vector3(6f, 0.4f, 5.4f), GrMarble);
        for (int k = 0; k < 3; k++) Prop(lib, "Estante de nichos con rollos", new Vector3(-2f + k * 2f, 1.3f, 3f), new Vector3(1.8f, 1.8f, 0.5f), GrWood);
        Prop(lib, "Pinax (mapa pintado)", new Vector3(-2.9f, 1.6f, 0.6f), new Vector3(0.08f, 1f, 1.4f), GrClay, false);
        Prop(lib, "Caja de rollos: las 158 constituciones", new Vector3(2f, 0.6f, 0.4f), new Vector3(0.8f, 0.5f, 0.6f), GrWood);
        Prop(lib, "Mesa de leer", new Vector3(0f, 0.6f, 0.4f), new Vector3(1.4f, 0.8f, 0.8f), GrWood);
        // La casa junto al jardín, tipo Olinto: la cocina (pasteles de miel) y el andrón con las klinai.
        Transform kitchen = spots["akrasia"] = GrSpot(t, sc, "akrasia", new Vector3(9f, 0f, 19f));
        Prop(kitchen, "Hogar (eschara)", new Vector3(0f, 0.2f, 0f), new Vector3(1.2f, 0.4f, 1.2f), GrClay);
        Prop(kitchen, "Mesa con pasteles de miel y sésamo", new Vector3(1.8f, 0.4f, 0.6f), new Vector3(1.2f, 0.8f, 0.7f), GrWood);
        Transform andron = spots["amistad"] = GrSpot(t, sc, "amistad", new Vector3(19f, 0f, 17f));
        for (int k = 0; k < 4; k++) { float a = Mathf.PI * 0.5f * k; Prop(andron, "Kline", new Vector3(Mathf.Cos(a) * 2.4f, 0.3f, Mathf.Sin(a) * 2.4f), k % 2 == 0 ? new Vector3(0.8f, 0.6f, 2f) : new Vector3(2f, 0.6f, 0.8f), GrWood); }
        Prop(andron, "Crátera", new Vector3(0f, 0.4f, 0f), new Vector3(0.6f, 0.8f, 0.6f), GrClay);
        // La arboleda de plátanos junto al Iliso (Platón, Fedro 229a).
        Transform grove = spots["contemplar"] = GrSpot(t, sc, "contemplar", new Vector3(2f, 0f, 23f));
        Prop(t, "El río Iliso", new Vector3(0f, 0.02f, 26f), new Vector3(30f, 0.04f, 2.4f), GrWater, false);
        Tree(t, "Plátano de oriente", new Vector3(-2f, 0f, 22f), GrBark, GrLeaf, 9f);
        Tree(t, "Plátano de oriente", new Vector3(6f, 0f, 22f), GrBark, GrLeaf, 9f);
        Prop(grove, "Banco bajo los plátanos", new Vector3(0f, 0.22f, 0f), new Vector3(2f, 0.44f, 0.5f), GrMarble);

        Color robe = new Color(0.92f, 0.89f, 0.8f), blue = new Color(0.3f, 0.4f, 0.6f), ochre = new Color(0.75f, 0.6f, 0.35f), red = new Color(0.55f, 0.24f, 0.2f);
        GameObject aristoteles = Ancient(t, "Aristóteles", new Vector3(1.6f, 0f, -8f), false, blue, true, 1.72f, "Grasshopper");
        GameObject teofrasto = Ancient(t, "Teofrasto", new Vector3(12f, 0f, 7f), false, ochre, true, 1.74f, "Cicada"); Routine(teofrasto, garden, lib);
        GameObject eudemo = Ancient(t, "Eudemo de Rodas", new Vector3(-6f, 0f, 13f), false, robe, true, 1.7f, "Firefly"); Routine(eudemo, lib, peri);
        GameObject aristoxeno = Ancient(t, "Aristóxeno", new Vector3(-13f, 0f, 4f), false, red, true, 1.68f, "Cricket"); Routine(aristoxeno, pal, mus);
        GameObject dicearco = Ancient(t, "Dicearco", new Vector3(-2f, 0f, 14f), false, ochre, true, 1.7f, "DungBeetle"); Routine(dicearco, lib, peri);
        GameObject pitias = Ancient(t, "Pitias (su hija)", new Vector3(16f, 0f, 15f), true, red, false, 1.5f, "Ladybug"); Routine(pitias, andron, kitchen);
        GameObject herpilis = Ancient(t, "Herpilis", new Vector3(10f, 0f, 17f), true, ochre, false, 1.62f, "Ant"); Routine(herpilis, kitchen, andron);
        GameObject nicomaco = Ancient(t, "Nicómaco (su hijo)", new Vector3(12f, 0f, 20f), false, robe, false, 1.2f, "Cricket"); Routine(nicomaco, kitchen, garden);
        GameObject paido = Ancient(t, "Paidotriba del Liceo", new Vector3(-16f, 0f, 0f), false, red, true, 1.78f, "Termite"); Routine(paido, pal, track);
        Label(aristoteles.transform, "Aristóteles (54 años)", 2.2f);
        int n = 9;

        Mission(t, "El Liceo de Aristóteles: la Ética a Nicómaco", StoryMission.Marga.Bonds, 80f, GrSteps(sc, spots).ToArray(),
            "El Liceo, gimnasio de Apolo Licio al este de Atenas, en 330 a. C., sobre el Aula del santuario a escala de hormiga. Aristóteles enseña paseando; tú eres su pupila: le haces las preguntas y él te da las respuestas haciéndolas (ordénalas). Un libro de la Ética a Nicómaco en cada sitio.",
            new[]
            {
                "Aristóteles (384–322 a. C.) estudió 20 años en la Academia de Platón. En 335 a. C. volvió a Atenas y enseñó en el Liceo, un gimnasio dedicado a Apolo Licio. Por enseñar paseando por el perípato, a su escuela la llamaron peripatética (Diógenes Laercio V 2).",
                "Reunió la primera gran biblioteca conocida (Estrabón XIII 1.54) y, con sus discípulos, 158 constituciones de ciudades griegas; solo se conserva la de Atenas. La palestra del Liceo se encontró en 1996 al excavar en la calle Rigillis de Atenas.",
                "La Ética a Nicómaco, en diez libros, trata de la felicidad (eudaimonía), la virtud como término medio que se hace con la costumbre, la justicia, la prudencia, la falta de dominio (akrasía), la amistad y la vida contemplativa; termina pidiendo estudiar las leyes: la Política.",
                "Su hija Pitias, su compañera Herpilis y su hijo Nicómaco aparecen en su testamento (Diógenes Laercio V 11–16). Teofrasto lo sucedió y dejó el jardín y el perípato a sus discípulos (V 51–57).",
            },
            new[]
            {
                "Aristóteles, Ética a Nicómaco (trad. J. Pallí Bonet, Gredos, 1985), libros I–X, con las referencias de Bekker.",
                "Diógenes Laercio, Vidas de los filósofos ilustres V (Aristóteles y Teofrasto: testamentos).",
                "Lynch, J. P., Aristotle's School (1972); Lygouri-Tolia, E., «Excavating an ancient palaestra in Athens» (2002).",
                "Estrabón, Geografía XIII 1.54 (la biblioteca de Aristóteles).",
                "CodeShip, docs/design/microcosmos.md §El Liceo y src/modules/microcosmos/data/liceo.ts (integracion @ 85f426f).",
            },
            "Aristóteles", "Lo que hay que aprender para hacerlo, lo aprendemos haciéndolo. Ahora te toca a ti.");
        return n;
    }
}
