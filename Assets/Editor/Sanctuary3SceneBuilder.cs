using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// EL SANTUARIO 3 (EL AÉREO) COMO MONTAÑA HUECA, escena propia (PB-171 lote M9; docs/areas/santuario3.md; datos en <see cref="Sanctuary3Rule"/>).
/// Se construye POR PARTES (W5, W13: el Blockout completo reinició una vez el PC de 16 GB): un menú por parte, cada una idempotente
/// (borra su raíz y la rehace), con su línea <c>[S3]</c> de objetos, mallas y vértices. Todo de cubos, mallas juntadas por color,
/// materiales opacos y mates (<see cref="CheapMaterials"/>), sin sombras. Abre la escena <c>Santuario_3</c> si no lo está (la crea si
/// no existe y la añade a Build Settings), la guarda y la cierra si la abrió.
///  1. Montaña y compuertas (fuera): pirámide escalonada de 520 × 335 m, maciza; tres compuertas a ras del suelo en su portal; helipuerto.
///  2. Islas de fuera: entrenamiento con helipuerto, lanzadera, parque energético, glaciar, muelle aéreo, plataforma de tripulación.
///  3. Nave (<c>.Nave.cs</c>): muros con paneles de la ISS, murales de 7 culturas, greca, lago claro, isla central, túneles y muelles.
///  4. Cielo (<c>.Cielo.cs</c>): la Vía Láctea continua de la greca al vértice, un sistema por cara y Sagitario A* en la punta.
///  5. Árboles colosales (<c>.Arboles.cs</c>): siete glicinias de bloques girados, ramas a 8 m del techo, con su estación en una raíz.
///  6. Pisos de los muros (<c>.Pisos.cs</c>): copia los pisos de los edificios-árbol de la SampleScene ABIERTA y los pone en los muros.
/// La prueba es el grupo 167 (<c>MontanaHuecaTest</c>).
/// </summary>
public static partial class Sanctuary3SceneBuilder
{
    public const string ScenePath = "Assets/Scenes/" + Sanctuary3Rule.Scene + ".unity";
    const string Menu = "Tools/Cold Sanctuary/Santuario 3/";

    [MenuItem(Menu + "1 Montaña y compuertas (fuera)")] public static void BuildMountainMenu() => RunPart(Sanctuary3Rule.PartMountain, BuildMountain);
    [MenuItem(Menu + "2 Islas de fuera")] public static void BuildIslandsMenu() => RunPart(Sanctuary3Rule.PartIslands, BuildIslands);
    [MenuItem(Menu + "3 Nave: muros, murales, lago, isla, túneles y muelles")] public static void BuildNaveMenu() => RunPart(Sanctuary3Rule.PartNave, BuildNave);
    [MenuItem(Menu + "4 Cielo: Vía Láctea, sistemas y Sagitario A*")] public static void BuildSkyMenu() => RunPart(Sanctuary3Rule.PartSky, BuildSky);
    [MenuItem(Menu + "5 Árboles colosales (glicinias)")] public static void BuildTreesMenu() => RunPart(Sanctuary3Rule.PartTrees, BuildTrees);
    [MenuItem(Menu + "6 Pisos de los muros (copia los de la SampleScene abierta)")] public static void BuildFloorsMenu() => RunPart(Sanctuary3Rule.PartFloors, BuildFloors);

    /// <summary>Las seis partes, una tras otra, liberando memoria entre ellas. La 6 solo si la SampleScene está abierta.</summary>
    [MenuItem(Menu + "Todo, por partes (1 a 6)")]
    public static void BuildAllMenu()
    {
        BuildMountainMenu(); Free();
        BuildIslandsMenu(); Free();
        BuildNaveMenu(); Free();
        BuildSkyMenu(); Free();
        BuildTreesMenu(); Free();
        BuildFloorsMenu(); Free();
        Debug.Log("[S3] Todo hecho por partes. La prueba es el grupo 167 (MontanaHuecaTest).");
    }

    static void Free() { EditorUtility.UnloadUnusedAssetsImmediate(); System.GC.Collect(); }

