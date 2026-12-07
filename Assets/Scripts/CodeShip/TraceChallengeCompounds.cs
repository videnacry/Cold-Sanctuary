using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// LOS COMPUESTOS QUE SE DIBUJAN (CodeShip `trazos/data/compounds.ts`, retos-trazos.md §Aspecto): cada uno con su fórmula y nombre reales,
/// su aspecto real (la «Physical Description» de PubChem), y el aspecto que toman sus glifos: una paleta (rastro, brillo, fondo), las
/// partículas que suelta la varita (gotas para el agua, burbujas para los gases, cristales cúbicos para las sales…) y un dibujo 2D de su
/// molécula (o de un trozo de su red) para el cierre. En las moléculas grandes solo los átomos pesados (como las dibujan los químicos).
/// Los CID de PubChem se escribieron de memoria en CodeShip (2026-11-25, PubChem bloqueado por el proxy): quedan POR CONFIRMAR; donde no
/// había certeza solo va el nombre con que PubChem lo registra (cid 0).
/// </summary>
public enum TraceParticle { Gotas, Burbujas, Cristales, Chispas, Humo, Llamas, Fibras, Polvo }

public struct TraceAtom { public string el; public float x, y; }
/// <summary>Un enlace: n = 1, 2 o 3; 0 para un contacto iónico de una red (discontinuo).</summary>
public struct TraceBond { public int a, b, n; }

public class TraceMolecule
{
    /// <summary>true: un trozo de red cristalina o sólido iónico, en la proporción de la fórmula; false: la molécula.</summary>
    public bool lattice;
    public bool withH;
    public readonly List<TraceAtom> atoms = new List<TraceAtom>();
    public readonly List<TraceBond> bonds = new List<TraceBond>();
}

public class TraceCompound
{
    public string id, formula, name;
    public string pubchemName;
    /// <summary>CID de PubChem (0 = sin CID seguro; por confirmar todos).</summary>
    public int cid;
    /// <summary>Su aspecto real (PubChem), en español.</summary>
    public string real;
    /// <summary>Rastro, brillo y fondo de sus glifos.</summary>
    public Color trail, glow, deep;
    public TraceParticle particle;
    public TraceMolecule molecule;
    public string Text => TraceFormula.Text(formula);
}

/// <summary>Un reto del santuario 3 y el compuesto que lo representa (el porqué es nuestro, licencia; el compuesto y sus datos, reales).</summary>
public struct TraceRetoCompound { public string match, compound, why; }

