using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// EL SANTUARIO 3 (EL AÉREO) COMO MONTAÑA HUECA: medidas y datos (PB-171 lote M9; docs/areas/santuario3.md). Portado del diseño de
/// CodeShip (rama integracion, 85f426f): <c>docs/design/santuario3-estructura.md</c> (canónico, §1–§13), <c>montana-hueca.md</c>,
/// <c>edificios-y-pisos.md</c>, <c>research/glicinia.md</c> y <c>research/cielo-nave-y-pinturas.md</c>. Solo datos y geometría pura:
/// lo dibuja <c>Sanctuary3SceneBuilder</c> (Editor, por partes) y lo comprueba <c>MontanaHuecaTest</c> (grupo 167).
///  · FUERA: la montaña es una pirámide escalonada de 520 × 335 m sobre la isla de las alturas, MACIZA: solo tres compuertas a ras del
///    suelo en la cara sur (portal de hormigón y tierra amontonada detrás), el helipuerto en la explanada de la sur y las islas de fuera.
///  · DENTRO (otra parte del plano, como la NAVE de CodeShip): 1280 m de lado, excavada 40 m bajo el mar, muros hasta 200 m y techo en
///    punta a 1025 m (caras a ~52°); tras cada compuerta, un túnel de 48 m hasta su muelle en el muro sur. Se pasa por la hoja (teletransporte),
///    como en CodeShip, donde también es un cambio de escena: la nave es más ancha que la montaña.
/// </summary>
public static class Sanctuary3Rule
{
    public const string Scene = "Santuario_3", RootName = "Santuario_3";
    public const string PartMountain = "S3_Montana", PartIslands = "S3_Islas", PartNave = "S3_Nave", PartSky = "S3_Cielo", PartTrees = "S3_Arboles", PartFloors = "S3_Pisos";
    public static readonly string[] Parts = { PartMountain, PartIslands, PartNave, PartSky, PartTrees, PartFloors };

    /// <summary>Presupuesto de objetos (Transform) por parte (W5, W13: el PC de Berón tiene 16 GB y 2 núcleos). Lo mide la prueba 167.</summary>
    public static int Budget(string part)
    {
        switch (part)
        {
            case PartMountain: return 150;
            case PartIslands: return 150;
            case PartNave: return 900;
            case PartSky: return 20;
            case PartTrees: return 800;
            case PartFloors: return 2600;
            default: return 0;
        }
    }

    // ── DÓNDE ESTÁ (lejos del santuario 1, del Aéreo y de los microcosmos: se puede cargar encima de la SampleScene) ──
    /// <summary>Centro de la base de la montaña, a ras del suelo de la isla de las alturas.</summary>
    public static readonly Vector3 Outside = new Vector3(-12000f, 0f, 0f);
    /// <summary>Centro de la nave, al nivel del lago (CodeShip la pone en (9000, 9000), a más de 2 km de toda isla).</summary>
    public static readonly Vector3 Nave = new Vector3(-12000f, 0f, 6000f);

    // ── FUERA (§1, §2) ──
    public const float PyramidBase = 520f, PyramidHeight = 335f, PyramidStep = 8f;
    /// <summary>Isla de las alturas (Hunza, Karakórum): 1600 × 1200 m.</summary>
    public const float HeightsX = 1600f, HeightsZ = 1200f, SeaY = -3f;
    /// <summary>E14: el paso de la compuerta, el mayor animal + 2 m a cada lado y encima (CodeShip GATE_PASSAGE: 40 × 13,8 m).</summary>
    public const float GateW = 40f, GateH = 13.8f, PortalThick = 12f, PortalMargin = 3f;
    public static readonly float[] GateX = { -150f, 0f, 150f };
    public static readonly string[] GateIds = { "suroeste", "sur", "sureste" };
    public const float HelipadRadius = 12f, ClearRadius = 28f;
    public static float PyramidHalfAt(float y) => PyramidBase * 0.5f * Mathf.Clamp01(1f - y / PyramidHeight);
    /// <summary>Delante de la hoja de la compuerta <paramref name="i"/> (fuera), a ras del suelo.</summary>
    public static Vector3 GateFront(int i) => Outside + new Vector3(GateX[i], 0f, -PyramidBase * 0.5f - PortalThick);
    /// <summary>Donde «Salir» deja a quien sale: 8 m delante de la hoja, mirando al sur.</summary>
    public static Vector3 GateOutsideArrival(int i) => GateFront(i) + new Vector3(0f, 0f, -8f);
    public static Vector3 Helipad => Outside + new Vector3(0f, 0f, -PyramidBase * 0.5f - PortalThick - 70f);

