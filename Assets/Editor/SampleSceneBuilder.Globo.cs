using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// EL GLOBO DE AGUA DEL SANTUARIO 1 (PB-170 fase F5 · PB-171 lote M12; docs/areas/rediseno-pisos-arboles.md §6 F5, docs/fauna/pulpo-gigante.md;
/// CodeShip <c>sanctuary-one/data/globo.ts</c> y <c>layout.ts aquarium()</c>, 85f426f). Se construye EN LA SAMPLESCENE ABIERTA sin rehacer el Blockout
/// (W5: el Blockout completo reinició una vez el PC de 16 GB): menú «Build globo de agua del s1». Idempotente: borra el globo anterior.
///  · SITIO: en CodeShip el globo nace del mar central entre los casquetes (fase F3, aún no hecha aquí). Mientras, se busca el sitio de mar abierto
///    más cercano a los edificios-árbol del s1 donde la boquilla sale del agua (sin hielo ni nada debajo), la barriga deja 16 m a lo que alcanza
///    cada árbol (T: regla de los 16 m) y a todo lo alto, no corta la línea entre dos árboles (las alfombras vuelan de uno a otro) y queda fuera
///    de la lanzadera, el parque energético y la exclusión nuclear. Si no cabe con 140 m de radio, el globo se hace más pequeño (F5).
///  · FORMA (<see cref="WaterGlobe.RadiusAt(float, float, float, float, float, float)"/>): capas de 8 m de celdas de 8 m, cada una un
///    <see cref="WaterZone"/> (un trigger convexo, sin sólidos), enlazadas de abajo arriba; la piel, una sola malla. Más alto que cualquier árbol.
///  · VIDA (C5: solo la fauna somera del s1): ballenas por encima del huevo, focas por debajo (donde CodeShip pone delfines, que no son polares),
///    una foca y dos morsas en la boquilla; krill y peces para comer. La correa de <see cref="WaterGlobe"/> los mantiene dentro.
///  · EL PULPO: <see cref="GiantOctopusDirector"/> con el globo, la boquilla, la guarida bajo el globo, el mar (la laguna), el comedero (las orcas),
///    los troncos de todos los edificios-árbol y el nivel del mar.
/// En el Blockout completo solo entra con <see cref="GlobeInBlockout"/> (apagado hasta medir el rendimiento en vivo, F5).
/// </summary>
public static partial class SampleSceneBuilder
{
    public const string GlobeRootName = "Globo_Agua_s1";
    /// <summary>¿El Blockout completo construye también el globo? Apagado: F5 pide medir el rendimiento antes, con el menú suelto.</summary>
    public static bool GlobeInBlockout = false;

    /// <summary>Medidas de CodeShip (GLOBE_SPHERE, perfil de la boquilla); el pie, en círculo (aquí no hay mar central del que copiar la forma).</summary>
    public const float GlobeRadius = 140f, GlobeBellyY = 185f, GlobeFootRadius = 24f, GlobeNeckRadius = 10f, GlobeNeckTopY = 40f;
    /// <summary>Hueco mínimo entre el globo y cualquier edificio (la regla de los 16 m entre vecinos).</summary>
    public const float GlobeClearance = 16f;
    /// <summary>Lo que el globo deja libre a la lanzadera y al parque energético (escena del Santuario Aéreo, que se carga sobre este mar).</summary>
    const float GlobeKeepLaunch = 120f, GlobeKeepEnergy = 180f;
    /// <summary>Donde las orcas (BuildWildlifePopulation): ahí les da de comer el pulpo.</summary>
    static readonly Vector3 GlobeFeeding = new Vector3(72f, 0f, 32f);

