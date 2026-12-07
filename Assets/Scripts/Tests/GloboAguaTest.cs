using System.Collections;
using System.Linq;
using UnityEngine;

/// <summary>
/// PRUEBA DEL GLOBO DE AGUA DEL SANTUARIO 1 (PB-170 F5 · PB-171 lote M12; docs/areas/rediseno-pisos-arboles.md, docs/fauna/pulpo-gigante.md).
/// Con el globo construido (menú «Tools/Cold Sanctuary/Build globo de agua del s1 (F5, sin rehacer el Blockout)»), en Play:
/// 1. El globo existe y es de CAPAS DE AGUA: cada capa, un <see cref="WaterZone"/> con su trigger (ningún sólido), enlazada a la de encima.
/// 2. Es más alto que cualquier edificio-árbol y no los toca.
/// 3. Se nada de la boquilla a la cima: la superficie de la columna es la cima del globo (no la de cada capa).
/// 4. La boquilla sale al MAR: su salida está bajo la superficie, en el agua del mar (no en una capa del globo) y sin hielo encima.
/// 5. El pulpo gigante (<see cref="GiantOctopusDirector"/>) está cableado: globo, ancho, boquilla, guarida, mar, comedero, troncos y nivel del mar.
/// 6. El HUEVO cuelga dentro del globo, entero, en el agua.
/// 7. La guarida está bajo el globo, en el fondo; la fauna somera vive dentro; la luz baja con la profundidad; pocas piezas (W5, W13).
/// </summary>
public class GloboAguaTest : MonoBehaviour, ITestUnit
{
    public int Group => 166;
    public bool ParallelSafe => false;