    public struct Island
    {
        public string id, name, why; public Vector2 offset, size;
        public Island(string id, string name, float x, float z, float sx, float sz, string why) { this.id = id; this.name = name; offset = new Vector2(x, z); size = new Vector2(sx, sz); this.why = why; }
        public Vector3 Center => Outside + new Vector3(offset.x, 0f, offset.y);
    }
    /// <summary>Las islas de fuera (§1): entrenamiento con helipuerto, lanzadera, parque energético, muelle aéreo, plataforma de tripulación y glaciar.</summary>
    public static readonly Island[] Islands =
    {
        new Island("entrenamiento", "Isla de entrenamiento", -1150f, -700f, 300f, 220f, "campus del entrenamiento de astronauta, con su helipuerto"),
        new Island("lanzadera", "Lanzadera", -1250f, 450f, 220f, 220f, "Falcon 9 / Dragon; el funcionamiento está en la escena Santuario_Aereo"),
        new Island("parque", "Parque energético", 1250f, 350f, 320f, 220f, "turbinas y placas; la lógica de la energía está en EnergySite"),
        new Island("glaciar", "Glaciar", 1050f, -950f, 420f, 300f, "hielo de glaciar del Karakórum"),
        new Island("muelle", "Muelle aéreo", 0f, -1000f, 120f, 60f, "donde se atraca al llegar"),
        new Island("tripulacion", "Plataforma de tripulación", -520f, -1050f, 100f, 100f, "torre de acceso de la tripulación"),
    };
    public static readonly string[] RequiredIslands = { "entrenamiento", "lanzadera", "parque", "glaciar" };

    // ── LA NAVE (§3) ──
    public const float InnerHalf = 640f, WallTop = 200f, ApexY = 1025f, BottomY = -40f, LakeY = 0f;
    public const float IsleRadius = 280f, IsleTop = 1f, CentreFree = 45f, PanelM = 40f;
    public const float MuralW = 160f, RegisterH = 40f, MuralY0 = 40f, CorniceY0 = 160f, CorniceH = 12f, SkyFromY = 172f;
    public const int Registers = 3, MuralsPerWall = 4;
    public const float TunnelLength = 48f, DockDepth = 40f, DockY = 1f;
    /// <summary>Alto del techo de la nave en (x, z) relativo a su centro: muros hasta 200 m, caras en punta hasta el vértice.</summary>
    public static float CeilingAt(float x, float z)
    {
        float m = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
        if (m >= InnerHalf) return WallTop;
        return WallTop + (ApexY - WallTop) * (1f - m / InnerHalf);
    }
    public static Vector3 Apex => Nave + new Vector3(0f, ApexY, 0f);
    /// <summary>La celda de la abeja flota en el eje a media altura entre la isla y el vértice (§7).</summary>
    public static Vector3 BeeCell => Nave + new Vector3(0f, (IsleTop + ApexY) * 0.5f, 0f);

    // Muros: 0 norte (+z), 1 este (+x), 2 sur (−z), 3 oeste (−x). «along» corre por el muro (x en norte y sur, z en este y oeste).
    public static readonly string[] WallNames = { "norte", "este", "sur", "oeste" };
    public static Vector3 WallInward(int w) => w == 0 ? Vector3.back : w == 1 ? Vector3.left : w == 2 ? Vector3.forward : Vector3.right;
    /// <summary>Punto (local de la nave) en la cara interior del muro <paramref name="w"/>, a <paramref name="out"/> m hacia dentro.</summary>
    public static Vector3 WallPoint(int w, float along, float y, float @out = 0f)
    {
        Vector3 p = w == 0 ? new Vector3(along, y, InnerHalf) : w == 1 ? new Vector3(InnerHalf, y, along) : w == 2 ? new Vector3(along, y, -InnerHalf) : new Vector3(-InnerHalf, y, along);
        return p + WallInward(w) * @out;
    }

    // Túneles y muelles (E14, montana-hueca.md «Compuertas y túneles»): salen por el muro sur.
    /// <summary>Al pie del túnel (junto a la hoja de dentro), en el suelo: donde «Entrar» deja a quien entra, mirando a la nave.</summary>
    public static Vector3 TunnelStart(int i) => Nave + new Vector3(GateX[i], DockY, -InnerHalf - TunnelLength + 6f);
    public static Vector3 DockCenter(int i) => Nave + new Vector3(GateX[i], DockY, -InnerHalf + DockDepth * 0.5f);