    [MenuItem("Tools/Cold Sanctuary/Build globo de agua del s1 (F5, sin rehacer el Blockout)")]
    public static void BuildWaterGlobeMenu()
    {
        GameObject blockout = GameObject.Find(RootName);
        if (blockout == null) Debug.LogWarning("[Globo] No hay Blockout en la escena abierta (LevelDressing_AUTO): el globo se pone suelto y sin troncos que revisar.");
        Transform g = BuildWaterGlobe(blockout != null ? blockout.transform : null);
        if (g == null) return;
        EditorSceneManager.MarkSceneDirty(g.gameObject.scene);
        Selection.activeGameObject = g.gameObject;
        Debug.Log("[Globo] Hecho. Guarda la escena (Ctrl+S) para conservarlo; la prueba es el grupo 166 (GloboAguaTest).");
    }

    /// <summary>Construye (o rehace) el globo bajo <paramref name="parent"/> (el Blockout; null: suelto). Devuelve su raíz o null si no cabe.</summary>
    public static Transform BuildWaterGlobe(Transform parent)
    {
        for (int n = 0; n < 8; n++) { GameObject old = GameObject.Find(GlobeRootName); if (old == null) break; Object.DestroyImmediate(old); }

        ArbolCampos[] trees = Object.FindObjectsByType<ArbolCampos>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)
            .Where(t => t.gameObject.scene == EditorSceneManager.GetActiveScene()).OrderBy(t => t.building).ToArray();
        float tallest = 0f;
        foreach (ArbolCampos t in trees)
        {
            tallest = Mathf.Max(tallest, t.transform.position.y + t.rootHeight);
            foreach (Renderer r in t.GetComponentsInChildren<Renderer>(true)) tallest = Mathf.Max(tallest, r.bounds.max.y);
        }

        Vector2 site = default; float R = 0f, bellyY = 0f; bool found = false;
        foreach (float tryR in new[] { GlobeRadius, 120f, 100f, 80f })
        {
            bellyY = Mathf.Max(GlobeBellyY, tallest + 10f - tryR);   // más alto que cualquier árbol
            if (GlobeSite(trees, tryR, bellyY, out site)) { R = tryR; found = true; break; }
        }
        if (!found) { Debug.LogError("[Globo] No hay sitio de mar abierto para el globo (ni con 80 m de radio): revisar a mano."); return null; }

        Transform root = new GameObject(GlobeRootName).transform;
        if (parent != null) root.SetParent(parent, false);
        root.position = new Vector3(site.x, 0f, site.y);
        WaterGlobe wg = root.gameObject.AddComponent<WaterGlobe>();
        wg.belly = new Vector3(site.x, bellyY, site.y);
        wg.radius = R; wg.baseY = SeaRule.Surface - 4f;
        wg.footRadius = GlobeFootRadius; wg.neckRadius = GlobeNeckRadius; wg.neckTopY = GlobeNeckTopY;
        PolarLandscapeBuilder.IgnoreForNav(root.gameObject);   // el agua del globo no se anda

        // ── LAS CAPAS: un trigger convexo por capa (prisma de 24 lados), enlazadas de abajo arriba ──
        int count = WaterGlobe.LayerCountFor(wg.baseY, bellyY, R, wg.footRadius, wg.neckRadius, wg.neckTopY);
        Transform layersT = new GameObject("Globo_Capas").transform; layersT.SetParent(root, false);
        Mesh prism = GlobePrism(24);
        var layers = new WaterZone[count];
        float top = wg.baseY + count * WaterGlobe.LayerHeight;
        for (int k = 0; k < count; k++)
        {
            float ym = wg.baseY + (k + 0.5f) * WaterGlobe.LayerHeight, rz = WaterGlobe.ZoneRadius(wg.RadiusAt(ym));
            GameObject l = new GameObject($"Globo_Capa_{k:00}");
            l.transform.SetParent(layersT, false);
            l.transform.position = new Vector3(site.x, ym, site.y);
            l.transform.localScale = new Vector3(rz, WaterGlobe.LayerHeight, rz);
            MeshCollider mc = l.AddComponent<MeshCollider>(); mc.sharedMesh = prism; mc.convex = true; mc.isTrigger = true;
            WaterZone z = l.AddComponent<WaterZone>();
            z.underwaterFogColor = wg.FogColorAt(Mathf.Min(top - ym, rz));   // la del eje de la capa; en juego, la de la cámara (WaterGlobe)
            l.AddComponent<MediumZone>().medium = Medium.Water;
            layers[k] = z;
        }
        for (int k = 0; k + 1 < count; k++) layers[k].above = layers[k + 1];
        wg.layers = layers;

