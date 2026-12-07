using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// PARTE 6 DEL SANTUARIO 3: LOS PISOS DEL SANTUARIO 1, TAL CUAL, NACIDOS DE LOS MUROS (CodeShip <c>santuario3-estructura.md</c> §4,
/// <c>montana-hueca.md</c> «Los edificios del santuario 1, tal cual», <c>edificios-y-pisos.md</c> E1–E16, <c>data/pisos-pared.ts</c>).
/// COPIA los pisos de los edificios-árbol (<see cref="ArbolCampos"/>) de la SampleScene que esté ABIERTA (no la abre: W5, memoria) y pone
/// cada uno contra su muro, como salía de la cara del tronco: su lado del tronco contra el muro, sin puerta de tronco.
///  · Cada edificio en su bloque de muro (<see cref="Sanctuary3Rule.WallBlocks"/>): 4 columnas a 6 m (E1: más de 2 m), 2 pisos por nivel en
///    MOLINETE (E3: el nivel de arriba sobre el hueco, ninguno encima del siguiente), 22 m por nivel desde 12 m (E4).
///  · TORNAPUNTAS diagonales al muro, sin patas (E5); sin paredes ni tejado, borde abierto (E13).
///  · ESTACIÓN DE ALFOMBRAS como apéndice del borde de fuera (E10), en la red de su edificio (con la raíz de su árbol).
///  · Lo que se copia: las mallas (juntadas por color, opacas) y los sólidos (cajas y mallas de colisión, en una malla de colisión por piso).
///    NO se copian los componentes (áreas, puestos, muebles que funcionan): eso es del lote M10 (puestos y jornada del s3).
/// Al acabar, los registros de los murales que tocarían un piso se apagan (<see cref="ApplyMuralKeepOut"/>).
/// </summary>
public static partial class Sanctuary3SceneBuilder
{
    static void BuildFloors(Transform root)
    {
        string s3 = ScenePath;
        ArbolCampos[] trees = Object.FindObjectsByType<ArbolCampos>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .Where(t => t != null && t.gameObject.scene.IsValid() && t.gameObject.scene.path != s3
                        && t.building != LaunchHeightRule.Building && t.building != EnergyRule.Building
                        && t.levels != null && t.levels.Any(l => l.kind == TreeLevel.Kind.Floor && l.deck != null))
            .OrderBy(t => t.building).ToArray();
        if (trees.Length == 0)
        {
            Debug.LogError("[S3] Pisos: no hay edificios-árbol cargados. Abre la SampleScene (con el Blockout) y vuelve a pulsar «6 Pisos de los muros».");
            ApplyMuralKeepOut(root.parent);
            return;
        }
        Vector3 N = Sanctuary3Rule.Nave;
        Mesh cube = UnitCube();
        int floorsMade = 0, skippedUnreadable = 0;
        var report = new List<string>();
        foreach (ArbolCampos tree in trees)
        {
            Sanctuary3Rule.WallBlock block = Sanctuary3Rule.BlockFor(tree.building);
            string treeName = Sanctuary3Rule.TreeNames.FirstOrDefault(n => n.Contains(block.key)) ?? tree.building;
            Transform broot = new GameObject($"Pisos_{tree.building}").transform; broot.SetParent(root, false);
            var braces = new Batch();
            TreeLevel[] floors = tree.levels.Where(l => l.kind == TreeLevel.Kind.Floor && l.deck != null).OrderBy(l => l.index).ToArray();
            HashSet<Transform> otherDecks = new HashSet<Transform>(tree.levels.Where(l => l.deck != null).Select(l => l.deck));
            int w = block.wall;
            Vector3 inward = Sanctuary3Rule.WallInward(w), alongDir = (w == 0 || w == 2) ? Vector3.right : Vector3.forward;

            // Medidas de cada piso en su marco (con el lado del tronco hacia el muro).
            var info = new List<(TreeLevel lv, Quaternion R, Vector3 c, float yS, float back, float front, float half, float top, List<Renderer> rs)>();
            foreach (TreeLevel lv in floors)
            {
                Transform deck = lv.deck;
                List<Renderer> rs = deck.GetComponentsInChildren<MeshRenderer>(true).Cast<Renderer>()
                    .Where(r => r.enabled && OwnDeck(r.transform, deck, otherDecks) && r.GetComponentInParent<Anima>() == null
                                && r.GetComponentInParent<FlyingCarpet>() == null && r.GetComponentInParent<CarpetPad>() == null).ToList();
                if (rs.Count == 0) continue;
                Matrix4x4 toDeck = deck.worldToLocalMatrix;
                bool any = false; Bounds lb = default;
                foreach (Renderer r in rs)
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                    Bounds mb = mf.sharedMesh.bounds; Matrix4x4 m = toDeck * r.localToWorldMatrix;
                    for (int k = 0; k < 8; k++)
                    {
                        Vector3 p = m.MultiplyPoint3x4(mb.center + Vector3.Scale(mb.extents, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1)));
                        if (!any) { lb = new Bounds(p, Vector3.zero); any = true; } else lb.Encapsulate(p);
                    }
                }
                if (!any) continue;
                Vector3 trunkLocal = deck.InverseTransformPoint(tree.transform.position) - lb.center; trunkLocal.y = 0f;
                if (trunkLocal.sqrMagnitude < 0.01f) trunkLocal = Vector3.back;
                Quaternion R = Quaternion.Euler(0f, Vector3.SignedAngle(trunkLocal.normalized, -inward, Vector3.up), 0f);
                float yS = lv.outside != Vector3.zero ? deck.InverseTransformPoint(tree.World(lv.outside)).y : 0f;
                Vector3 c = new Vector3(lb.center.x, yS, lb.center.z);
                float back = 0f, front = 0f, half = 0f, top = 0f;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 p = R * (new Vector3((k & 1) == 0 ? lb.min.x : lb.max.x, 0f, (k & 4) == 0 ? lb.min.z : lb.max.z) - c);
                    back = Mathf.Max(back, Vector3.Dot(p, -inward)); front = Mathf.Max(front, Vector3.Dot(p, inward)); half = Mathf.Max(half, Mathf.Abs(Vector3.Dot(p, alongDir)));
                }
                top = lb.max.y - yS;
                info.Add((lv, R, c, yS, back, front, half, top, rs));
            }
            if (info.Count == 0) continue;
            float colW = 2f * info.Max(f => f.half) + Sanctuary3Rule.FloorColumnGap;
            if (block.from + colW * 4f > block.to + 0.01f) Debug.LogWarning($"[S3] Pisos de {tree.building}: 4 columnas de {colW:0} m no caben en su bloque del muro {Sanctuary3Rule.WallNames[w]} ({block.to - block.from:0} m).");

            for (int k = 0; k < info.Count; k++)
            {
                var f = info[k];
                int level = k / 2, col = Sanctuary3Rule.FloorColumn(k);
                float along = block.from + colW * (col + 0.5f), Y = Sanctuary3Rule.FloorY(level);
                Vector3 center = Sanctuary3Rule.WallPoint(w, along, Y, Sanctuary3Rule.FloorWallGap + f.back);   // local de la nave
                Matrix4x4 M = Matrix4x4.TRS(N + center, f.R, Vector3.one) * Matrix4x4.Translate(-f.c) * f.lv.deck.worldToLocalMatrix;

                Transform fl = new GameObject($"Piso_{tree.building}_{k + 1}").transform; fl.SetParent(broot, false); fl.position = N + center;
                // Las mallas, juntadas por color (opacas: el vidrio casi invisible no se copia).
                var byColor = new Dictionary<Color, List<CombineInstance>>();
                foreach (Renderer r in f.rs)
                {
                    MeshFilter mf = r.GetComponent<MeshFilter>(); if (mf == null || mf.sharedMesh == null) continue;
                    if (!mf.sharedMesh.isReadable) { skippedUnreadable++; continue; }
                    Material[] mats = r.sharedMaterials;
                    for (int sm = 0; sm < mf.sharedMesh.subMeshCount; sm++)
                    {
                        Material mat = mats.Length > 0 ? mats[Mathf.Min(sm, mats.Length - 1)] : null;
                        Color col0 = mat == null ? Color.gray : mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color;
                        if (col0.a < 0.15f) continue;
                        Color q = new Color(Mathf.Round(col0.r * 16f) / 16f, Mathf.Round(col0.g * 16f) / 16f, Mathf.Round(col0.b * 16f) / 16f, 1f);
                        if (!byColor.TryGetValue(q, out var list)) byColor[q] = list = new List<CombineInstance>();
                        list.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = sm, transform = M * r.localToWorldMatrix });
                    }
                }
                foreach (var kv in byColor)
                {
                    var mesh = new Mesh { name = $"S3_{fl.name}_{ColorUtility.ToHtmlStringRGB(kv.Key)}", indexFormat = IndexFormat.UInt32 };
                    mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                    GameObject g = new GameObject($"Malla_{ColorUtility.ToHtmlStringRGB(kv.Key)}");
                    g.transform.SetParent(fl, false); g.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                    g.AddComponent<MeshFilter>().sharedMesh = mesh;
                    MeshRenderer mr = g.AddComponent<MeshRenderer>(); mr.sharedMaterial = CheapMaterials.Opaque(kv.Key, "S3");
                    mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; g.isStatic = true;
                }
                // Los sólidos: cada caja y malla de colisión del piso, en una sola malla de colisión.
                var solid = new List<CombineInstance>();
                foreach (Collider cl in f.lv.deck.GetComponentsInChildren<Collider>(true))
                {
                    if (cl.isTrigger || !cl.enabled || !OwnDeck(cl.transform, f.lv.deck, otherDecks) || cl.GetComponentInParent<Anima>() != null || cl.GetComponentInParent<FlyingCarpet>() != null) continue;
                    if (cl is BoxCollider bc) solid.Add(new CombineInstance { mesh = cube, transform = M * cl.transform.localToWorldMatrix * Matrix4x4.TRS(bc.center, Quaternion.identity, bc.size) });
                    else if (cl is MeshCollider mc && mc.sharedMesh != null && mc.sharedMesh.isReadable) solid.Add(new CombineInstance { mesh = mc.sharedMesh, transform = M * cl.transform.localToWorldMatrix });
                }
                GameObject sg = new GameObject("Colision"); sg.transform.SetParent(fl, false); sg.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); sg.isStatic = true;
                if (solid.Count > 0)
                {
                    var cm = new Mesh { name = $"S3_{fl.name}_colision", indexFormat = IndexFormat.UInt32 };
                    cm.CombineMeshes(solid.ToArray(), true, true);
                    sg.AddComponent<MeshCollider>().sharedMesh = cm;
                }
                else
                {
                    BoxCollider bx = sg.AddComponent<BoxCollider>();   // sin sólidos que copiar: la losa
                    bx.center = N + center + Vector3.down * 0.25f;
                    bx.size = (w == 0 || w == 2) ? new Vector3(f.half * 2f, 0.5f, f.back + f.front) : new Vector3(f.back + f.front, 0.5f, f.half * 2f);
                }

                // Tornapuntas (E5): dos diagonales del muro, 12 m más abajo, al borde de fuera.
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = N + Sanctuary3Rule.WallPoint(w, along + s * f.half * 0.7f, Y - 12f, 0.3f);
                    Vector3 b = N + Sanctuary3Rule.WallPoint(w, along + s * f.half * 0.7f, Y - 0.6f, Sanctuary3Rule.FloorWallGap + f.back + f.front - 2f);
                    braces.Segment(a, b, 0.8f, 0f, Steel);
                }
                // La estación de alfombras, apéndice del borde de fuera (E10).
                Vector3 pad = Sanctuary3Rule.WallPoint(w, along, Y, Sanctuary3Rule.FloorWallGap + f.back + f.front + 3.5f);
                braces.Box(N + pad + Vector3.down * 0.25f, new Vector3(9f, 0.5f, 7f), Quaternion.LookRotation(inward), Concrete);
                Solid(fl, "Estacion_solido", N + pad + Vector3.down * 0.25f, (w == 0 || w == 2) ? new Vector3(9f, 0.5f, 7f) : new Vector3(7f, 0.5f, 9f));
                CarpetPad.BuildZone(fl, N + pad, Quaternion.LookRotation(inward), CarpetPad.Kind.Edificio, BuildingNetwork(treeName), k + 1, $"piso-{k + 1}",
                    $"{treeName} · {f.lv.deck.name}", 0, 6f, 4f);

                Sanctuary3WallFloor wf = fl.gameObject.AddComponent<Sanctuary3WallFloor>();
                wf.building = tree.building; wf.index = k; wf.level = level; wf.column = col; wf.wall = w; wf.along = along; wf.halfAlong = f.half;
                wf.depth = f.back + f.front; wf.y = Y; wf.top = Y + f.top; wf.wallGap = Sanctuary3Rule.FloorWallGap;
                WorldLabel wl = fl.gameObject.AddComponent<WorldLabel>(); wl.text = $"{treeName} · {f.lv.deck.name}"; wl.height = 3f;
                floorsMade++;
            }
            braces.Emit(broot, "Tornapuntas_y_estaciones");
            report.Add($"{tree.building} {info.Count} en el muro {Sanctuary3Rule.WallNames[w]}");
        }
        Debug.Log($"[S3] Pisos: {floorsMade} copiados ({string.Join("; ", report)}){(skippedUnreadable > 0 ? $"; {skippedUnreadable} mallas no legibles sin copiar" : "")}.");
        ApplyMuralKeepOut(root.parent);
    }

    /// <summary>¿Es <paramref name="t"/> de este piso (y no de otro piso o anillo colgado de él)?</summary>
    static bool OwnDeck(Transform t, Transform deck, HashSet<Transform> decks)
    {
        for (Transform p = t; p != null; p = p.parent)
        {
            if (p == deck) return true;
            if (decks.Contains(p)) return false;
        }
        return false;
    }

    static Mesh UnitCube()
    {
        var b = new Batch(); b.Box(Vector3.zero, Vector3.one, Color.white);
        GameObject tmp = new GameObject("tmp"); b.Emit(tmp.transform, "cubo");
        Mesh m = tmp.GetComponentInChildren<MeshFilter>().sharedMesh;
        Object.DestroyImmediate(tmp);
        return m;
    }
}