    // ── MURALES (§3: 4 por muro, 3 registros de 40 m, 49 escenas de 7 culturas) ──
    public static float MuralCenter(int m) => -InnerHalf + 160f + m * 320f;   // −480, −160, 160, 480: 80 m a los extremos y 160 m entre ellos
    public static float RegisterBottom(int r) => CorniceY0 - RegisterH * (r + 1);   // r 0 arriba … 2 abajo
    public static int RegisterIndex(int w, int m, int r) => (w * MuralsPerWall + m) * Registers + r;
    public const int RegisterCount = 4 * MuralsPerWall * Registers;
    /// <summary>Qué cultura va en cada mural (WALL_ART.pattern): norte todo Egipto; sur Grecia y China Song; este Bonampak y Teotihuacan; oeste Ajanta y Dunhuang.</summary>
    public static int CultureOf(int w, int m)
    {
        switch (w)
        {
            case 0: return 0;
            case 2: return m < 2 ? 1 : 2;
            case 1: return m < 2 ? 3 : 4;
            default: return m < 2 ? 5 : 6;
        }
    }
    public static readonly string[] Cultures = { "Egipto", "Grecia", "China Song", "Bonampak", "Teotihuacan", "Ajanta", "Dunhuang" };
    /// <summary>Las escenas reales de cada cultura (con su fuente), en su orden de lectura. 12 + 7 + 6 × 5 = 49.</summary>
    public static readonly string[][] Scenes =
    {
        new[] {   // Egipto (Wilkinson 2003; papiro de Hunefer BM EA 9901; QV66; BM EA 37977; TT1; KV57; Kom Ombo)
            "La pesada del corazón (papiro de Hunefer, BM EA 9901)", "Hunefer ante Osiris (BM EA 9901)", "La apertura de la boca (BM EA 9901)",
            "Nefertari con Isis (QV66)", "Nefertari ante Thot (QV66)", "Nefertari jugando al senet (QV66)", "La barca de Ra", "Set contra Apofis",
            "Nebamun cazando en las marismas (BM EA 37977)", "Sennedjem arando (TT1)", "Horemheb ante los dioses (KV57)", "La ofrenda a Sobek (Kom Ombo)" },
        new[] {   // Grecia: el friso del Partenón (bloques IV–VI del friso este; relieve sobre azul pintado, Verri 2009)
            "Hermes, Dioniso, Deméter y Ares (friso este, bloque IV)", "Hera y Zeus en su trono (bloque V)", "La entrega del peplo (bloque V)",
            "Atenea con la égida y Hefesto con su muleta (bloque V)", "Poseidón, Apolo, Artemisa, Afrodita y Eros (bloque VI)",
            "La procesión: doncellas y portadores", "La procesión: jinetes y vacas del sacrificio" },
        new[] {   // China Song: «A lo largo del río durante el festival Qingming» (Zhang Zeduan, s. XII, Museo del Palacio), entero y en su orden
            "Qingming 1: las afueras (sauces sin hojas, burros, una silla de manos)", "Qingming 2: el río Bian (barcos de carga y sirgadores)",
            "Qingming 3: el Puente Arco Iris (el barco que baja el mástil)", "Qingming 4: la puerta de la ciudad y la caravana de camellos",
            "Qingming 5: las calles (tiendas, tabernas con bandera, carros de bueyes)", "Qingming 6: las gentes de todos los oficios" },
        new[] {   // Bonampak (Estructura 1, cuartos 1–3, c. 790)
            "Cuarto 1: la corte con capas blancas", "Cuarto 1: los músicos", "Cuarto 1: la inscripción de Serie Inicial",
            "Cuarto 2: la batalla", "Cuarto 2: los cautivos", "Cuarto 3: la danza con penachos de quetzal" },
        new[] {   // Teotihuacan (Tepantitla, Palacio de los Jaguares, Atetelco)
            "Tepantitla: la gran diosa con el árbol", "Tepantitla: el Tlalocan y sus juegos", "Tepantitla: los nadadores del Tlalocan",
            "Los jaguares con caracol (Palacio de los Jaguares)", "Los coyotes en red (Atetelco)", "Tláloc derramando el agua" },
        new[] {   // Ajanta (cuevas 1, 10, 17)
            "Padmapani con el loto azul (cueva 1)", "El Buda en meditación (padmasana y dhyana mudra)", "El Buda enseñando",
            "Jataka de Chaddanta (cueva 10)", "Jataka de Mahajanaka (cueva 1)", "Apsaras" },
        new[] {   // Dunhuang (Mogao)
            "Feitian con sus cintas", "Los mil budas", "El ciervo de nueve colores (cueva 257)", "El sermón",
            "La bailarina con la pipa a la espalda (cueva 112)", "Los bodhisattvas" },
    };
    public static int SceneCount { get { int n = 0; foreach (string[] s in Scenes) n += s.Length; return n; } }

