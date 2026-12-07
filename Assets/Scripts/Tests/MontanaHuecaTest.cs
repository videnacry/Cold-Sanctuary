using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// PRUEBA DEL SANTUARIO 3 COMO MONTAÑA HUECA (grupo 167; PB-171 lote M9, docs/areas/santuario3.md; CodeShip santuario3-estructura.md §1–§4).
/// Con la escena <c>Santuario_3</c> construida (menú «Tools/Cold Sanctuary/Santuario 3/…», por partes) y en Build Settings; si no está cargada,
/// la carga encima (aditiva) y la descarga al acabar. En Play:
/// 1. Las seis partes existen, cada una dentro de su presupuesto de objetos (W5, W13); sin sombras; un solo material transparente (el lago).
/// 2. FUERA: la pirámide mide 520 × 335 m y es maciza; tres compuertas a ras del suelo en la cara sur con el helipuerto en la explanada.
/// 3. COMPUERTAS → TÚNELES → MUELLES: «Entrar» deja dentro de su túnel; el túnel (48 m) se anda hasta su muelle con estación de alfombras;
///    «Salir» devuelve delante de su compuerta de fuera.
/// 4. ISLAS de fuera: entrenamiento con helipuerto, lanzadera, parque energético y glaciar (más el muelle aéreo y la tripulación), en el mar.
/// 5. NAVE: 1280 m, muros hasta 200 m, vértice a 1025 m; murales: 7 culturas, las 49 escenas en registros que quedan, ninguno tapado por un piso.
/// 6. CIELO: cubre de la greca (172 m) al vértice; Sagitario A* en la punta; un sistema por cara.
/// 7. ÁRBOLES: siete glicinias, la rama más alta a 8 m del techo, fuera del centro libre (45 m) y de la isla, copa sobre el camino de alfombras.
/// 8. PISOS (si se copiaron): contra su muro, molinete, 2 m entre pisos, cada uno con su estación de alfombras.
/// </summary>
public class MontanaHuecaTest : MonoBehaviour, ITestUnit
{
    public int Group => 167;
    public bool ParallelSafe => false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        ColdSanctuary.TestRunner tr = FindAnyObjectByType<ColdSanctuary.TestRunner>();
        if (tr != null && tr.GetComponentInChildren<MontanaHuecaTest>() == null) tr.gameObject.AddComponent<MontanaHuecaTest>();
    }

    public IEnumerator Run()
    {
        TestProbe.Begin("Santuario 3, montaña hueca (M9): montaña, compuertas, túneles, islas, nave, cielo, glicinias y pisos de los muros");
        bool loadedHere = false;
        if (Sanctuary3Site.Instance == null && Application.CanStreamedLevelBeLoaded(Sanctuary3Rule.Scene))
        {
            AsyncOperation op = SceneManager.LoadSceneAsync(Sanctuary3Rule.Scene, LoadSceneMode.Additive);
            float t0 = Time.realtimeSinceStartup;
            while (op != null && !op.isDone && Time.realtimeSinceStartup - t0 < 60f) yield return null;   // tope: 60 s
            yield return null;
            loadedHere = true;
        }
        Sanctuary3Site site = Sanctuary3Site.Instance;
        if (!TestProbe.NotNull("hay escena del santuario 3 (si no: Tools/Cold Sanctuary/Santuario 3/Todo, por partes)", site)) { TestProbe.End(); yield break; }
        Physics.SyncTransforms();

        // ── 1. PARTES, PRESUPUESTO, SOMBRAS, OPACOS ──
        foreach (string part in Sanctuary3Rule.Parts)
        {
            Transform p = site.Part(part);
            if (part == Sanctuary3Rule.PartFloors && p == null) { TestProbe.Check("parte de los pisos: sin construir (hace falta la SampleScene abierta al pulsar «6»)", true); continue; }
            if (!TestProbe.NotNull($"la parte {part} está construida", p)) continue;
            int n = p.GetComponentsInChildren<Transform>(true).Length;
            TestProbe.Check($"{part}: dentro de su presupuesto de objetos", n <= Sanctuary3Rule.Budget(part), $"{n} de {Sanctuary3Rule.Budget(part)}");
        }
        MeshRenderer[] all = site.GetComponentsInChildren<MeshRenderer>(true);
        int shadows = all.Count(r => r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off && r.GetComponentInParent<FlyingCarpet>() == null && r.GetComponentInParent<CarpetPad>() == null);
        TestProbe.Check("sin sombras en lo construido (piezas juntadas)", shadows == 0, $"{shadows} con sombra");
        int transparent = all.Where(r => r.sharedMaterial != null && r.GetComponentInParent<FlyingCarpet>() == null && r.GetComponentInParent<CarpetPad>() == null)
            .Count(r => r.sharedMaterial.renderQueue >= (int)UnityEngine.Rendering.RenderQueue.Transparent);
        TestProbe.Check("materiales opacos: solo el agua del lago es transparente", transparent <= 1, $"{transparent} transparentes");

        // ── 2. LA MONTAÑA ──
        Transform mountain = site.Part(Sanctuary3Rule.PartMountain);
        Renderer pyr = mountain != null ? mountain.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("Piramide")).OrderByDescending(r => r.bounds.size.x).FirstOrDefault() : null;
        if (TestProbe.NotNull("la pirámide", pyr))
        {
            Bounds pb = mountain.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("Piramide")).Aggregate(pyr.bounds, (acc, r) => { acc.Encapsulate(r.bounds); return acc; });
            TestProbe.Near("la base mide 520 m (este-oeste)", pb.size.x, Sanctuary3Rule.PyramidBase, 1f);
            TestProbe.Near("y 520 m (norte-sur)", pb.size.z, Sanctuary3Rule.PyramidBase, 1f);
            TestProbe.Near("la altura, 335 m", pb.size.y, Sanctuary3Rule.PyramidHeight, 1f);
            TestProbe.Near("se apoya a ras del suelo", pb.min.y, Sanctuary3Rule.Outside.y, 0.5f);
        }
        Sanctuary3Gate[] gates = site.GetComponentsInChildren<Sanctuary3Gate>(true);
        Sanctuary3Gate[] outer = gates.Where(g => !g.inside).ToArray(), inner = gates.Where(g => g.inside).ToArray();
        TestProbe.Check("tres compuertas fuera y tres dentro", outer.Length == 3 && inner.Length == 3, $"{outer.Length} fuera, {inner.Length} dentro");
        foreach (Sanctuary3Gate g in outer)
        {
            Vector3 p = g.transform.position;
            TestProbe.Check($"compuerta {g.id}: a ras del suelo (no en el aire)", Mathf.Abs(p.y - Sanctuary3Rule.Outside.y) < 0.5f, $"y {p.y - Sanctuary3Rule.Outside.y:0.0}");
            TestProbe.Check($"compuerta {g.id}: en la cara sur, en su portal", p.z < Sanctuary3Rule.Outside.z - Sanctuary3Rule.PyramidBase * 0.5f && p.z > Sanctuary3Rule.Outside.z - Sanctuary3Rule.PyramidBase * 0.5f - Sanctuary3Rule.PortalThick - 1f);
            bool ground = Physics.Raycast(g.transform.position + new Vector3(0f, 5f, -12f), Vector3.down, out RaycastHit hit, 20f, ~0, QueryTriggerInteraction.Ignore);
            TestProbe.Check($"compuerta {g.id}: delante, suelo andable a la altura del umbral", ground && Mathf.Abs(hit.point.y - Sanctuary3Rule.Outside.y) < 0.6f, ground ? $"{hit.point.y - Sanctuary3Rule.Outside.y:0.0} m" : "sin suelo");
        }
        Transform heli = mountain != null ? mountain.Find("Llegada_helipuerto") : null;
        TestProbe.Check("el helipuerto del campus en la explanada de la compuerta sur", heli != null && Vector3.Distance(heli.position, Sanctuary3Rule.Helipad) < 1f && Physics.Raycast(heli.position + Vector3.up * 3f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore));

        // ── 3. COMPUERTAS → TÚNELES → MUELLES ──
        Transform nave = site.Part(Sanctuary3Rule.PartNave);
        for (int i = 0; i < Sanctuary3Rule.GateIds.Length; i++)
        {
            string id = Sanctuary3Rule.GateIds[i];
            Sanctuary3Gate gOut = outer.FirstOrDefault(g => g.id == id), gIn = inner.FirstOrDefault(g => g.id == id);
            Transform tunnel = nave != null ? nave.Find($"Tunel_{id}") : null, dock = nave != null ? nave.Find($"Muelle_{id}") : null;
            if (!TestProbe.Check($"compuerta {id}: fuera, dentro, túnel y muelle", gOut != null && gIn != null && tunnel != null && dock != null)) continue;
            BoxCollider vol = tunnel.GetComponents<BoxCollider>().FirstOrDefault(c => c.isTrigger);
            TestProbe.Check($"«Entrar» por la {id} deja dentro de su túnel", vol != null && vol.bounds.Contains(gOut.target + Vector3.up * 1f));
            TestProbe.Near($"el túnel {id} mide 48 m", vol != null ? vol.bounds.size.z : 0f, Sanctuary3Rule.TunnelLength, 0.5f);
            // Se anda del pie del túnel al muelle: suelo a la altura del muelle en todo el camino.
            Vector3 a = gOut.target, b = Sanctuary3Rule.DockCenter(i);
            int holes = 0;
            for (float s = 0f; s <= 1f; s += 1f / 60f)
            {
                Vector3 q = Vector3.Lerp(a, b, s);
                if (!Physics.Raycast(new Vector3(q.x, Sanctuary3Rule.Nave.y + Sanctuary3Rule.DockY + 3f, q.z), Vector3.down, out RaycastHit h, 6f, ~0, QueryTriggerInteraction.Ignore)
                    || Mathf.Abs(h.point.y - (Sanctuary3Rule.Nave.y + Sanctuary3Rule.DockY)) > 0.3f) holes++;
            }
            TestProbe.Check($"del túnel {id} se llega andando a su muelle (sin huecos ni escalones)", holes == 0, $"{holes} puntos sin suelo");
            bool openWall = !Physics.Raycast(Sanctuary3Rule.Nave + new Vector3(Sanctuary3Rule.GateX[i], Sanctuary3Rule.DockY + 2f, -Sanctuary3Rule.InnerHalf - 10f), Vector3.forward, 20f, ~0, QueryTriggerInteraction.Ignore);
            TestProbe.Check($"el muro sur está abierto en la boca del túnel {id}", openWall);
            TestProbe.Check($"el muelle {id} tiene su estación de alfombras", dock.GetComponentInChildren<CarpetPad>(true) != null);
            TestProbe.Check($"«Salir» por la {id} devuelve delante de su compuerta de fuera", Vector3.Distance(gIn.target, Sanctuary3Rule.GateOutsideArrival(i)) < 0.5f && gIn.target.z < gOut.transform.position.z);
            GameObject dummy = new GameObject("Prueba_compuerta");
            dummy.transform.position = gOut.transform.position;
            gOut.Send(dummy.transform);
            TestProbe.Check($"pasar la {id}: quien entra aparece en el túnel", vol != null && vol.bounds.Contains(dummy.transform.position + Vector3.up));
            Destroy(dummy);
        }

        // ── 4. ISLAS ──
        Transform islands = site.Part(Sanctuary3Rule.PartIslands);
        foreach (string req in Sanctuary3Rule.RequiredIslands)
        {
            Transform isl = islands != null ? islands.Find($"Isla_{req}") : null;
            if (!TestProbe.NotNull($"la isla de fuera «{req}»", isl)) continue;
            Vector3 d = isl.position - Sanctuary3Rule.Outside;
            TestProbe.Check($"«{req}» en el mar, fuera de la isla de las alturas", Mathf.Abs(d.x) > Sanctuary3Rule.HeightsX * 0.5f || Mathf.Abs(d.z) > Sanctuary3Rule.HeightsZ * 0.5f);
        }
        Transform train = islands != null ? islands.Find("Isla_entrenamiento/Helipuerto_entrenamiento") : null;
        TestProbe.Check("la isla de entrenamiento tiene su helipuerto", train != null && Physics.Raycast(train.position + Vector3.up * 3f, Vector3.down, 6f, ~0, QueryTriggerInteraction.Ignore));

        // ── 5. NAVE Y MURALES ──
        if (nave != null)
        {
            Bounds wb = nave.GetComponentsInChildren<Renderer>(true).Where(r => r.name.StartsWith("Muros")).Select(r => r.bounds).DefaultIfEmpty().Aggregate((x, y) => { x.Encapsulate(y); return x; });
            TestProbe.Near("la nave mide 1280 m por dentro (muros incluidos, 8 m)", wb.size.x, 2f * Sanctuary3Rule.InnerHalf + 8f, 1f);
            TestProbe.Near("los muros suben a 200 m", wb.max.y - Sanctuary3Rule.Nave.y, Sanctuary3Rule.WallTop, 0.5f);
            TestProbe.Near("excavada 40 m bajo el lago", wb.min.y - Sanctuary3Rule.Nave.y, Sanctuary3Rule.BottomY, 0.5f);
            Transform apex = nave.Find("Vertice");
            TestProbe.Check("el techo acaba en punta a 1025 m (caras a ~52°)", apex != null && Mathf.Abs(apex.position.y - Sanctuary3Rule.Apex.y) < 0.5f
                && Mathf.Abs(Mathf.Atan2(Sanctuary3Rule.ApexY - Sanctuary3Rule.WallTop, Sanctuary3Rule.InnerHalf) * Mathf.Rad2Deg - 52f) < 1.5f);
            Transform murals = nave.Find("Murales");
            int regs = murals != null ? murals.childCount : 0;
            TestProbe.Check("48 registros de murales (4 por muro, 3 registros cada uno)", regs == Sanctuary3Rule.RegisterCount, $"{regs}");
            int cultures = murals != null ? Sanctuary3Rule.Cultures.Count(c => murals.Cast<Transform>().Any(t => t.gameObject.activeSelf && t.name.EndsWith("_" + c))) : 0;
            TestProbe.Check("las 7 culturas en los muros", cultures == Sanctuary3Rule.Cultures.Length, $"{cultures}");
            string allText = string.Join(" | ", (site.registerScenes ?? new string[0]).Where((s, i) => site.registerKept != null && i < site.registerKept.Length && site.registerKept[i] && s != null));
            int missing = Sanctuary3Rule.Scenes.SelectMany(s => s).Count(s => !allText.Contains(s));
            TestProbe.Check($"las {Sanctuary3Rule.SceneCount} escenas reales se ven (ninguna se pierde aunque un piso quite registros)", missing == 0 && Sanctuary3Rule.SceneCount == 49, $"{missing} sin registro");
            TestProbe.Check("la isla central y el posadero de la abeja en el centro libre", nave.Find("Isla_central") != null && nave.Find("Posadero_abeja") != null && nave.Find("Celda_abeja") != null);
        }

        // ── 6. CIELO ──
        Transform sky = site.Part(Sanctuary3Rule.PartSky);
        Renderer skyR = sky != null ? sky.GetComponentInChildren<Renderer>(true) : null;
        if (TestProbe.NotNull("el cielo (la Vía Láctea)", skyR))
        {
            TestProbe.Check("el cielo cubre de la greca (172 m) al vértice", skyR.bounds.min.y - Sanctuary3Rule.Nave.y <= Sanctuary3Rule.SkyFromY + 0.5f && skyR.bounds.max.y - Sanctuary3Rule.Nave.y >= Sanctuary3Rule.ApexY - 2f,
                $"de {skyR.bounds.min.y - Sanctuary3Rule.Nave.y:0} a {skyR.bounds.max.y - Sanctuary3Rule.Nave.y:0} m");
            Transform sgr = sky.Find("Sagitario_A*");
            TestProbe.Check("Sagitario A* en la punta de la pirámide", sgr != null && Vector3.Distance(sgr.position, Sanctuary3Rule.Apex) < 2f);
            TestProbe.Near("la proyección pone Sagitario A* en el centro del lienzo", (Sanctuary3Rule.DomeUV(new Vector3(0f, Sanctuary3Rule.ApexY, 0f)) - Vector2.one * 0.5f).magnitude, 0f, 0.001f);
            float edge = Sanctuary3Rule.GalaxyEdgeUV;
            TestProbe.Check("el borde de la galaxia cae en los muros (~75°)", Mathf.Abs(edge * Sanctuary3Rule.DomeMaxDeg - 75f) < 4f, $"{edge * Sanctuary3Rule.DomeMaxDeg:0.0}°");
            int windows = Sanctuary3Rule.FaceSystems.Count(s => sky.Find($"Ventana_{s}") != null);
            TestProbe.Check("un sistema por cara (solar, Alfa Centauri, Épsilon Eridani, Barnard)", windows == 4, $"{windows}");
        }

        // ── 7. GLICINIAS ──
        Transform trees = site.Part(Sanctuary3Rule.PartTrees);
        if (trees != null)
        {
            int count = 0, badTop = 0, inCentre = 0, inIsle = 0;
            string worst = "";
            foreach (Transform tr in trees)
            {
                if (!tr.name.StartsWith("Glicinia_")) continue;
                count++;
                MeshFilter wood = tr.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name.StartsWith("Madera"));
                float gap = float.MaxValue;
                if (wood != null && wood.sharedMesh != null && wood.sharedMesh.isReadable)
                    foreach (Vector3 v in wood.sharedMesh.vertices)
                    {
                        Vector3 wv = wood.transform.TransformPoint(v) - Sanctuary3Rule.Nave;
                        gap = Mathf.Min(gap, Sanctuary3Rule.CeilingAt(wv.x, wv.z) - wv.y);
                    }
                if (gap < Sanctuary3Rule.TreeTopGap - 1.5f || gap > Sanctuary3Rule.TreeTopGap + 3f) { badTop++; worst += $" {tr.name}: {gap:0.0} m"; }
                Vector3 s = tr.position - Sanctuary3Rule.Nave; s.y = 0f;
                if (s.magnitude - Sanctuary3Rule.CrownReach < Sanctuary3Rule.CentreFree) inCentre++;
                if (s.magnitude < Sanctuary3Rule.IsleRadius + 20f) inIsle++;
            }
            TestProbe.Check("siete glicinias (5 del santuario 1 y 2 del entrenamiento)", count == 7, $"{count}");
            TestProbe.Check("la rama más alta de cada una, a ~8 m del techo (nunca lo toca)", badTop == 0, worst);
            TestProbe.Check("fuera del centro libre (45 m) y de la isla central", inCentre == 0 && inIsle == 0);
            TestProbe.Check("cada árbol con su estación en una raíz, a ras del agua", trees.Cast<Transform>().Where(t => t.name.StartsWith("Glicinia_")).All(t => t.GetComponentInChildren<CarpetPad>(true) != null
                && Mathf.Abs(t.GetComponentInChildren<CarpetPad>(true).transform.position.y - (Sanctuary3Rule.Nave.y + Sanctuary3Rule.DockY)) < 0.5f));
        }

        // ── 8. PISOS DE LOS MUROS ──
        Sanctuary3WallFloor[] floors = site.GetComponentsInChildren<Sanctuary3WallFloor>(true);
        if (floors.Length > 0)
        {
            TestProbe.Check("cada piso, contra su muro (sin puerta de tronco)", floors.All(f => f.wallGap <= 1f), "");
            int tooClose = 0, stacked = 0; string pair = "";
            for (int i = 0; i < floors.Length; i++)
                for (int j = i + 1; j < floors.Length; j++)
                {
                    Sanctuary3WallFloor a = floors[i], b = floors[j];
                    if (a.wall != b.wall) continue;
                    float gapAlong = Mathf.Abs(a.along - b.along) - a.halfAlong - b.halfAlong;
                    bool overlapV = a.y < b.top + 0.5f && b.y < a.top + 0.5f;
                    if (gapAlong < 2f && overlapV) { tooClose++; pair = $"{a.name} y {b.name}"; }
                    if (a.building == b.building && Mathf.Abs(a.level - b.level) == 1 && gapAlong < 0f) { stacked++; pair = $"{a.name} sobre {b.name}"; }
                }
            TestProbe.Check("2 m entre pisos (E1) y ninguno se cruza (E11)", tooClose == 0, pair);
            TestProbe.Check("molinete: ningún piso encima del siguiente (E3)", stacked == 0, pair);
            TestProbe.Check("cada piso con su estación de alfombras (E10)", floors.All(f => f.GetComponentInChildren<CarpetPad>(true) != null));
            TestProbe.Check("cada piso trae lo suyo del santuario 1 (mallas copiadas)", floors.All(f => f.GetComponentsInChildren<MeshRenderer>(true).Length > 1));
            TestProbe.Check("todos bajo el techo", floors.All(f => f.top < Sanctuary3Rule.WallTop));
            int covered = 0;
            if (site.registerKept != null && site.registerKept.Length == Sanctuary3Rule.RegisterCount)
                for (int w = 0; w < 4; w++) for (int m = 0; m < Sanctuary3Rule.MuralsPerWall; m++) for (int r = 0; r < Sanctuary3Rule.Registers; r++)
                            if (site.registerKept[Sanctuary3Rule.RegisterIndex(w, m, r)] && floors.Any(f => f.wall == w && f.WallRect.Overlaps(Sanctuary3Rule.RegisterRect(m, r)))) covered++;
            TestProbe.Check("ningún registro de los murales queda tapado por un piso (keepOut)", covered == 0, $"{covered}");
        }

        if (loadedHere) { Scene s3 = SceneManager.GetSceneByName(Sanctuary3Rule.Scene); if (s3.isLoaded) SceneManager.UnloadSceneAsync(s3); }
        TestProbe.End();
    }
}