        // ── LA PIEL: una sola malla, cara a cara entre agua y aire (el pie abierto al mar) ──
        GameObject skin = new GameObject("Globo_Piel");
        skin.transform.SetParent(root, false);
        skin.AddComponent<MeshFilter>().sharedMesh = GlobeSkin(wg, count, out int quads);
        MeshRenderer mr = skin.AddComponent<MeshRenderer>();
        mr.sharedMaterial = GlobeWaterMaterial();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        // ── BOQUILLA, HUEVO Y GUARIDA ──
        Transform Mark(string name, Vector3 world) { Transform t = new GameObject(name).transform; t.SetParent(root, false); t.position = world; return t; }
        wg.nozzleExit = Mark("Globo_Boquilla_Salida", new Vector3(site.x, wg.baseY - 2f, site.y));   // bajo la primera capa: ya es el mar
        wg.egg = Mark("Pulpo_Huevo_Sitio", wg.belly);
        Transform den = Mark("Pulpo_Guarida", new Vector3(site.x + GlobeFootRadius + 10f, SeaRule.FloorY + 0.5f, site.y));
        Color rock = new Color(0.22f, 0.21f, 0.23f);
        KitchenProps.C(den, new Vector3(-9f, 5f, 0f), new Vector3(4f, 10f, 18f), rock, 0f, "Guarida_pared");
        KitchenProps.C(den, new Vector3(9f, 5f, 0f), new Vector3(4f, 10f, 18f), rock, 0f, "Guarida_pared");
        KitchenProps.C(den, new Vector3(0f, 11f, 0f), new Vector3(24f, 2.5f, 20f), rock, 0f, "Guarida_techo");
        wg.den = den;

        // ── LA VIDA SOMERA DEL S1 (C5) ──
        Transform life = new GameObject("Globo_Fauna").transform; life.SetParent(root, false);
        var residents = new List<Transform>();
        float half = GiantOctopus.EggLength * GiantOctopus.HatchlingOfGlobe * wg.Across * 0.5f;   // medio huevo
        float upY = bellyY + half + 15f, downY = bellyY - half - 15f;
        void Put(string species, Vector3 at, char sex, string name)
        {
            GameObject prefab = LoadAnimalPrefab(species);
            if (prefab == null) { Debug.LogWarning($"[Globo] Sin prefab de {species}: se omite."); return; }
            Animal a = Adult(prefab, life, at, sex, name);
            if (a != null) residents.Add(a.transform);
        }
        float rUp = wg.RadiusAt(upY) * 0.4f, rDown = wg.RadiusAt(downY) * 0.4f;
        Put("Whale", wg.belly + new Vector3(rUp, upY - bellyY, 0f), Sex.female, "Ballena_globo_1");
        Put("Whale", wg.belly + new Vector3(-rUp, upY - bellyY + 6f, rUp * 0.3f), Sex.male, "Ballena_globo_2");
        for (int i = 0; i < 3; i++)
            Put("Seal", wg.belly + Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * rDown + Vector3.up * (downY - bellyY), i % 2 == 0 ? Sex.female : Sex.male, $"Foca_globo_{i + 1}");
        Put("Seal", new Vector3(site.x + 6f, 12f, site.y), Sex.female, "Foca_boquilla");
        Put("Walrus", new Vector3(site.x - 8f, 2f, site.y + 4f), Sex.male, "Morsa_boquilla_1");
        Put("Walrus", new Vector3(site.x + 4f, -2f, site.y - 8f), Sex.female, "Morsa_boquilla_2");
        Swarm krill = Swarm.Create<Swarm>(life, "Globo_Krill", wg.belly + Vector3.up * (upY - bellyY - 4f), SwarmKind.Krill, SwarmModels.Species.Krill, 30f, 40f, 4f);
        krill.wanderRadius = rUp;
        Swarm fish = Swarm.Create<Swarm>(life, "Globo_Peces", wg.belly + Vector3.up * (downY - bellyY + 4f), SwarmKind.Fish, FishOf(0), 16f, 24f, 4f);
        fish.wanderRadius = rDown;
        residents.Add(krill.transform); residents.Add(fish.transform);
        wg.residents = residents.ToArray();