    // ── EL CIELO (§3: un solo cielo de la cornisa al vértice; proyección azimutal equidistante desde el centro de la isla) ──
    /// <summary>Ángulo desde el cénit que llega al borde del lienzo (DOME: 80°).</summary>
    public const float DomeMaxDeg = 80f;
    /// <summary>Distancia del Sol al centro galáctico y radio del disco (años luz).</summary>
    public const float SunLy = 27000f, GalaxyLy = 50000f;
    /// <summary>Fracción de la cara (de la base al vértice) donde está el centro de la ventana de cada sistema.</summary>
    public const float WindowAlongFace = 0.35f, WindowM = 680f;
    /// <summary>Un sistema por cara: norte el solar, este Alfa Centauri, oeste Barnard, sur Épsilon Eridani.</summary>
    public static readonly string[] FaceSystems = { "Sistema solar", "Alfa Centauri", "Épsilon Eridani", "Estrella de Barnard" };   // por muro 0..3
    /// <summary>Centro de la ventana de la cara <paramref name="w"/> (local de la nave).</summary>
    public static Vector3 WindowCenter(int w) => Vector3.Lerp(WallPoint(w, 0f, WallTop), new Vector3(0f, ApexY, 0f), WindowAlongFace);
    /// <summary>Ángulo desde el cénit (grados) de un punto local de la nave, visto desde el centro de la isla.</summary>
    public static float ZenithDeg(Vector3 local) => Vector3.Angle(Vector3.up, local - new Vector3(0f, IsleTop, 0f));
    /// <summary>La proyección del cielo: punto local de la nave → (u, v) del lienzo. Norte arriba (v+), este a la derecha (u+).</summary>
    public static Vector2 DomeUV(Vector3 local)
    {
        Vector3 d = local - new Vector3(0f, IsleTop, 0f);
        float r = Mathf.Clamp01(ZenithDeg(local) / DomeMaxDeg);
        float az = Mathf.Atan2(d.x, d.z);
        return new Vector2(0.5f + 0.5f * r * Mathf.Sin(az), 0.5f + 0.5f * r * Mathf.Cos(az));
    }
    /// <summary>Años luz por grado desde el cénit: pone el Sol en el centro de la ventana del sistema solar (cara norte).</summary>
    public static float LyPerDeg => SunLy / ZenithDeg(WindowCenter(0));
    /// <summary>Radio del borde de la galaxia en el lienzo (0..1): cae en los muros (~75°).</summary>
    public static float GalaxyEdgeUV => GalaxyLy / LyPerDeg / DomeMaxDeg;

    /// <summary>Planetas del sistema solar: semieje (UA), longitud media J2000 (°) y periodo (días): elementos medios de JPL
    /// («Approximate Positions of the Planets», Standish), en órbita circular. Más 142 Polana y Bennu (asteroides del santuario 6).</summary>
    public static readonly (string name, float a, float L0, float days)[] Planets =
    {
        ("Mercurio", 0.387f, 252.25f, 87.969f), ("Venus", 0.723f, 181.98f, 224.701f), ("Tierra", 1f, 100.46f, 365.256f), ("Marte", 1.524f, 355.45f, 686.98f),
        ("Júpiter", 5.203f, 34.40f, 4332.59f), ("Saturno", 9.537f, 49.94f, 10759.22f), ("Urano", 19.19f, 313.23f, 30688.5f), ("Neptuno", 30.07f, 304.88f, 60182f),
        ("142 Polana", 2.42f, 0f, 1375f), ("Bennu", 1.126f, 0f, 436.6f),
    };
    /// <summary>Días desde J2000 hasta la fecha del juego en CodeShip (12-11-2026).</summary>
    public const float DaysJ2000ToGame = 9812.5f;
    /// <summary>Escala de las ventanas en raíz cuadrada (CodeShip): semieje 40·√a m en el solar, 34·√a en Épsilon Eridani; 9 m por UA en
    /// Alfa Centauri; 7 km por UA en Barnard.</summary>
    public static float SolarM(float au) => 40f * Mathf.Sqrt(au);