    /// <summary>Presupuesto de piezas del globo (sin contar los cuerpos de sus animales, que crea cada especie).</summary>
    public const int PieceBudget = 120;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        ColdSanctuary.TestRunner tr = FindAnyObjectByType<ColdSanctuary.TestRunner>();
        if (tr != null && tr.GetComponentInChildren<GloboAguaTest>() == null) tr.gameObject.AddComponent<GloboAguaTest>();
    }

    public IEnumerator Run()
    {
        TestProbe.Begin("Globo de agua del s1 (F5/M12): capas de agua, boquilla al mar, pulpo cableado y su huevo dentro");
        WaterGlobe g = WaterGlobe.Instance;
        if (g == null) g = FindAnyObjectByType<WaterGlobe>();
        if (!TestProbe.NotNull("hay globo de agua en la escena (si no: Tools/Cold Sanctuary/Build globo de agua del s1)", g)) { TestProbe.End(); yield break; }
        Physics.SyncTransforms();

        // ── 1. CAPAS DE AGUA ──
        WaterZone[] layers = g.layers ?? new WaterZone[0];
        int good = layers.Count(z => z != null && z.Volume != null && z.Volume.isTrigger && z.isActiveAndEnabled);
        TestProbe.Check("el globo es de capas de agua: cada capa, un WaterZone con su trigger", layers.Length >= 10 && good == layers.Length, $"{good}/{layers.Length} capas");
        int linked = 0;
        for (int k = 0; k + 1 < layers.Length; k++) if (layers[k] != null && layers[k].above == layers[k + 1]) linked++;
        TestProbe.Check("cada capa enlazada con la de encima (se nada sin frenar en cada capa)", layers.Length > 1 && linked == layers.Length - 1, $"{linked}/{layers.Length - 1}");
        int solids = g.GetComponentsInChildren<Collider>(true).Count(c => !c.isTrigger && c.GetComponentInParent<Animal>() == null && c.GetComponentInParent<Swarm>() == null);
        TestProbe.Check("sin sólidos en el agua del globo (ni uno por celda)", solids == 0, $"{solids} colisionadores sólidos");
        int skins = layers.Count(z => z != null && z.GetComponent<Renderer>() != null);
        TestProbe.Check("la piel es una sola malla (las capas no se dibujan cada una)", skins == 0 && g.GetComponentsInChildren<MeshRenderer>(true).Count(r => r.name == "Globo_Piel") == 1, $"capas con malla {skins}");

        // Solo se nada en el agua que se ve (revisión del PR #353: el prisma del cuello casi doblaba la piel con aire nadable).
        int wrong = 0, cellsOut = 0; string firstWrong = "";
        for (int k = 0; k < layers.Length; k++)
        {
            WaterZone z = layers[k];
            if (z == null || z.Volume == null) continue;
            float y = g.LayerY0(k) + WaterGlobe.LayerHeight * 0.5f, r = g.RadiusAt(y);
            int n = Mathf.CeilToInt(r / WaterGlobe.Cell) + 1;
            for (int i = -n; i <= n; i++)
                for (int j = -n; j <= n; j++)
                {
                    bool inCell = WaterGlobe.CellIn(i, j, r);
                    Vector3 c = new Vector3(g.belly.x + i * WaterGlobe.Cell, y, g.belly.z + j * WaterGlobe.Cell);
                    foreach (Vector3 o in new[] { Vector3.zero, new Vector3(3.5f, 0f, 3.5f), new Vector3(-3.5f, 0f, 3.5f), new Vector3(3.5f, 0f, -3.5f), new Vector3(-3.5f, 0f, -3.5f) })
                        if (z.Contains(c + o) != inCell) { wrong++; if (firstWrong == "") firstWrong = $"capa {k}, celda ({i}, {j})"; }
                    if (inCell && (z.Volume.ClosestPoint(c) - c).sqrMagnitude > 1e-6f) cellsOut++;
                }
        }
        TestProbe.Check("el agua nadable de cada capa es la de sus celdas dibujadas, ni más ni menos", wrong == 0, wrong == 0 ? "" : $"{wrong} puntos distintos; el primero en {firstWrong}");
        TestProbe.Check("y el trigger de cada capa envuelve todas sus celdas", cellsOut == 0, $"{cellsOut} celdas fuera del prisma (rehacer el globo con su menú)");

        // ── 2. MÁS ALTO QUE LOS ÁRBOLES, SIN TOCARLOS ──
        float tallest = 0f, closest = float.MaxValue; string near = "";
        ArbolCampos[] here = ArbolCampos.All.Where(t => t != null && t.gameObject.scene == g.gameObject.scene).ToArray();   // los del santuario 1 (no los de una escena cargada encima)
        foreach (ArbolCampos t in here)
        {
            if (t == null) continue;
            tallest = Mathf.Max(tallest, t.transform.position.y + t.rootHeight);
            float d = Vector2.Distance(new Vector2(t.transform.position.x, t.transform.position.z), new Vector2(g.belly.x, g.belly.z)) - g.radius - t.reach;
            if (d < closest) { closest = d; near = t.building; }
        }
        TestProbe.Check("el globo es más alto que cualquier edificio-árbol", g.TopY > tallest, $"cima {g.TopY:0} m; el árbol más alto {tallest:0} m");
        TestProbe.Check("y no toca ninguno (16 m libres entre su barriga y lo que alcanza cada árbol)", here.Length == 0 || closest >= 16f - 0.01f, $"lo más cerca: {near}, {closest:0.0} m");

        // ── 3. SE NADA DE LA BOQUILLA A LA CIMA ──
        Vector3 axis = new Vector3(g.belly.x, 0f, g.belly.z);
        bool column = true; float gapAt = 0f;
        for (float y = SeaRule.Surface - 1f; y < g.TopY - 1f; y += 2f)
            if (!WaterZone.Underwater(axis + Vector3.up * y)) { column = false; gapAt = y; break; }
        TestProbe.Check("el eje del globo es agua del mar a la cima (sin huecos)", column, column ? "" : $"seco a {gapAt:0} m");
        WaterZone.SurfaceAt(axis + Vector3.up * 2f, out float surf);
        TestProbe.Near("en la boquilla, la superficie es la cima del globo (no la de su capa)", surf, g.TopY, 0.5f);
        WaterZone.SurfaceAt(new Vector3(g.belly.x + g.radius * 0.9f, g.belly.y + g.radius * 0.6f, g.belly.z), out float outside);
        TestProbe.Check("fuera del globo, junto a su parte alta, no hay agua (no se «nada» en el aire)", !WaterZone.Underwater(new Vector3(g.belly.x + g.radius * 0.9f, g.belly.y + g.radius * 0.6f, g.belly.z)), $"superficie leída {outside:0}");

        // ── 4. LA BOQUILLA SALE AL MAR ──
        Transform exit = g.nozzleExit;
        if (TestProbe.NotNull("la boquilla tiene su salida", exit))
        {
            Vector3 e = exit.position;
            WaterZone at = WaterZone.At(e);
            TestProbe.Check("la salida está bajo la superficie del mar y sobre su fondo", e.y < SeaRule.Surface && e.y > SeaRule.FloorY, $"y {e.y:0.0}");
            TestProbe.Check("y en el agua del mar, no en una capa del globo", at != null && !layers.Contains(at), at != null ? at.name : "sin agua");
            bool ice = Physics.RaycastAll(new Vector3(e.x, 6f, e.z), Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore).Any(h => h.collider.GetComponentInParent<Anima>() == null && h.collider.GetComponentInParent<Swarm>() == null && h.collider.GetComponentInParent<CharacterController>() == null);   // (un animal o el jugador nadando no es hielo)
            TestProbe.Check("sin hielo ni suelo sobre la salida (el globo nace del mar abierto)", !ice);
            TestProbe.Check("la salida está en el eje del globo", Vector2.Distance(new Vector2(e.x, e.z), new Vector2(g.belly.x, g.belly.z)) < WaterGlobe.Cell);
        }

        // ── 5. EL PULPO CABLEADO ──
        GiantOctopusDirector d0 = g.GetComponentInChildren<GiantOctopusDirector>(true);
        if (!TestProbe.NotNull("el pulpo gigante (GiantOctopusDirector) está en el globo", d0)) { TestProbe.End(); yield break; }
        TestProbe.Check("globo, boquilla, guarida, mar y comedero asignados", d0.globe != null && d0.nozzle != null && d0.den != null && d0.sea != null && d0.feeding != null,
            $"globo {d0.globe != null}, boquilla {d0.nozzle != null}, guarida {d0.den != null}, mar {d0.sea != null}, comedero {d0.feeding != null}");
        TestProbe.Check("la boquilla del pulpo es la del globo", d0.nozzle == exit);
        TestProbe.Near("el ancho del globo es el de su barriga", d0.globeAcross, g.Across, 1f);
        TestProbe.Near("el nivel del mar es el del santuario 1", d0.waterY, SeaRule.Surface, 0.01f);
        int trees = d0.trees != null ? d0.trees.Count(t => t != null && t.GetComponent<ArbolCampos>() != null) : 0;
        TestProbe.Check("revisa los troncos de todos los edificios-árbol", trees > 0 && trees == here.Length, $"{trees} de {here.Length}");

        // ── 6. EL HUEVO DENTRO ──
        yield return null; yield return null;   // el director dibuja el huevo en su Update
        float half = GiantOctopus.EggLength * GiantOctopus.HatchlingOfGlobe * d0.globeAcross * 0.5f;
        Vector3 egg = d0.globe != null ? d0.globe.position : d0.transform.position;
        TestProbe.Check("el huevo cuelga en el vientre del globo, entero dentro", d0.globe == g.egg && g.Contains(egg) && g.Contains(egg + Vector3.up * half) && g.Contains(egg + Vector3.down * half),
            $"huevo a {egg.y:0} m, ±{half:0} m; globo de {g.LayerY0(0):0} a {g.TopY:0} m");
        TestProbe.Check("y está en el agua", WaterZone.Underwater(egg));
        Transform drawn = d0.transform.Find("Pulpo_Huevo");
        TestProbe.Check("el director dibuja el huevo allí", drawn != null && (!drawn.gameObject.activeSelf || Vector3.Distance(drawn.position, egg) < 0.5f), drawn == null ? "sin Pulpo_Huevo" : $"{Vector3.Distance(drawn.position, egg):0.0} m");

        // ── 7. GUARIDA, FAUNA, LUZ Y PIEZAS ──
        if (d0.den != null)
            TestProbe.Check("la guarida está bajo el globo, en el fondo del mar", d0.den.position.y < SeaRule.Surface && d0.den.position.y >= SeaRule.FloorY - 0.5f
                && Vector2.Distance(new Vector2(d0.den.position.x, d0.den.position.z), new Vector2(g.belly.x, g.belly.z)) < g.radius, $"{d0.den.position}");
        Transform[] res = (g.residents ?? new Transform[0]).Where(r => r != null).ToArray();
        int inside = res.Count(r => g.Contains(r.position) || Vector3.Distance(r.position, g.Inside(r.position)) < 6f);   // (la correa los devuelve cada medio segundo)
        TestProbe.Check("la fauna somera del s1 vive dentro del globo", res.Length >= 3 && inside == res.Length, $"{inside}/{res.Length} dentro");
        Color top = g.FogColorAt(g.DepthAt(new Vector3(g.belly.x, g.TopY - 3f, g.belly.z))), deep = g.FogColorAt(g.DepthAt(g.belly));
        TestProbe.Check("la luz baja con la profundidad (más oscuro en el vientre que bajo la cima)", deep.grayscale < top.grayscale, $"cima {top.grayscale:0.00}, vientre {deep.grayscale:0.00}");
        GiantOctopusDirector dir = d0;
        int pieces = g.GetComponentsInChildren<Transform>(true).Count(t => t.GetComponentInParent<Animal>() == null && t.GetComponentInParent<Swarm>() == null && (t == dir.transform || !t.IsChildOf(dir.transform)));   // (lo que dibuja el pulpo en juego, aparte)
        TestProbe.Check($"pocas piezas (≤ {PieceBudget}, sin contar los cuerpos de los animales)", pieces <= PieceBudget, $"{pieces}");
        TestProbe.End();
    }
}