public static class TraceCompounds
{
    // ── Los dibujos 2D ───────────────────────────────────────────────────────────────────────────────────────────────────────────
    class Draw
    {
        readonly TraceMolecule m;
        public Draw(bool lattice = false, bool withH = false) { m = new TraceMolecule { lattice = lattice, withH = withH }; }
        /// <summary>Un átomo (si ya hay uno en ese sitio se reutiliza: los anillos fusionados comparten arista).</summary>
        public int At(string el, float x, float y)
        {
            for (int i = 0; i < m.atoms.Count; i++) if (new Vector2(m.atoms[i].x - x, m.atoms[i].y - y).magnitude < 0.05f) return i;
            m.atoms.Add(new TraceAtom { el = el, x = Mathf.Round(x * 100f) / 100f, y = Mathf.Round(y * 100f) / 100f });
            return m.atoms.Count - 1;
        }
        public Draw Bond(int a, int b, int n = 1)
        {
            foreach (var q in m.bonds) if ((q.a == a && q.b == b) || (q.a == b && q.b == a)) return this;
            m.bonds.Add(new TraceBond { a = a, b = b, n = n });
            return this;
        }
        /// <summary>Una cadena de átomos, cada uno enlazado al anterior: (el, x, y, enlace con el anterior).</summary>
        public int[] Chain(int from, params (string el, float x, float y, int n)[] links)
        {
            var o = new int[links.Length];
            int last = from;
            for (int k = 0; k < links.Length; k++)
            {
                int i = At(links[k].el, links[k].x, links[k].y);
                if (last >= 0) Bond(last, i, links[k].n);
                o[k] = i; last = i;
            }
            return o;
        }
        /// <summary>Un anillo (hexágono de lado 1) alrededor de (cx, cy) desde el ángulo <paramref name="start"/> (grados, y abajo).</summary>
        public int[] Ring(string[] els, float cx, float cy, float start, bool aromatic = false)
        {
            var ids = new int[els.Length];
            float r = els.Length == 6 ? 1f : 0.55f / Mathf.Sin(Mathf.PI / els.Length);
            for (int k = 0; k < els.Length; k++)
            {
                float a = (start + 360f * k / els.Length) * Mathf.Deg2Rad;
                ids[k] = At(els[k], cx + r * Mathf.Cos(a), cy + r * Mathf.Sin(a));
            }
            for (int k = 0; k < ids.Length; k++) Bond(ids[k], ids[(k + 1) % ids.Length], aromatic && k % 2 == 0 ? 2 : 1);
            return ids;
        }
        /// <summary>Una red: el(col, fila) en cada punto, contactos iónicos entre vecinos.</summary>
        public Draw Grid(int cols, int rows, Func<int, int, string> el, float gap = 1.1f)
        {
            var id = new int[rows, cols];
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) id[r, c] = At(el(c, r), (c - (cols - 1) / 2f) * gap, (r - (rows - 1) / 2f) * gap);
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    if (c + 1 < cols) Bond(id[r, c], id[r, c + 1], 0);
                    if (r + 1 < rows) Bond(id[r, c], id[r + 1, c], 0);
                }
            return this;
        }
        public TraceMolecule Done() => m;
    }

    static (string, float, float, int) A(string el, float x, float y, int n = 1) => (el, x, y, n);
    static readonly string[] Benz = { "C", "C", "C", "C", "C", "C" };
    static readonly string[] Pyranose = { "O", "C", "C", "C", "C", "C" };
    static float Cos(float deg) => Mathf.Cos(deg * Mathf.Deg2Rad);
    static float Sin(float deg) => Mathf.Sin(deg * Mathf.Deg2Rad);

    static TraceMolecule Water()
    {
        var d = new Draw(false, true);
        int o = d.At("O", 0, 0);
        d.Chain(o, A("H", -0.8f, 0.6f));
        d.Chain(o, A("H", 0.8f, 0.6f));
        return d.Done();
    }
    static TraceMolecule Pair(string a, string b, int n)
    {
        var d = new Draw(false, true);
        d.Chain(-1, A(a, -0.6f, 0), A(b, 0.6f, 0, n));
        return d.Done();
    }
    static TraceMolecule Co2()
    {
        var d = new Draw(false, true);
        d.Chain(-1, A("O", -1.2f, 0), A("C", 0, 0, 2), A("O", 1.2f, 0, 2));
        return d.Done();
    }
    static TraceMolecule Methane()
    {
        var d = new Draw(false, true);
        int c = d.At("C", 0, 0);
        foreach (var (x, y) in new[] { (0f, -1f), (1f, 0f), (0f, 1f), (-1f, 0f) }) d.Chain(c, A("H", x, y));
        return d.Done();
    }
    static TraceMolecule Salt(string a, string b) => new Draw(true).Grid(4, 3, (c, r) => (c + r) % 2 == 1 ? b : a).Done();
    /// <summary>Un sustituyente en el ángulo del átomo k del anillo de piranosa (desde −30°), a <paramref name="r"/> del centro.</summary>
    static (float, float) Out(int k, float r = 1.9f) => (r * Cos(-30f + 60f * k), r * Sin(-30f + 60f * k));
    static TraceMolecule Glucose()
    {
        // β-D-glucopiranosa: el anillo O5–C1…C5, los OH de C1–C4 y C6 con su OH (sin dibujar los H).
        var d = new Draw();
        int[] ring = d.Ring(Pyranose, 0, 0, -30);
        foreach (int k in new[] { 1, 2, 3, 4 }) { var (x, y) = Out(k); d.Chain(ring[k], A("O", x, y)); }
        var (x6, y6) = Out(5);
        d.Chain(ring[5], A("C", x6, y6), A("O", x6 - 0.2f, y6 - 1));
        return d.Done();
    }
    static TraceMolecule Cellulose()
    {
        // Una unidad de glucosa de la cadena: el anillo, los OH de C2 y C3, C6 con su OH y el O que enlaza con la siguiente.
        var d = new Draw();
        int[] ring = d.Ring(Pyranose, 0, 0, -30);
        d.Chain(ring[1], A("O", 1.9f, 0.6f));
        var (x2, y2) = Out(2); d.Chain(ring[2], A("O", x2, y2));
        var (x3, y3) = Out(3); d.Chain(ring[3], A("O", x3, y3));
        var (x6, y6) = Out(5);
        d.Chain(ring[5], A("C", x6, y6), A("O", x6 - 0.2f, y6 - 1));
        return d.Done();
    }
    static TraceMolecule Dodecane()
    {
        var d = new Draw();
        var links = new (string, float, float, int)[12];
        for (int i = 0; i < 12; i++) links[i] = A("C", -4.8f + i * 0.87f, i % 2 == 0 ? -0.25f : 0.25f);
        d.Chain(-1, links);
        return d.Done();
    }
    static TraceMolecule Tea()
    {
        // Trietilaluminio dibujado como el monómero Al(C2H5)3 (líquido es el dímero Al2(C2H5)6).
        var d = new Draw();
        int al = d.At("Al", 0, 0);
        foreach (float deg in new[] { -90f, 30f, 150f })
            d.Chain(al, A("C", Cos(deg), Sin(deg)), A("C", Cos(deg) + 0.95f * Cos(deg + 30f), Sin(deg) + 0.95f * Sin(deg + 30f)));
        return d.Done();
    }
    static TraceMolecule N2o4()
    {
        var d = new Draw();
        int[] ab = d.Chain(-1, A("N", -0.7f, 0), A("N", 0.7f, 0));
        d.Chain(ab[0], A("O", -1.3f, -0.85f, 2));
        d.Chain(ab[0], A("O", -1.3f, 0.85f));
        d.Chain(ab[1], A("O", 1.3f, -0.85f, 2));
        d.Chain(ab[1], A("O", 1.3f, 0.85f));
        return d.Done();
    }
    static TraceMolecule Fluorescein()
    {
        // Xanteno (tres anillos fusionados, el O en el central), su OH y su =O, y el ácido benzoico bajo C9.
        var d = new Draw();
        float r3 = Mathf.Sqrt(3f);
        d.Ring(Benz, -r3, 0, -90, true);
        int[] mid = d.Ring(Pyranose, 0, 0, -90);
        d.Ring(Benz, r3, 0, -90, true);
        d.Chain(d.At("C", -r3 - r3 / 2f, 0.5f), A("O", -r3 - r3, 1));
        d.Chain(d.At("C", r3 + r3 / 2f, 0.5f), A("O", r3 + r3, 1, 2));
        int c9 = mid[3];
        int[] ph = d.Ring(Benz, 0, 2.7f, -90, true);
        d.Bond(c9, ph[0]);
        d.Chain(ph[1], A("C", 1.75f, 1.6f), A("O", 2.7f, 1.3f, 2));
        d.Chain(d.At("C", 1.75f, 1.6f), A("O", 1.85f, 0.6f));
        return d.Done();
    }
    static TraceMolecule Scopolamine()
    {
        // Ácido trópico (fenilo, CH, CH2OH y el C=O del éster) sobre la escopina (el anillo N-metilado con su puente epóxido).
        var d = new Draw();
        int[] ring = d.Ring(new[] { "C", "C", "C", "N", "C", "C" }, 3, 0, 180);
        int c3 = ring[0], c1 = ring[2], n8 = ring[3], c5 = ring[4];
        int[] c67 = d.Chain(c1, A("C", 4.9f, -0.75f), A("C", 4.9f, 0.75f));
        d.Bond(c67[1], c5);
        int oe = d.At("O", 5.75f, 0);
        d.Bond(c67[0], oe).Bond(c67[1], oe);
        d.Chain(n8, A("C", 3.95f, 1.3f));
        int co = d.Chain(c3, A("O", 1, 0), A("C", 0, 0))[1];
        d.Chain(co, A("O", 0, -1.1f, 2));
        int ca = d.Chain(co, A("C", -0.9f, 0.5f))[0];
        d.Chain(ca, A("C", -0.9f, 1.6f), A("O", -1.8f, 2.1f));
        int[] ph = d.Ring(Benz, -2.8f, 0, 0, true);
        d.Bond(ca, ph[0]);
        return d.Done();
    }
    static TraceMolecule Badge()
    {
        // Éter diglicidílico del bisfenol A: dos fenilos sobre C(CH3)2, cada uno con O–CH2 y su anillo epóxido.
        var d = new Draw();
        int c = d.At("C", 0, 0);
        d.Chain(c, A("C", 0, -1));
        d.Chain(c, A("C", 0, 1));
        foreach (int s in new[] { -1, 1 })
        {
            int[] ph = d.Ring(Benz, 2 * s, 0, s < 0 ? 0 : 180, true);
            d.Bond(c, ph[0]);
            int[] t = d.Chain(ph[3], A("O", 4 * s, 0), A("C", 4.9f * s, 0.5f), A("C", 5.8f * s, 0));
            int ca = t[2];
            int cb = d.Chain(ca, A("C", 6.7f * s, 0.4f))[0];
            int o = d.At("O", 6.45f * s, -0.55f);
            d.Bond(ca, o).Bond(cb, o);
        }
        return d.Done();
    }
    static TraceMolecule Pet()
    {
        // Una unidad de PET: –O–CH2–CH2–O–C(=O)–C6H4–C(=O)–.
        var d = new Draw();
        int[] ph = d.Ring(Benz, 0, 0, 0, true);
        int cl = d.Chain(ph[3], A("C", -2, 0))[0];
        d.Chain(cl, A("O", -2.5f, -0.9f, 2));
        int cr = d.Chain(ph[0], A("C", 2, 0))[0];
        d.Chain(cr, A("O", 2.5f, -0.9f, 2));
        d.Chain(cr, A("O", 2.9f, 0.5f), A("C", 3.9f, 0), A("C", 4.8f, 0.5f), A("O", 5.7f, 0));
        return d.Done();
    }
    static TraceMolecule CaCO3()
    {
        var d = new Draw(true);
        int c = d.At("C", 0.6f, 0);
        d.Chain(c, A("O", 0.6f, -1.1f, 2));
        int o = d.Chain(c, A("O", -0.35f, 0.55f))[0];
        d.Chain(c, A("O", 1.55f, 0.55f));
        d.Chain(o, A("Ca", -1.6f, -0.3f, 0));
        return d.Done();
    }
    static TraceMolecule Pyrite()
    {
        // Fe²⁺ y el par S–S (S2²⁻) de la red cúbica de la pirita.
        var d = new Draw(true);
        int fe = d.At("Fe", -0.9f, 0);
        int[] ss = d.Chain(-1, A("S", 0.45f, -0.55f), A("S", 0.45f, 0.55f));
        d.Bond(fe, ss[0], 0).Bond(fe, ss[1], 0);
        return d.Done();
    }
    static TraceMolecule Forsterite()
    {
        // El tetraedro SiO4 y sus dos Mg²⁺.
        var d = new Draw(true);
        int si = d.At("Si", 0, 0);
        var os = new List<int>();
        foreach (var (x, y) in new[] { (0f, -1.1f), (1.05f, 0.4f), (-1.05f, 0.4f), (0f, 1.1f) }) os.Add(d.Chain(si, A("O", x, y))[0]);
        d.Chain(os[2], A("Mg", -2.1f, -0.4f, 0));
        d.Chain(os[1], A("Mg", 2.1f, -0.4f, 0));
        return d.Done();
    }
    static TraceMolecule Lco()
    {
        // Capas de LiCoO2: una lámina de CoO2 (Co entre dos capas de O) con Li entre las láminas.
        var d = new Draw(true);
        int[] Row(string el, float y) { var r = new int[3]; for (int c = 0; c < 3; c++) r[c] = d.At(el, (c - 1) * 1.2f, y); return r; }
        int[] li = Row("Li", -1.6f), o1 = Row("O", -0.6f), co = Row("Co", 0), o2 = Row("O", 0.6f);
        for (int k = 0; k < 3; k++) { d.Bond(co[k], o1[k]).Bond(co[k], o2[k]); d.Bond(li[k], o1[k], 0); }
        return d.Done();
    }

    /// <summary>«#rrggbb» → color (a mano: sin llamadas al motor, para que las pruebas de lógica corran fuera de Unity).</summary>
    static Color H(string hex)
    {
        int v = Convert.ToInt32(hex.Substring(1, 6), 16);
        return new Color(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f, 1f);
    }
    static TraceCompound C(string id, string formula, string name, string pubchem, int cid, string real, string trail, string glow, string deep, TraceParticle p, TraceMolecule m) =>
        new TraceCompound { id = id, formula = formula, name = name, pubchemName = pubchem, cid = cid, real = real, trail = H(trail), glow = H(glow), deep = H(deep), particle = p, molecule = m };

    static TraceCompound[] _all;
    public static TraceCompound[] All => _all ?? (_all = new[]
    {
        C("agua", "H2O", "Agua", "Water", 962, "Líquido incoloro, sin olor ni sabor; azulado en mucho espesor", "#7fd6ff", "#c8f0ff", "#06243a", TraceParticle.Gotas, Water()),
        C("oxigeno", "O2", "Oxígeno", "Oxygen", 977, "Gas incoloro e inodoro; líquido, azul pálido", "#9fd2ff", "#e3f3ff", "#081a33", TraceParticle.Burbujas, Pair("O", "O", 2)),
        C("nitrogeno", "N2", "Nitrógeno", "Nitrogen", 947, "Gas incoloro e inodoro, el 78 % del aire", "#b9c4ff", "#eef0ff", "#0d1030", TraceParticle.Burbujas, Pair("N", "N", 3)),
        C("co2", "CO2", "Dióxido de carbono", "Carbon dioxide", 280, "Gas incoloro e inodoro", "#cfd8e3", "#ffffff", "#141a22", TraceParticle.Burbujas, Co2()),
        C("co", "CO", "Monóxido de carbono", "Carbon monoxide", 281, "Gas incoloro, inodoro y tóxico", "#a9aeb8", "#e0e2e6", "#16171b", TraceParticle.Humo, Pair("C", "O", 3)),
        C("metano", "CH4", "Metano", "Methane", 297, "Gas incoloro e inodoro; arde con llama azul", "#5aa8ff", "#d5ecff", "#050d26", TraceParticle.Llamas, Methane()),
        C("glucosa", "C6H12O6", "Glucosa", "D-Glucose", 5793, "Polvo cristalino blanco, dulce", "#fff3d6", "#ffffff", "#2a1f0f", TraceParticle.Polvo, Glucose()),
        C("celulosa", "(C6H10O5)n", "Celulosa", "Cellulose", 0, "Fibras o polvo blancos, sin olor (el papel)", "#f1e6cf", "#fffaf0", "#2b2418", TraceParticle.Fibras, Cellulose()),
        C("cloruro-plata", "AgCl", "Cloruro de plata", "Silver chloride", 24561, "Sólido cristalino blanco que se oscurece a la luz (cristales cúbicos)", "#e8eef5", "#ffffff", "#1a1e24", TraceParticle.Cristales, Salt("Ag", "Cl")),
        C("sal", "NaCl", "Cloruro de sodio (sal)", "Sodium chloride", 5234, "Cristales cúbicos blancos o incoloros", "#ffffff", "#e6f4ff", "#101824", TraceParticle.Cristales, Salt("Na", "Cl")),
        C("fluoresceina", "C20H12O5", "Fluoresceína", "Fluorescein", 16850, "Polvo rojo anaranjado; en el agua, verde fluorescente", "#7dff6a", "#e4ffb0", "#03230c", TraceParticle.Gotas, Fluorescein()),
        C("escopolamina", "C17H21NO4", "Escopolamina", "Scopolamine", 3000322, "Líquido viscoso incoloro; su bromhidrato, cristales blancos", "#d9c8ff", "#f6f0ff", "#160d2a", TraceParticle.Polvo, Scopolamine()),
        C("tetroxido", "N2O4", "Tetróxido de dinitrógeno", "Dinitrogen tetroxide", 25352, "Líquido o gas pardo rojizo (con NO₂), de olor picante", "#ff8a4c", "#ffd0a8", "#2a0e04", TraceParticle.Humo, N2o4()),
        C("epoxi", "C21H24O4", "Éter diglicidílico del bisfenol A (resina epoxi)", "Bisphenol A diglycidyl ether", 2286, "Líquido viscoso de incoloro a amarillo pálido", "#ffd24a", "#fff3b8", "#0b0b0b", TraceParticle.Fibras, Badge()),
        C("litio-cobalto", "LiCoO2", "Óxido de litio y cobalto", "Lithium cobalt oxide", 0, "Polvo gris azulado oscuro", "#4fc3ff", "#d2f1ff", "#06101c", TraceParticle.Chispas, Lco()),
        C("dodecano", "C12H26", "Dodecano (modelo del queroseno)", "Dodecane", 8182, "Líquido incoloro", "#ffc35a", "#fff0c4", "#241404", TraceParticle.Gotas, Dodecane()),
        C("forsterita", "Mg2SiO4", "Forsterita (olivino)", "Forsterite", 0, "Cristales verde oliva (el olivino), incoloros si son puros", "#a8c84a", "#e8f5b8", "#121804", TraceParticle.Cristales, Forsterite()),
        C("pet", "C10H8O4", "Poli(tereftalato de etileno), PET (una unidad)", "Polyethylene terephthalate", 0, "Sólido blanco o transparente; en fibra, el poliéster", "#f4f7ff", "#ffffff", "#141824", TraceParticle.Fibras, Pet()),
        C("trietilaluminio", "Al(C2H5)3", "Trietilaluminio (TEA)", "Triethylaluminum", 16682, "Líquido incoloro que arde solo en el aire; con trietilborano, llama verde", "#5dff8f", "#d0ffe0", "#021a0a", TraceParticle.Llamas, Tea()),
        C("pirita", "FeS2", "Pirita (disulfuro de hierro)", "Pyrite", 0, "Cristales cúbicos amarillo latón con brillo metálico", "#ffd76a", "#fff4c2", "#1c1404", TraceParticle.Cristales, Pyrite()),
        C("carbonato-calcio", "CaCO3", "Carbonato de calcio", "Calcium carbonate", 10112, "Polvo blanco o cristales incoloros (calcita); la cáscara del huevo", "#fff8ef", "#ffffff", "#1d1a16", TraceParticle.Polvo, CaCO3()),
    });

    public static TraceCompound Get(string id)
    {
        foreach (var c in All) if (c.id == id) return c;
        throw new ArgumentException($"Sin compuesto «{id}»");
    }

    /// <summary>Colores de los elementos para dibujar la molécula (CPK, como los colorean los químicos).</summary>
    public static readonly Dictionary<string, Color> ElementColor = new Dictionary<string, Color>
    {
        { "H", H("#ffffff") }, { "C", H("#5a5a5a") }, { "N", H("#3b5bff") }, { "O", H("#ff2d2d") }, { "Cl", H("#2fd33a") }, { "Na", H("#ab5cf2") },
        { "Ag", H("#c0c0c0") }, { "Ca", H("#3dff00") }, { "Fe", H("#e06633") }, { "S", H("#ffd52b") }, { "Si", H("#f0c8a0") }, { "Mg", H("#8aff00") },
        { "Li", H("#cc80ff") }, { "Co", H("#f090a0") }, { "Al", H("#bfa6a6") },
    };

    // ── Qué compuesto es cada reto del santuario 3 (CodeShip `aerial-sanctuary/data/retos-trazos.ts`) ──────────────────────────────
    static TraceRetoCompound R(string match, string compound, string why) => new TraceRetoCompound { match = match, compound = compound, why = why };

    /// <summary>`match` es el id de una tarea, o el principio de uno si acaba en «:» (los vuelos). Los ids son los de CodeShip; los retos del
    /// santuario 3 de aquí (lotes M9/M10) deben usar los mismos.</summary>
    public static readonly TraceRetoCompound[] Retos =
    {
        R("s3:puesto-1", "celulosa", "La selección es papel: la solicitud, los requisitos y la carpeta ante el tribunal; el papel es celulosa"),
        R("s3:puesto-2", "cloruro-plata", "Los electrodos del ECG son de plata y cloruro de plata (Ag/AgCl), los que se pegan para el electrocardiograma tumbada"),
        R("s3:puesto-3", "fluoresceina", "El tinte marcador del equipo de supervivencia en el agua: la fluoresceína tiñe el mar de verde para que la vean desde el aire"),
        R("s3:puesto-4", "oxigeno", "En la cámara hipobárica se prerrespira oxígeno y se aprende qué pasa sin él (hipoxia) al quitarse la máscara"),
        R("s3:puesto-5", "glucosa", "En la centrífuga la sangre baja a las piernas y el cerebro se queda sin oxígeno ni glucosa, su único combustible: así llega el G-LOC"),
        R("s3:puesto-6", "escopolamina", "Contra el mareo de las parábolas, la NASA da escopolamina a quien vuela en el avión de gravedad reducida"),
        R("s3:puesto-7", "agua", "La flotabilidad neutra es en agua: la piscina NBL de Houston, con el traje lastrado para no subir ni bajar"),
        R("s3:puesto-8", "tetroxido", "El oxidante hipergólico de los motores Draco de la Dragon y del motor de descenso del LM: el N₂O₄ arde al tocar su combustible"),
        R("s3:puesto-9", "epoxi", "Las vigas de Canadarm2 son de fibra de carbono en resina; el BADGE es la resina epoxi más común de esos compuestos (la del brazo no está publicada)"),
        R("s3:puesto-10", "litio-cobalto", "Los Rutherford del Electron mueven sus bombas con motores eléctricos y baterías de polímero de litio; el LiCoO₂ es el cátodo típico de esas baterías (Rocket Lab no publica su química)"),
        R("s3:puesto-11", "forsterita", "El olivino es el mineral más abundante de las condritas, los meteoritos más comunes que se recogen en el hielo azul"),
        R("s3:puesto-12", "co", "La regla de la zanja y la tienda con el hornillo encendido: ventilar, porque el monóxido de carbono no se ve ni se huele"),
        R("s3:puesto-13", "pet", "El traje es un tejido técnico; el poliéster (PET) es la fibra de base de esos tejidos (la composición del de SpaceX no está publicada)"),
        R("s3:lanzamiento-torre", "nitrogeno", "La cabina que se cierra en la sala blanca y se prueba de fugas va llena de aire como el de la Tierra: un 78 % de nitrógeno"),
        R("s3:lanzamiento-cuenta", "trietilaluminio", "En T−0 los Merlin se encienden con TEA-TEB: el trietilaluminio y el trietilborano arden solos al aire con el destello verde"),
        R("s3:lanzamiento-ascenso", "co2", "En el ascenso el queroseno arde con el oxígeno líquido y sale sobre todo CO₂ y agua por las toberas"),
        R("s3:lanzamiento-acople", "metano", "La cita es con la Starship, cuyos Raptor queman metano con oxígeno líquido"),
        R("s3-vuelo:", "dodecano", "El S-92 quema Jet A, un queroseno; el dodecano es su modelo químico de una sola molécula"),
        R("s3-colmenas-cerana", "glucosa", "Se mide la fuerza de la colonia por sus cuadros de cría y de miel: la miel es sobre todo glucosa y fructosa"),
        R("s3-transecto-mariposas", "celulosa", "El paseo de Pollard se apunta a mano: cada apolo contada en la hoja de campo, papel de celulosa"),
        R("s3-trampas-escarabajos", "sal", "Las trampas de caída llevan agua saturada de sal, que conserva a los escarabajos hasta la revisión"),
        // Los servicios del campus en la montaña hueca.
        R("s3-sueno", "oxigeno", "Para dormir bien, la habitación fresca y ventilada: aire con su oxígeno, sin CO₂ acumulado (en la ISS el CO₂ alto quita el sueño)"),
        R("s3-cata", "agua", "La comida espacial se rehidrata: la bolsa se llena con el agua que dice su etiqueta"),
        R("s3-cuarentena", "sal", "El suero fisiológico del médico de vuelo es agua con un 0,9 % de cloruro de sodio"),
        R("s3-clase-eclss", "metano", "El reactor Sabatier del soporte vital junta CO₂ e hidrógeno y da agua y metano"),
        R("s3-odf", "celulosa", "Los procedimientos del ODF se imprimen y se llevan en carpetas: papel, celulosa"),
        R("s3-guantera", "nitrogeno", "La guantera de las muestras se llena de nitrógeno seco para que la roca no se oxide ni se moje"),
        R("s3-moscas", "co2", "En el laboratorio de moscas se duermen con CO₂ para contarlas y pasarlas de vial"),
        R("s3-concentrado", "glucosa", "El concentrado que los atrae es jarabe de azúcar y miel: azúcares como la glucosa"),
        R("s3-educar", "glucosa", "Se les educa con un premio de agua azucarada, como a las abejas de von Frisch"),
        R("s3-colmena", "glucosa", "La miel que se revisa en la colmena es sobre todo glucosa y fructosa"),
        R("s3-veggie", "co2", "Las lechugas de Veggie toman el CO₂ del aire de la cabina para crecer"),
        R("s3-impresora", "pet", "El filamento de la impresora es un poliéster (PETG, de la familia del PET)"),
        R("s3-reunion", "celulosa", "En la reunión de los lunes se apuntan las tareas de la semana: papel, celulosa"),
    };

    /// <summary>El reto (fila de la tabla) de una tarea del santuario 3; null si no está (esa tarea sigue con la hoja de opciones).</summary>
    public static TraceRetoCompound? RetoFor(string choreId)
    {
        if (string.IsNullOrEmpty(choreId)) return null;
        foreach (var r in Retos) if (r.match.EndsWith(":") ? choreId.StartsWith(r.match, StringComparison.Ordinal) : choreId == r.match) return r;
        return null;
    }
    /// <summary>El compuesto que se dibuja para una tarea; null si no tiene (sigue con la hoja de opciones).</summary>
    public static TraceCompound ForChore(string choreId) { var r = RetoFor(choreId); return r == null ? null : Get(r.Value.compound); }
}