    // ── ÁRBOLES COLOSALES (§4: glicinias de bloques girados; research/glicinia.md) ──
    public static readonly string[] TreeNames = { "Servicios", "Entrenamiento", "Ciencias", "Producción", "Árbol de los Campos", "Entrenamiento de astronautas I", "Entrenamiento de astronautas II" };
    public const float TreeRing = 440f, TreeTopGap = 8f, TreeForkFrac = 0.22f, TreeTrunkAtFork = 34f, TreeBaseFlare = 1.8f, CrownReach = 100f, CarpetLaneY = 170f;
    public const int TreeStems = 3, TreeArms = 6;
    /// <summary>Sitio (local de la nave) del árbol <paramref name="i"/>: en el lago, a 440 m del centro, repartidos desde el norte.</summary>
    public static Vector3 TreeSite(int i)
    {
        float a = (90f + i * 360f / TreeNames.Length) * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(a) * TreeRing, BottomY, Mathf.Sin(a) * TreeRing);
    }

    // ── PISOS QUE NACEN DE LOS MUROS (§4, E2–E4, E13; edificios-y-pisos.md) ──
    public const float FloorFirstY = 12f, FloorLevelStep = 22f, FloorColumnGap = 6f, FloorWallGap = 0.5f, FloorKeepOutAbove = 8f;
    /// <summary>El bloque de muro de cada edificio del santuario 1: muro y tramo (along) donde van sus pisos, 4 columnas en molinete.</summary>
    public struct WallBlock { public string key; public int wall; public float from, to; public WallBlock(string k, int w, float a, float b) { key = k; wall = w; from = a; to = b; } }
    public static readonly WallBlock[] WallBlocks =
    {
        new WallBlock("Servicio", 0, 40f, 620f),        // norte, al este del centro
        new WallBlock("Entrenamiento", 1, -620f, -20f), // este, al sur
        new WallBlock("Campos", 1, 20f, 620f),          // este, al norte
        new WallBlock("Ciencia", 2, -620f, -200f),      // sur, al oeste de las compuertas
        new WallBlock("Producci", 3, -620f, 620f),      // oeste
    };
    /// <summary>El bloque del edificio <paramref name="building"/> (por su nombre); si no se conoce, el resto del muro norte (al oeste).</summary>
    public static WallBlock BlockFor(string building)
    {
        foreach (WallBlock b in WallBlocks) if (!string.IsNullOrEmpty(building) && building.Contains(b.key)) return b;
        return new WallBlock("otro", 0, -620f, -20f);
    }
    /// <summary>E3 en el muro: cada nivel en dos de las cuatro columnas, el de arriba sobre el hueco (molinete). Columna del piso k.</summary>
    public static int FloorColumn(int k) { int level = k / 2, slot = k % 2; return (level % 2 == 0 ? 0 : 1) + slot * 2; }
    public static float FloorY(int level) => FloorFirstY + FloorLevelStep * level;

    /// <summary>El rectángulo (along, y) que ocupa un registro en su muro.</summary>
    public static Rect RegisterRect(int m, int r) => new Rect(MuralCenter(m) - MuralW * 0.5f, RegisterBottom(r), MuralW, RegisterH);

    /// <summary>Reparte las escenas de cada cultura entre sus registros que quedan (ninguna se pierde): devuelve el texto de cada registro.</summary>
    public static string[] DistributeScenes(bool[] kept)
    {
        var texts = new string[RegisterCount];
        for (int c = 0; c < Cultures.Length; c++)
        {
            var regs = new List<int>();
            for (int w = 0; w < 4; w++) for (int m = 0; m < MuralsPerWall; m++) if (CultureOf(w, m) == c)
                        for (int r = 0; r < Registers; r++) { int i = RegisterIndex(w, m, r); if (kept == null || kept[i]) regs.Add(i); }
            if (regs.Count == 0) continue;
            string[] sc = Scenes[c];
            for (int s = 0; s < sc.Length; s++)
            {
                int i = regs[Mathf.Min(regs.Count - 1, s * regs.Count / sc.Length)];
                texts[i] = string.IsNullOrEmpty(texts[i]) ? sc[s] : texts[i] + " · " + sc[s];
            }
        }
        return texts;
    }
}