        // ── EL PULPO GIGANTE ──
        GameObject pg = new GameObject("Pulpo_Gigante");
        pg.transform.SetParent(root, false);
        pg.transform.position = wg.belly;
        GiantOctopusDirector d = pg.AddComponent<GiantOctopusDirector>();
        d.globe = wg.egg;
        d.globeAcross = wg.Across;
        d.nozzle = wg.nozzleExit;
        d.den = den;
        d.sea = Mark("Mar_Centro", new Vector3(PolarLandscapeBuilder.Lagoon.x, SeaRule.Surface, PolarLandscapeBuilder.Lagoon.z));
        d.seaRadius = PolarLandscapeBuilder.LagoonRadius * 3f;
        d.feeding = Mark("Pulpo_Comedero", new Vector3(GlobeFeeding.x, SeaRule.Surface, GlobeFeeding.z));
        d.trees = trees.Select(t => t.transform).ToArray();
        d.waterY = SeaRule.Surface;

        int pieces = root.GetComponentsInChildren<Transform>(true).Count(t => t.GetComponentInParent<Animal>() == null);
        int all = root.GetComponentsInChildren<Transform>(true).Length;
        Debug.Log($"[Globo] En ({site.x:0}, {site.y:0}), radio {R:0} m, vientre a {bellyY:0} m, cima a {top:0} m (el árbol más alto, {tallest:0} m); {count} capas de agua, " +
                  $"piel de {quads} caras; {residents.Count} habitantes; {pieces} piezas propias ({all} con los cuerpos de los animales); {trees.Length} troncos para el pulpo.");
        return root;
    }

    /// <summary>El sitio de mar abierto más cercano al centro de los árboles donde cabe un globo de radio <paramref name="R"/> (ver la cabecera).</summary>
    static bool GlobeSite(ArbolCampos[] trees, float R, float bellyY, out Vector2 site)
    {
        site = default;
        float bottom = bellyY - R, footClear = GlobeFootRadius + 6f;
        var tall = new List<Vector3>(); var low = new List<Vector3>();   // (x, z, radio) en el plano
        foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
        {
            if (r.gameObject.scene != EditorSceneManager.GetActiveScene()) continue;
            Bounds b = r.bounds;
            if (b.size.x > 400f || b.size.z > 400f) continue;   // el mar, el suelo de nieve: lo grande no estorba
            var o = new Vector3(b.center.x, b.center.z, Mathf.Max(b.extents.x, b.extents.z));
            if (b.max.y > bottom - 5f && r.GetComponentInParent<ArbolCampos>() == null) tall.Add(o);   // (los árboles van aparte, con su alcance)
            if (b.max.y > SeaRule.FloorY && b.min.y < GlobeNeckTopY + 5f) low.Add(o);
        }
        Vector2 centroid = Vector2.zero;
        foreach (ArbolCampos t in trees) centroid += new Vector2(t.transform.position.x, t.transform.position.z);
        if (trees.Length > 0) centroid /= trees.Length;
        var keep = new List<(Vector2 c, float r)>
        {
            (new Vector2(LaunchSiteCenter.x, LaunchSiteCenter.z), GlobeKeepLaunch),
            (new Vector2(EnergyRule.Center.x, EnergyRule.Center.z), GlobeKeepEnergy),
            (new Vector2(NuclearSiteRule.Center.x, NuclearSiteRule.Center.z), NuclearSiteRule.ExclusionRadius),
        };
        float lim = 600f - footClear - 10f;   // el mar del santuario 1 mide 1200 m
        var cands = new List<Vector2>();
        for (float x = -560f; x <= 560f; x += WaterGlobe.Cell)
            for (float z = -560f; z <= 560f; z += WaterGlobe.Cell)
                if (Mathf.Abs(x) <= lim && Mathf.Abs(z) <= lim) cands.Add(new Vector2(x, z));
        foreach (Vector2 c in cands.OrderBy(c => (c - centroid).sqrMagnitude).ThenBy(c => c.x).ThenBy(c => c.y))
        {
            if (keep.Any(k => (c - k.c).magnitude < R + k.r)) continue;
            if (PolarLandscapeBuilder.NaturalIce(c.x, c.y)) continue;
            bool ice = false;
            for (int i = 0; i < 16 && !ice; i++) { Vector2 p = c + new Vector2(Mathf.Cos(i * Mathf.PI / 8f), Mathf.Sin(i * Mathf.PI / 8f)) * footClear; ice = PolarLandscapeBuilder.NaturalIce(p.x, p.y); }
            if (ice) continue;
            bool hit = false;
            for (int i = 0; i < trees.Length && !hit; i++)
            {
                Vector2 a = new Vector2(trees[i].transform.position.x, trees[i].transform.position.z);
                if ((c - a).magnitude < R + trees[i].reach + GlobeClearance) hit = true;
                for (int j = i + 1; j < trees.Length && !hit; j++)   // la línea entre dos árboles: por ahí vuelan las alfombras
                {
                    Vector2 b = new Vector2(trees[j].transform.position.x, trees[j].transform.position.z), ab = b - a;
                    float t = Mathf.Clamp01(Vector2.Dot(c - a, ab) / Mathf.Max(1e-3f, ab.sqrMagnitude));
                    if ((c - (a + ab * t)).magnitude < R + GlobeClearance) hit = true;
                }
            }
            if (hit) continue;
            if (tall.Any(o => (c - new Vector2(o.x, o.y)).magnitude < R + o.z + GlobeClearance)) continue;
            if (low.Any(o => (c - new Vector2(o.x, o.y)).magnitude < footClear + o.z)) continue;
            site = c;
            return true;
        }
        return false;
    }

    /// <summary>Prisma de <paramref name="sides"/> lados, radio 1 y alto 1, centrado (el trigger de una capa, escalado).</summary>
    static Mesh GlobePrism(int sides)
    {
        var v = new List<Vector3>(); var t = new List<int>();
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            v.Add(new Vector3(Mathf.Cos(a), -0.5f, Mathf.Sin(a)));
            v.Add(new Vector3(Mathf.Cos(a), 0.5f, Mathf.Sin(a)));
        }
        for (int i = 0; i < sides; i++)
        {
            int a0 = 2 * i, a1 = a0 + 1, b0 = 2 * ((i + 1) % sides), b1 = b0 + 1;
            t.AddRange(new[] { a0, a1, b1, a0, b1, b0 });
            if (i > 0 && i < sides - 1) { t.AddRange(new[] { 0, b0, a0 }); t.AddRange(new[] { 1, a1, b1 }); }
        }
        Mesh m = new Mesh { name = "Globo_Capa_Prisma" };
        m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    /// <summary>La piel pixelada del globo (CodeShip <c>globeSkin</c>): una cara en cada lado entre una celda de agua y el aire; el pie, abierto
    /// al mar. Coordenadas locales de la raíz (en el eje del globo, a y = 0).</summary>
    static Mesh GlobeSkin(WaterGlobe g, int count, out int quads)
    {
        const float C = WaterGlobe.Cell;
        var cells = new HashSet<long>[count];
        long Key(int i, int j) => ((long)i << 32) ^ (uint)j;
        for (int k = 0; k < count; k++)
        {
            float r = g.RadiusAt(g.LayerY0(k) + WaterGlobe.LayerHeight * 0.5f);
            int n = Mathf.CeilToInt(r / C) + 1;
            cells[k] = new HashSet<long>();
            for (int i = -n; i <= n; i++) for (int j = -n; j <= n; j++) if (WaterGlobe.CellIn(i, j, r)) cells[k].Add(Key(i, j));
        }
        var v = new List<Vector3>(); var t = new List<int>(); var col = new List<Color>();
        Color tint = GlobeSide;   // el color de las caras que se ponen ahora (lados, techos o bajos)
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int s = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); for (int q = 0; q < 4; q++) col.Add(tint); t.AddRange(new[] { s, s + 1, s + 2, s, s + 2, s + 3 }); }
        for (int k = 0; k < count; k++)
        {
            float y0 = g.LayerY0(k), y1 = y0 + WaterGlobe.LayerHeight;
            HashSet<long> L = cells[k], below = k > 0 ? cells[k - 1] : null, above = k + 1 < count ? cells[k + 1] : null;
            foreach (long key in L)
            {
                int i = (int)(key >> 32), j = (int)(uint)(key & 0xffffffff);
                float x0 = i * C - C * 0.5f, x1 = x0 + C, z0 = j * C - C * 0.5f, z1 = z0 + C;
                tint = GlobeSide;
                if (!L.Contains(Key(i + 1, j))) Quad(new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1));
                if (!L.Contains(Key(i - 1, j))) Quad(new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0));
                if (!L.Contains(Key(i, j + 1))) Quad(new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1));
                if (!L.Contains(Key(i, j - 1))) Quad(new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0));
                tint = GlobeTop;
                if (above == null || !above.Contains(key)) Quad(new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0));
                tint = GlobeUnder;
                if (below != null && !below.Contains(key)) Quad(new Vector3(x0, y0, z1), new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1));
            }
        }
        quads = v.Count / 4;
        Mesh m = new Mesh { name = "Globo_Piel", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        m.SetVertices(v); m.SetColors(col); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }

    /// <summary>El color de la piel por tipo de cara (va en los vértices): agua oscura y translúcida (CodeShip 0x14507e: «al ser una masa de
    /// agua natural tan grande quizás debería ser más oscura»), los techos de cada escalón algo más claros y los bajos más oscuros, para que
    /// se lea la forma pixelada sin luces. Alfa por cara: con el sombreador de dos caras, un rayo cruza unas 3–6 caras.</summary>
    static readonly Color GlobeTop = new Color(0.10f, 0.36f, 0.55f, 0.24f), GlobeSide = new Color(0.06f, 0.26f, 0.43f, 0.26f), GlobeUnder = new Color(0.03f, 0.14f, 0.26f, 0.30f);

    /// <summary>EL AGUA DE LA PIEL (ronda en vivo de M12: con URP Simple Lit transparente se veía como una mancha BLANCA opaca desde fuera).
    /// No era el material: es la NIEBLA de la escena (exponencial al cuadrado, densidad 0,008, casi blanca): a 200–400 m, que es desde donde
    /// se ve entero un globo de 280 m, el color de cada cara ya es el de la niebla, y con decenas de caras de dos lados una sobre otra, blanco
    /// opaco. Los sombreadores de URP (Lit, Simple Lit, Unlit) aplican siempre la niebla global, sin interruptor por material; el de sprites
    /// (<c>Sprites/Default</c>: sin luces, sin niebla, mezcla alfa, dos caras, sin escribir profundidad, color por vértice) sí la deja fuera,
    /// y URP lo dibuja (pasada sin LightMode). Así el globo se lee como agua oscura translúcida de lejos, como en CodeShip, y dentro se ve su
    /// pared alrededor. Si ese sombreador faltara, el agua de siempre (<see cref="MakeWaterMaterial"/>).</summary>
    static Material GlobeWaterMaterial()
    {
        Shader s = Shader.Find("Sprites/Default");
        if (s == null)
        {
            Debug.LogWarning("[Globo] Sin el sombreador Sprites/Default: la piel usa el agua de URP (con niebla, de lejos se verá clara).");
            Material w = MakeWaterMaterial("Globo_Agua_MAT", GlobeSide);
            if (w.HasProperty("_Cull")) w.SetFloat("_Cull", 0f);
            return w;
        }
        Material m = new Material(s) { name = "Globo_Agua_MAT", color = Color.white };   // el color va en los vértices de la piel
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return m;
    }
}
