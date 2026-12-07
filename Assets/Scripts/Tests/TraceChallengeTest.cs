using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// PRUEBA DE LOS RETOS DE TRAZOS (PB-171 lote M11; CodeShip trazos/*.test.ts). Solo lógica pura (grupo 119, junto a la de CodeShip):
///  · geometría: el sentido de los arcos, el remuestreo, la distancia a una polilínea;
///  · seguir un trazo: el ideal y con temblor cuentan; al revés, a medias, desde la mitad, lejos o garabateando fuera no (y dice por qué);
///  · los glifos: uno para cada letra de los 118 símbolos, los dígitos, + − y paréntesis; cada trazo recorrido tal cual cuenta y los largos
///    al revés no;
///  · los compuestos: cada fórmula se puede dibujar y su molécula tiene los átomos de la fórmula (sin H si no los dibuja; una red, en su
///    proporción); la tabla de retos del santuario 3 apunta a compuestos que existen;
///  · una fórmula entera: fallos sin castigo y la guía que se ensancha; los pasos del reto repartidos por glifo;
///  · la hoja: abrir la del agua, recorrer sus trazos ideales con <see cref="TraceChallengeSheet.Feed"/> y que se cierre con éxito.
/// </summary>
public class TraceChallengeTest : MonoBehaviour, ITestUnit
{
    public int Group => 119;
    public bool ParallelSafe => false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        ColdSanctuary.TestRunner tr = FindAnyObjectByType<ColdSanctuary.TestRunner>();
        if (tr != null && tr.GetComponentInChildren<TraceChallengeTest>() == null) tr.gameObject.AddComponent<TraceChallengeTest>();
    }

    static void Ok(string name, bool ok, string detail = "") => TestProbe.Check(name, ok, detail);
    static Vector2 V(float x, float y) => new Vector2(x, y);
    static List<Vector2> Seg(Vector2 a, Vector2 b, int n = 20) { var o = new List<Vector2>(); for (int i = 0; i <= n; i++) o.Add(Vector2.Lerp(a, b, (float)i / n)); return o; }
    static List<Vector2> Px(List<Vector2> s) => s.Select(p => p * 300f).ToList();
    static List<Vector2> Rev(List<Vector2> s) { var r = new List<Vector2>(s); r.Reverse(); return r; }

    public IEnumerator Run()
    {
        TestProbe.Begin("Retos de trazos: dibujar compuestos químicos");
        Geometry();
        Strokes();
        Glyphs();
        Compounds();
        Formula();
        Sheet();
        yield return null;
        TestProbe.End();
    }

    static void Geometry()
    {
        var a = TraceShape.Arc(0, 0, 1, 1, -90, 0);
        Ok("[TR-01] un arco va en el sentido de los ángulos (y abajo: crecer es horario)", (a[0] - V(0, -1)).magnitude < 1e-3f && (a[a.Count - 1] - V(1, 0)).magnitude < 1e-3f);
        var r = TraceShape.Resample(new List<Vector2> { V(0, 0), V(10, 0), V(10, 10) }, 2);
        Ok("[TR-02] remuestrear conserva los extremos y reparte por igual", r.Count == 11 && (r[10] - V(10, 10)).magnitude < 1e-3f && Mathf.Abs(TraceShape.Length(r) - 20f) < 1e-2f, $"{r.Count} puntos");
        Ok("[TR-03] distancia a una polilínea", Mathf.Abs(TraceShape.ToLine(V(5, 3), new List<Vector2> { V(0, 0), V(10, 0) }) - 3f) < 1e-3f && Mathf.Abs(TraceShape.ToLine(V(-4, 3), new List<Vector2> { V(0, 0), V(10, 0) }) - 5f) < 1e-3f);
    }

    static void Strokes()
    {
        var st = new List<Vector2> { V(0, 0), V(200, 0) };
        const float tol = 24f;
        var shaky = Seg(V(0, 0), V(200, 0), 40).Select((p, i) => V(p.x, p.y + (i % 2 == 1 ? 15 : -15))).ToList();
        Ok("[TR-04] el trazo ideal y uno con temblor dentro de la tolerancia cuentan", StrokeTracker.Check(st, Seg(V(0, 0), V(200, 0)), tol).ok && StrokeTracker.Check(st, shaky, tol).ok);
        Ok("[TR-05] un dedo rápido (pocos puntos) cuenta: se densifica", StrokeTracker.Check(st, new List<Vector2> { V(0, 0), V(100, 2), V(200, 0) }, tol).ok);
        var back = StrokeTracker.Check(st, Seg(V(200, 0), V(0, 0)), tol);
        Ok("[TR-06] al revés no cuenta y lo dice", !back.ok && back.why == TraceWhy.Sentido, back.why.ToString());
        var half = StrokeTracker.Check(st, Seg(V(0, 0), V(150, 0)), tol);
        Ok("[TR-07] a medias no cuenta (< 85 %); al 90 % sí", !half.ok && half.why == TraceWhy.Corto && StrokeTracker.Check(st, Seg(V(0, 0), V(185, 0)), tol).ok, $"{half.coverage:0.00}");
        var mid = StrokeTracker.Check(st, Seg(V(110, 0), V(200, 0)), tol);
        Ok("[TR-08] empezar por la mitad no cuenta: hay que empezar en el punto", !mid.ok && mid.why == TraceWhy.Inicio, mid.why.ToString());
        Ok("[TR-09] lejos de la línea no cuenta", !StrokeTracker.Check(st, Seg(V(0, 60), V(200, 60)), tol).ok);
        var scrib = StrokeTracker.Check(st, Seg(V(0, 0), V(200, 0)).Concat(Seg(V(200, 0), V(200, 300), 30)).ToList(), tol);
        Ok("[TR-10] recorrer y luego garabatear fuera no cuenta", !scrib.ok && scrib.why == TraceWhy.Fuera, scrib.why.ToString());
        var o = TraceShape.Arc(100, 100, 80, 80, -90, -450);
        Ok("[TR-11] un círculo en su sentido cuenta y en el contrario no", StrokeTracker.Check(o, o, tol).ok && !StrokeTracker.Check(o, Rev(o), tol).ok);
        var t = new StrokeTracker(st, tol);
        t.Add(V(0, 0)); float p1 = t.Add(V(100, 0)), p2 = t.Add(V(200, 0));
        Ok("[TR-12] el progreso crece al avanzar", p1 > 0.4f && Mathf.Approximately(p2, 1f), $"{p1:0.00} → {p2:0.00}");
        Ok("[TR-13] un punto (el de la i) se cubre con tocarlo", StrokeTracker.Check(new List<Vector2> { V(50, 50), V(50, 56) }, new List<Vector2> { V(52, 51) }, tol).ok);
    }

    const string Elements = "H He Li Be B C N O F Ne Na Mg Al Si P S Cl Ar K Ca Sc Ti V Cr Mn Fe Co Ni Cu Zn Ga Ge As Se Br Kr Rb Sr Y Zr Nb Mo Tc Ru Rh Pd Ag Cd In Sn Sb Te I Xe Cs Ba La Ce Pr Nd Pm Sm Eu Gd Tb Dy Ho Er Tm Yb Lu Hf Ta W Re Os Ir Pt Au Hg Tl Pb Bi Po At Rn Fr Ra Ac Th Pa U Np Pu Am Cm Bk Cf Es Fm Md No Lr Rf Db Sg Bh Hs Mt Ds Rg Cn Nh Fl Mc Lv Ts Og";

    static void Glyphs()
    {
        var missing = new List<string>();
        foreach (string el in Elements.Split(' ')) foreach (char ch in el) if (!TraceGlyphs.Has(ch)) missing.Add($"{el}:{ch}");
        foreach (char ch in "0123456789+−()") if (!TraceGlyphs.Has(ch)) missing.Add(ch.ToString());
        Ok("[TR-14] hay glifo para cada letra de los 118 símbolos, los dígitos, + − y paréntesis", missing.Count == 0, string.Join(" ", missing));
        var bad = new List<string>();
        foreach (var g in TraceGlyphs.All)
        {
            Rect b = TraceShape.Bounds(g.strokes);
            if (b.yMin < -0.02f || b.yMax > 1.33f || b.xMin < -0.02f || b.xMax > g.width + 0.02f || g.strokes.Any(s => s.Count < 2)) bad.Add(g.ch.ToString());
        }
        Ok("[TR-15] cada glifo cabe en su caja y no repite carácter", bad.Count == 0 && TraceGlyphs.All.Select(g => g.ch).Distinct().Count() == TraceGlyphs.All.Length, string.Join(" ", bad));
        var notOk = new List<string>(); var backOk = new List<string>();
        foreach (var g in TraceGlyphs.All)
            foreach (var s in g.strokes)
            {
                var px = Px(s);
                if (!StrokeTracker.Check(px, px, 0.12f * 300f).ok) notOk.Add(g.ch.ToString());
                bool closed = (px[0] - px[px.Count - 1]).magnitude < 0.3f * 300f;
                if (TraceShape.Length(px) >= 0.6f * 300f && !closed && StrokeTracker.Check(px, Rev(px), 0.12f * 300f).ok) backOk.Add(g.ch.ToString());
            }
        Ok("[TR-16] cada trazo de cada glifo, recorrido tal cual a 300 px, cuenta", notOk.Count == 0, string.Join(" ", notOk));
        Ok("[TR-17] los trazos largos al revés no cuentan", backOk.Count == 0, string.Join(" ", backOk));
    }

    static void Compounds()
    {
        var bad = new List<string>();
        foreach (var c in TraceCompounds.All)
            foreach (var f in TraceFormula.Parse(c.formula)) if (!TraceGlyphs.Has(f.ch)) bad.Add($"{c.id}:{f.ch}");
        Ok("[TR-18] cada fórmula se puede dibujar entera", bad.Count == 0, string.Join(" ", bad));
        var wrong = new List<string>();
        foreach (var c in TraceCompounds.All)
        {
            var want = TraceFormula.ElementCounts(c.formula);
            var got = new Dictionary<string, int>();
            foreach (var a in c.molecule.atoms) got[a.el] = (got.TryGetValue(a.el, out int k) ? k : 0) + 1;
            if (!c.molecule.withH) want.Remove("H");
            bool ok;
            if (!c.molecule.lattice) ok = want.Count == got.Count && want.All(kv => got.TryGetValue(kv.Key, out int n) && n == kv.Value);
            else
            {
                string first = want.Keys.First();
                float ratio = got.TryGetValue(first, out int g0) ? (float)g0 / want[first] : 0f;
                ok = want.Count == got.Count && want.All(kv => got.TryGetValue(kv.Key, out int n) && Mathf.Abs((float)n / kv.Value - ratio) < 0.01f);
            }
            foreach (var b in c.molecule.bonds) { var a = c.molecule.atoms[b.a]; var z = c.molecule.atoms[b.b]; if (new Vector2(a.x - z.x, a.y - z.y).magnitude >= 1.8f) ok = false; }
            if (c.molecule.atoms.Any(a => !TraceCompounds.ElementColor.ContainsKey(a.el))) ok = false;
            if (!ok) wrong.Add($"{c.id} quiere {string.Join(",", want.Select(kv => kv.Key + kv.Value))} tiene {string.Join(",", got.Select(kv => kv.Key + kv.Value))}");
        }
        Ok("[TR-19] cada molécula tiene los átomos de su fórmula (sin H si no los dibuja; una red, en su proporción) y enlaces cortos", wrong.Count == 0, string.Join(" · ", wrong));
        Ok("[TR-20] cada compuesto con su nombre de PubChem, su aspecto real y id único", TraceCompounds.All.All(c => c.pubchemName.Length > 1 && c.real.Length > 5) && TraceCompounds.All.Select(c => c.id).Distinct().Count() == TraceCompounds.All.Length);
        var lost = TraceCompounds.Retos.Where(r => !TraceCompounds.All.Any(c => c.id == r.compound)).Select(r => r.match).ToList();
        Ok("[TR-21] la tabla de retos del santuario 3 apunta a compuestos que existen; los vuelos van por prefijo",
            lost.Count == 0 && TraceCompounds.ForChore("s3-vuelo:helipuerto-glaciar")?.id == "dodecano" && TraceCompounds.ForChore("s3:puesto-7")?.id == "agua" && TraceCompounds.ForChore("s1:algo") == null, string.Join(" ", lost));
    }

    static void Formula()
    {
        var g = TraceFormula.Parse("Al(C2H5)3");
        Ok("[TR-22] la fórmula en glifos: subíndices tras símbolo o paréntesis, la «n» del polímero",
            string.Concat(g.Select(x => x.ch)) == "Al(C2H5)3" && g[4].role == TraceFormula.Role.Sub && g[3].role == TraceFormula.Role.Base && g[8].role == TraceFormula.Role.Sub && TraceFormula.Parse("(C6H10O5)n").Last().role == TraceFormula.Role.Sub && TraceFormula.Text("C6H12O6") == "C₆H₁₂O₆" && TraceFormula.Text("SO4^2-") == "SO₄²⁻");
        var n = TraceFormula.ElementCounts("Al(C2H5)3");
        Ok("[TR-23] contar átomos multiplica los paréntesis", n["Al"] == 1 && n["C"] == 6 && n["H"] == 15 && TraceFormula.ElementCounts("(C6H10O5)n")["O"] == 5);

        var run = new TraceRun("O2");
        var miss = new TraceCheck { ok = false }; var hit = new TraceCheck { ok = true };
        run.Submit(miss); run.Submit(miss);
        float w2 = run.Widen; run.Submit(miss); run.Submit(miss);
        float w4 = run.Widen; float need4 = run.Rules.Need;
        var e1 = run.Submit(hit);   // la O es un solo trazo
        Ok("[TR-24] sin vidas: tras 2 fallos la guía ×1,4, tras 4 ×1,8 y 75 %; acertar vuelve a 1 y pasa de glifo",
            Mathf.Approximately(w2, 1.4f) && Mathf.Approximately(w4, 1.8f) && Mathf.Approximately(need4, 0.75f) && e1 == TraceEvent.Glifo && Mathf.Approximately(run.Widen, 1f) && run.Misses == 4);
        var e2 = run.Submit(hit);
        Ok("[TR-25] el último glifo termina el compuesto", e2 == TraceEvent.Compuesto && run.Done, e2.ToString());

        int[] parts = { 1, 3, 1, 1, 1 };   // 5 pasos (el 2.º de ordenar, 3 bloques) en 8 glifos
        var all = new List<(int, int)>();
        for (int i = 0; i < 8; i++) all.AddRange(TraceSteps.GlyphBeats(parts, i, 8));
        Ok("[TR-26] los pasos se reparten por glifo: todos suenan una vez, en orden, y el último glifo cierra el último paso",
            all.Count == 7 && all.SequenceEqual(new[] { (0, 0), (1, 0), (1, 1), (1, 2), (2, 0), (3, 0), (4, 0) }) && TraceSteps.StepsUpTo(7, 8, 5) == 5 && TraceSteps.StepsUpTo(0, 8, 5) == 1);
    }

    static void Sheet()
    {
        bool? result = null; var beats = new List<(int, int)>();
        TraceChallengeSheet.Open("Prueba", TraceCompounds.Get("agua"), "", new[] { 1, 1 }, (s, p) => beats.Add((s, p)), ok => result = ok);
        int guard = 0;
        while (TraceChallengeSheet.IsOpen && !TraceChallengeSheet.Run.Done && guard++ < 40) TraceChallengeSheet.Feed(TraceChallengeSheet.Ideal());
        bool done = TraceChallengeSheet.IsOpen && TraceChallengeSheet.Run.Done;
        TraceChallengeSheet.Close();   // (cerrar con la fórmula ya terminada es éxito, como en CodeShip)
        Ok("[TR-27] la hoja: recorrer los trazos ideales del agua la termina, suenan los 2 pasos y cerrar entonces es éxito", done && beats.Count == 2 && result == true && !TraceChallengeSheet.IsOpen, $"hecho {done}, pasos {beats.Count}, {guard} trazos");
    }
}