    // ── LA ESCENA ─────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Abre (o crea) la escena del santuario 3, rehace la parte <paramref name="part"/> bajo su raíz, la guarda y la cierra si la abrió.</summary>
    static void RunPart(string part, System.Action<Transform> build)
    {
        Scene prev = SceneManager.GetActiveScene();
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = scene.IsValid() && scene.isLoaded;
        if (!wasOpen)
        {
            if (System.IO.File.Exists(ScenePath)) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            else
            {
                scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }
        }
        SceneManager.SetActiveScene(scene);
        try
        {
            Transform site = SiteRoot(scene);
            for (int n = 0; n < 4; n++) { Transform old = site.Find(part); if (old == null) break; Object.DestroyImmediate(old.gameObject); }
            Transform root = new GameObject(part).transform;
            root.SetParent(site, false);
            build(root);
            int objects = root.GetComponentsInChildren<Transform>(true).Length;
            int drawn = root.GetComponentsInChildren<MeshRenderer>(true).Length;
            long verts = root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null).Sum(f => (long)f.sharedMesh.vertexCount);
            int budget = Sanctuary3Rule.Budget(part);
            string msg = $"[S3] {part}: {objects} objetos (presupuesto {budget}), {drawn} con malla, {verts / 1000f:0.0} k vértices.";
            if (objects > budget) Debug.LogWarning(msg + " PASA DEL PRESUPUESTO."); else Debug.Log(msg);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();
        }
        finally
        {
            if (prev.IsValid() && prev != scene) SceneManager.SetActiveScene(prev);
            if (!wasOpen && prev.IsValid() && prev != scene) EditorSceneManager.CloseScene(scene, true);
        }
    }

    static Transform SiteRoot(Scene scene)
    {
        GameObject go = scene.GetRootGameObjects().FirstOrDefault(g => g.name == Sanctuary3Rule.RootName);
        if (go == null) go = new GameObject(Sanctuary3Rule.RootName);
        if (go.GetComponent<Sanctuary3Site>() == null) go.AddComponent<Sanctuary3Site>();
        return go.transform;
    }

    static void AddToBuildSettings()
    {
        var bs = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (bs.Exists(s => s.path == ScenePath)) return;
        bs.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = bs.ToArray();
    }

    // ── MALLAS JUNTADAS: cada parte acumula cubos por color y emite UNA malla por color ───────────────────────────────

    /// <summary>Cubos (cajas giradas) por color; <see cref="Emit"/> hace un objeto con malla por color (opaco y mate, sin sombras).</summary>
    internal class Batch
    {
        class Buf { public readonly List<Vector3> v = new List<Vector3>(); public readonly List<Vector3> n = new List<Vector3>(); public readonly List<Vector2> uv = new List<Vector2>(); public readonly List<int> t = new List<int>(); }
        readonly Dictionary<Color, Buf> _by = new Dictionary<Color, Buf>();
        public int Boxes { get; private set; }

        Buf Of(Color c) { if (!_by.TryGetValue(c, out Buf b)) _by[c] = b = new Buf(); return b; }

        static readonly Vector3[] Normals = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };

        /// <summary>Una caja de centro <paramref name="c"/>, tamaño <paramref name="s"/> y giro <paramref name="q"/> (en el marco de la raíz).</summary>
        public void Box(Vector3 c, Vector3 s, Quaternion q, Color col)
        {
            Buf b = Of(col); Boxes++;
            Vector3 h = s * 0.5f;
            foreach (Vector3 nrm in Normals)
            {
                Vector3 a = nrm.x != 0f ? Vector3.up : Vector3.right, bb = Vector3.Cross(nrm, a);
                Vector3 fc = Vector3.Scale(nrm, h);
                Vector3 ea = Vector3.Scale(a, h), eb = Vector3.Scale(bb, h);
                int i0 = b.v.Count;
                b.v.Add(c + q * (fc - ea - eb)); b.v.Add(c + q * (fc + ea - eb)); b.v.Add(c + q * (fc + ea + eb)); b.v.Add(c + q * (fc - ea + eb));
                Vector3 wn = q * nrm; for (int k = 0; k < 4; k++) b.n.Add(wn);
                b.uv.Add(new Vector2(0, 0)); b.uv.Add(new Vector2(1, 0)); b.uv.Add(new Vector2(1, 1)); b.uv.Add(new Vector2(0, 1));
                // a × (n × a) = n: (v1 − v0) × (v2 − v0) apunta fuera, que en Unity es la cara de delante.
                b.t.Add(i0); b.t.Add(i0 + 1); b.t.Add(i0 + 2); b.t.Add(i0); b.t.Add(i0 + 2); b.t.Add(i0 + 3);
            }
        }
        public void Box(Vector3 c, Vector3 s, Color col) => Box(c, s, Quaternion.identity, col);

        /// <summary>Una caja entre dos puntos (un tramo de rama): de grosor <paramref name="w"/>, girada <paramref name="roll"/>° sobre su eje.</summary>
        public void Segment(Vector3 a, Vector3 b, float w, float roll, Color col)
        {
            if (SegmentBox(a, b, w, roll, out Vector3 c, out Vector3 s, out Quaternion q)) Box(c, s, q, col);
        }

        /// <summary>La caja de un tramo: centro, tamaño y giro (false si el tramo no tiene largo).</summary>
        public static bool SegmentBox(Vector3 a, Vector3 b, float w, float roll, out Vector3 c, out Vector3 s, out Quaternion q)
        {
            Vector3 d = b - a; float len = d.magnitude;
            c = (a + b) * 0.5f; s = new Vector3(w, w, len + w * 0.35f);
            q = len < 0.01f ? Quaternion.identity : Quaternion.LookRotation(d / len, Mathf.Abs(Vector3.Dot(d / len, Vector3.up)) > 0.98f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0f, 0f, roll);
            return len >= 0.01f;
        }

        /// <summary>Un prisma de <paramref name="sides"/> lados (isla, helipuerto) de radio <paramref name="r"/>, de <paramref name="y0"/> a <paramref name="y1"/>.</summary>
        public void Prism(Vector3 center, float r, float y0, float y1, int sides, Color col)
        {
            Buf b = Of(col); Boxes++;
            int i0 = b.v.Count;
            // tapa de arriba (abanico) y de abajo
            b.v.Add(new Vector3(center.x, y1, center.z)); b.n.Add(Vector3.up); b.uv.Add(new Vector2(0.5f, 0.5f));
            for (int k = 0; k <= sides; k++) { float a = k * Mathf.PI * 2f / sides; b.v.Add(new Vector3(center.x + Mathf.Cos(a) * r, y1, center.z + Mathf.Sin(a) * r)); b.n.Add(Vector3.up); b.uv.Add(Vector2.zero); }
            for (int k = 0; k < sides; k++) { b.t.Add(i0); b.t.Add(i0 + k + 2); b.t.Add(i0 + k + 1); }
            int s0 = b.v.Count;
            for (int k = 0; k <= sides; k++)
            {
                float a = k * Mathf.PI * 2f / sides; Vector3 n = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                b.v.Add(new Vector3(center.x, y1, center.z) + n * r); b.n.Add(n); b.uv.Add(Vector2.zero);
                b.v.Add(new Vector3(center.x, y0, center.z) + n * r); b.n.Add(n); b.uv.Add(Vector2.zero);
            }
            for (int k = 0; k < sides; k++) { int a = s0 + k * 2; b.t.Add(a); b.t.Add(a + 2); b.t.Add(a + 1); b.t.Add(a + 1); b.t.Add(a + 2); b.t.Add(a + 3); }
        }

        /// <summary>Emite una malla por color bajo <paramref name="parent"/>. <paramref name="solid"/>: cada una con su MeshCollider (estático).</summary>
        public List<GameObject> Emit(Transform parent, string name, bool solid = false)
        {
            var made = new List<GameObject>();
            foreach (var kv in _by)
            {
                if (kv.Value.v.Count == 0) continue;
                var mesh = new Mesh { name = $"{name}_{ColorUtility.ToHtmlStringRGB(kv.Key)}", indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(kv.Value.v); mesh.SetNormals(kv.Value.n); mesh.SetUVs(0, kv.Value.uv); mesh.SetTriangles(kv.Value.t, 0);
                mesh.RecalculateBounds();
                GameObject g = new GameObject(_by.Count == 1 ? name : $"{name}_{ColorUtility.ToHtmlStringRGB(kv.Key)}");
                g.transform.SetParent(parent, false);
                g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);   // los vértices van en coordenadas del mundo
                g.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer mr = g.AddComponent<MeshRenderer>();
                mr.sharedMaterial = CheapMaterials.Opaque(kv.Key, "S3");
                mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
                if (solid) g.AddComponent<MeshCollider>().sharedMesh = mesh;
                g.isStatic = true;
                made.Add(g);
            }
            _by.Clear();
            return made;
        }
    }

    /// <summary>Un sólido invisible (caja) para andar o chocar.</summary>
    static BoxCollider Solid(Transform parent, string name, Vector3 center, Vector3 size)
    {
        GameObject g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.position = center;
        BoxCollider bc = g.AddComponent<BoxCollider>(); bc.size = size; g.isStatic = true;
        return bc;
    }

    static Transform Mark(Transform parent, string name, Vector3 world)
    {
        Transform t = new GameObject(name).transform; t.SetParent(parent, false); t.position = world; return t;
    }

    // Colores (opacos; los del santuario 1 donde ya existen).
    static readonly Color Rock = new Color(0.46f, 0.42f, 0.38f), Snow = new Color(0.93f, 0.95f, 0.97f), Earth = new Color(0.42f, 0.34f, 0.26f),
        Concrete = new Color(0.62f, 0.61f, 0.58f), Steel = new Color(0.36f, 0.39f, 0.44f), Orange = new Color(0.95f, 0.5f, 0.1f),
        Sea = new Color(0.08f, 0.2f, 0.32f), Pad = new Color(0.25f, 0.27f, 0.3f), PadMark = new Color(0.95f, 0.95f, 0.92f),
        Ground = new Color(0.55f, 0.5f, 0.42f), Ice = new Color(0.78f, 0.88f, 0.95f), IceDeep = new Color(0.45f, 0.62f, 0.78f),
        White = new Color(0.94f, 0.94f, 0.92f), Panel = new Color(0.16f, 0.22f, 0.36f), Grass = new Color(0.36f, 0.55f, 0.28f);

    // ── 1. MONTAÑA Y COMPUERTAS ──────────────────────────────────────────────────────────────────────────────────

    static void BuildMountain(Transform root)
    {
        Vector3 o = Sanctuary3Rule.Outside;
        var b = new Batch();
        // El mar alrededor y la isla de las alturas (su suelo a ras: y = 0).
        b.Box(o + new Vector3(0f, Sanctuary3Rule.SeaY - 0.5f, 0f), new Vector3(4200f, 1f, 3200f), Sea);
        b.Emit(root, "Mar");
        b.Box(o + new Vector3(0f, -10f, 0f), new Vector3(Sanctuary3Rule.HeightsX, 20f, Sanctuary3Rule.HeightsZ), Ground);
        b.Emit(root, "Isla_de_las_alturas", solid: true);

        // LA PIRÁMIDE: capas de 8 m que se estrechan (maciza: sin cuevas ni túneles a la vista); nieve en lo alto.
        int layers = Mathf.CeilToInt(Sanctuary3Rule.PyramidHeight / Sanctuary3Rule.PyramidStep);
        for (int i = 0; i < layers; i++)
        {
            float y0 = i * Sanctuary3Rule.PyramidStep, y1 = Mathf.Min(Sanctuary3Rule.PyramidHeight, y0 + Sanctuary3Rule.PyramidStep);
            float half = Mathf.Max(2f, Sanctuary3Rule.PyramidHalfAt(y0));
            b.Box(o + new Vector3(0f, (y0 + y1) * 0.5f, 0f), new Vector3(half * 2f, y1 - y0, half * 2f), y0 >= 200f ? Snow : Rock);
        }
        b.Emit(root, "Piramide", solid: true);

        // LAS COMPUERTAS (E14): en la cara sur, a ras del suelo, en su portal de hormigón (3 m más ancho a cada lado y más alto que el paso,
        // 12 m de grueso) con la tierra amontonada detrás hasta la ladera. Fuera, el botón naranja «Entrar».
        float W = Sanctuary3Rule.GateW, H = Sanctuary3Rule.GateH, T = Sanctuary3Rule.PortalThick, M = Sanctuary3Rule.PortalMargin, face = -Sanctuary3Rule.PyramidBase * 0.5f;
        for (int i = 0; i < Sanctuary3Rule.GateX.Length; i++)
        {
            float x = Sanctuary3Rule.GateX[i];
            Vector3 c = o + new Vector3(x, 0f, face - T * 0.5f);
            b.Box(c + new Vector3(-(W + M) * 0.5f, (H + M) * 0.5f, 0f), new Vector3(M, H + M, T), Concrete);
            b.Box(c + new Vector3((W + M) * 0.5f, (H + M) * 0.5f, 0f), new Vector3(M, H + M, T), Concrete);
            b.Box(c + new Vector3(0f, H + M * 0.5f, 0f), new Vector3(W, M, T), Concrete);
            // Tierra amontonada sobre el portal, hasta la ladera (cae 1:1 a los lados).
            for (int k = 0; k < 3; k++)
            {
                float hk = H + M + 6f * (k + 1), wk = W + 2f * M + 2f * (H + M + 6f * (k + 1));
                b.Box(o + new Vector3(x, hk * 0.5f, face + 4f + k * 4f), new Vector3(wk * 0.6f, hk, 10f), Earth);
            }
        }
        b.Emit(root, "Portales", solid: true);

        for (int i = 0; i < Sanctuary3Rule.GateX.Length; i++)
        {
            float x = Sanctuary3Rule.GateX[i];
            Transform gate = new GameObject($"Compuerta_{Sanctuary3Rule.GateIds[i]}_fuera").transform; gate.SetParent(root, false);
            gate.position = o + new Vector3(x, 0f, face - T + 1.5f);
            var gb = new Batch();
            gb.Box(gate.position + new Vector3(0f, H * 0.5f, 0f), new Vector3(W, H, 1f), Steel);
            gb.Box(gate.position + new Vector3(W * 0.5f + M + 1.5f, 1.2f, -T + 1f), new Vector3(1.2f, 2.4f, 1.2f), Orange);   // botón «Entrar»
            gb.Emit(gate, "Hoja", solid: true);
            BoxCollider trig = gate.gameObject.AddComponent<BoxCollider>(); trig.isTrigger = true;
            trig.center = new Vector3(0f, 2f, -5f); trig.size = new Vector3(W, 4f, 8f);
            Sanctuary3Gate sg = gate.gameObject.AddComponent<Sanctuary3Gate>();
            sg.id = Sanctuary3Rule.GateIds[i]; sg.inside = false; sg.target = Sanctuary3Rule.TunnelStart(i); sg.targetYaw = 0f;
            WorldLabel wl = gate.gameObject.AddComponent<WorldLabel>(); wl.text = $"Compuerta {sg.id} · Entrar"; wl.height = H + 2f;
        }

        // EL HELIPUERTO DEL CAMPUS, en la explanada de la compuerta sur (despejada: ni piedras ni hierba en 28 m).
        Helipad(b, Sanctuary3Rule.Helipad, 0.05f);
        b.Emit(root, "Helipuerto");
        Mark(root, "Llegada_helipuerto", Sanctuary3Rule.Helipad + Vector3.up * 0.3f);
    }

    static void Helipad(Batch b, Vector3 c, float y)
    {
        b.Prism(c, Sanctuary3Rule.HelipadRadius, c.y, c.y + 0.3f + y, 12, Pad);
        float top = c.y + 0.32f + y;
        b.Box(new Vector3(c.x - 3f, top, c.z), new Vector3(1.2f, 0.06f, 9f), PadMark);
        b.Box(new Vector3(c.x + 3f, top, c.z), new Vector3(1.2f, 0.06f, 9f), PadMark);
        b.Box(new Vector3(c.x, top, c.z), new Vector3(6f, 0.06f, 1.2f), PadMark);
    }

    // ── 2. ISLAS DE FUERA ────────────────────────────────────────────────────────────────────────────────────────

    static void BuildIslands(Transform root)
    {
        foreach (Sanctuary3Rule.Island isl in Sanctuary3Rule.Islands)
        {
            Transform t = new GameObject($"Isla_{isl.id}").transform; t.SetParent(root, false); t.position = isl.Center;
            WorldLabel wl = t.gameObject.AddComponent<WorldLabel>(); wl.text = isl.name; wl.height = 30f;
            var b = new Batch(); Vector3 c = isl.Center;
            bool ice = isl.id == "glaciar";
            b.Box(c + new Vector3(0f, -6f, 0f), new Vector3(isl.size.x, 12f, isl.size.y), ice ? Ice : Ground);
            b.Emit(t, "Suelo", solid: true);
            switch (isl.id)
            {
                case "entrenamiento":   // campus: helipuerto y dos hangares
                    Helipad(b, c + new Vector3(-80f, 0f, 0f), 0f);
                    b.Box(c + new Vector3(50f, 9f, -40f), new Vector3(70f, 18f, 40f), White);
                    b.Box(c + new Vector3(50f, 7f, 40f), new Vector3(60f, 14f, 36f), Concrete);
                    Mark(t, "Helipuerto_entrenamiento", c + new Vector3(-80f, 0.3f, 0f));
                    break;
                case "lanzadera":   // torre de servicio y cohete (Falcon 9: 70 m)
                    b.Box(c, new Vector3(60f, 1f, 60f), Concrete);
                    b.Box(c + new Vector3(-12f, 55f, 0f), new Vector3(10f, 110f, 10f), Steel);
                    b.Box(c + new Vector3(0f, 35.5f, 0f), new Vector3(3.7f, 70f, 3.7f), White);
                    break;
                case "parque":   // turbinas y filas de placas
                    for (int k = 0; k < 6; k++)
                    {
                        Vector3 p = c + new Vector3(-120f + k * 48f, 0f, 60f);
                        b.Box(p + new Vector3(0f, 40f, 0f), new Vector3(3f, 80f, 3f), White);
                        for (int bl = 0; bl < 3; bl++) b.Box(p + new Vector3(0f, 80f, -2.5f), new Vector3(1.6f, 40f, 0.5f), Quaternion.Euler(0f, 0f, bl * 120f) * Quaternion.Euler(0f, 0f, 0f), White);
                    }
                    for (int k = 0; k < 6; k++) b.Box(c + new Vector3(-110f + k * 44f, 1.5f, -50f), new Vector3(34f, 0.4f, 60f), Quaternion.Euler(25f, 0f, 0f), Panel);
                    break;
                case "glaciar":   // hielo en capas con grietas
                    b.Box(c + new Vector3(0f, 10f, 0f), new Vector3(isl.size.x * 0.8f, 20f, isl.size.y * 0.8f), Ice);
                    b.Box(c + new Vector3(30f, 28f, -10f), new Vector3(isl.size.x * 0.5f, 16f, isl.size.y * 0.5f), Ice);
                    for (int k = 0; k < 5; k++) b.Box(c + new Vector3(-120f + k * 60f, 20.1f, 0f), new Vector3(2f, 0.4f, isl.size.y * 0.7f), Quaternion.Euler(0f, 20f, 0f), IceDeep);
                    break;
                case "muelle":
                    b.Box(c + new Vector3(0f, 1f, 0f), new Vector3(isl.size.x, 2f, isl.size.y), Concrete);
                    break;
                case "tripulacion":
                    b.Box(c + new Vector3(0f, 1f, 0f), new Vector3(40f, 2f, 40f), Concrete);
                    b.Box(c + new Vector3(0f, 30f, 0f), new Vector3(8f, 60f, 8f), Steel);
                    break;
            }
            b.Emit(t, "Piezas", solid: true);
        }
    }
}
