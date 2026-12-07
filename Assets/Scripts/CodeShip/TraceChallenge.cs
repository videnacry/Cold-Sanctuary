using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// RETOS DE TRAZOS: dibujar con el dedo un compuesto químico real, glifo a glifo, como con una varita (PB-171 lote M11; CodeShip
/// `docs/design/retos-trazos.md`, módulo `src/modules/trazos/domain/*` en 85f426f). Lógica pura, sin escena: la geometría de los trazos,
/// la comprobación de un trazo (<see cref="StrokeTracker"/>), la fórmula → glifos (<see cref="TraceFormula"/>), dibujar una fórmula con
/// ayuda tras fallos (<see cref="TraceRun"/>) y los pasos del reto por glifo (<see cref="TraceSteps"/>). Los glifos están en
/// <c>TraceChallengeGlyphs.cs</c>, los compuestos en <c>TraceChallengeCompounds.cs</c> y la hoja en <c>TraceChallengeSheet.cs</c>.
/// Unidades: los glifos en em con y hacia abajo (0 arriba de la mayúscula, 1 la línea base, 0,42 la altura de la minúscula, 1,32 el pie
/// de una descendente); las mismas funciones sirven en píxeles de pantalla (IMGUI también tiene y hacia abajo).
/// Doc: docs/sistemas/retos-trazos.md.
/// </summary>
public static class TraceShape
{
    /// <summary>Puntos de un arco elíptico alrededor de (cx, cy); ángulos en grados, 0 a la derecha y 90 abajo (y hacia abajo): crecer gira
    /// en sentido horario en pantalla, decrecer en antihorario. Un punto cada ~12°.</summary>
    public static List<Vector2> Arc(float cx, float cy, float rx, float ry, float from, float to)
    {
        int n = Math.Max(2, Mathf.CeilToInt(Mathf.Abs(to - from) / 12f));
        var o = new List<Vector2>(n + 1);
        for (int i = 0; i <= n; i++)
        {
            float a = (from + (to - from) * i / n) * Mathf.Deg2Rad;
            o.Add(new Vector2(R4(cx + rx * Mathf.Cos(a)), R4(cy + ry * Mathf.Sin(a))));
        }
        return o;
    }
    static float R4(float v) => Mathf.Round(v * 1e4f) / 1e4f;

    public static float Length(IReadOnlyList<Vector2> line)
    {
        float s = 0f;
        for (int i = 1; i < line.Count; i++) s += Vector2.Distance(line[i - 1], line[i]);
        return s;
    }

    /// <summary>La polilínea remuestreada cada <paramref name="step"/> (con los extremos; al menos 2 puntos).</summary>
    public static List<Vector2> Resample(IReadOnlyList<Vector2> line, float step)
    {
        var o = new List<Vector2>();
        if (line.Count == 0) return o;
        Vector2 first = line[0];
        float total = Length(line);
        int n = Math.Max(1, Mathf.CeilToInt(total / Mathf.Max(step, 1e-9f)));
        o.Add(first);
        int seg = 1; float segStart = 0f;
        for (int i = 1; i <= n; i++)
        {
            float at = total * i / n;
            while (seg < line.Count - 1 && segStart + Vector2.Distance(line[seg - 1], line[seg]) < at)
            {
                segStart += Vector2.Distance(line[seg - 1], line[seg]);
                seg++;
            }
            Vector2 a = line[Math.Min(seg - 1, line.Count - 1)];
            Vector2 b = seg < line.Count ? line[seg] : a;
            float d = Vector2.Distance(a, b);
            float t = d > 0f ? Mathf.Min(1f, (at - segStart) / d) : 0f;
            o.Add(a + (b - a) * t);
        }
        if (o.Count < 2) o.Add(first);
        return o;
    }

    public static float ToSegment(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 d = b - a;
        float l2 = d.sqrMagnitude;
        float t = l2 > 0f ? Mathf.Clamp01(Vector2.Dot(p - a, d) / l2) : 0f;
        return Vector2.Distance(p, a + d * t);
    }

    public static float ToLine(Vector2 p, IReadOnlyList<Vector2> line)
    {
        if (line.Count == 1) return Vector2.Distance(p, line[0]);
        float best = float.PositiveInfinity;
        for (int i = 1; i < line.Count; i++) best = Mathf.Min(best, ToSegment(p, line[i - 1], line[i]));
        return best;
    }

    /// <summary>La caja de unas polilíneas.</summary>
    public static Rect Bounds(IEnumerable<IReadOnlyList<Vector2>> lines)
    {
        float x0 = float.PositiveInfinity, y0 = float.PositiveInfinity, x1 = float.NegativeInfinity, y1 = float.NegativeInfinity;
        foreach (var l in lines)
            foreach (var p in l) { x0 = Mathf.Min(x0, p.x); y0 = Mathf.Min(y0, p.y); x1 = Mathf.Max(x1, p.x); y1 = Mathf.Max(y1, p.y); }
        return Rect.MinMaxRect(x0, y0, x1, y1);
    }
}

/// <summary>Por qué no contó un trazo.</summary>
public enum TraceWhy { None, Inicio, Corto, Sentido, Fuera }

public struct TraceCheck
{
    public bool ok;
    /// <summary>Parte del trazo cubierta en orden (0–1).</summary>
    public float coverage;
    /// <summary>Parte del recorrido del dedo lejos de la línea (0–1).</summary>
    public float stray;
    public TraceWhy why;

    public static string WhyText(TraceWhy w) =>
        w == TraceWhy.Inicio ? "Empieza en el punto brillante" :
        w == TraceWhy.Corto ? "Te faltó parte del trazo: síguelo hasta el final" :
        w == TraceWhy.Sentido ? "Al revés: empieza en el punto y sigue la flecha" :
        w == TraceWhy.Fuera ? "Te saliste de la figura: más cerca de la línea" : "";
}

public struct TraceRules
{
    /// <summary>Parte del trazo que hay que cubrir (0 = la de serie, 0,85).</summary>
    public float need;
    /// <summary>Parte del recorrido que puede quedar lejos (más de 1,8 tolerancias) de la línea (0 = la de serie, 0,3).</summary>
    public float maxStray;
    public float Need => need > 0f ? need : StrokeTracker.NEED;
    public float MaxStray => maxStray > 0f ? maxStray : StrokeTracker.MAX_STRAY;
}

/// <summary>
/// SEGUIR UN TRAZO CON EL DEDO (retos-trazos.md §Comprobación). Trazo y dedo en las mismas unidades; <c>tol</c> es lo lejos que puede ir
/// el dedo de la línea (quien llama la fija según el tamaño del glifo en pantalla: 12 % de su alto, ≥ 18 px). El trazo se corta en
/// muestras cada media tolerancia y el dedo (densificado) las cubre EN ORDEN y desde el principio (se perdona un hueco de 1,5
/// tolerancias): al revés o desde la mitad no cuenta. Cuenta con ≥ 85 % cubierto y ≤ 30 % del recorrido lejos de la línea.
/// </summary>
public class StrokeTracker
{
    public const float NEED = 0.85f, MAX_STRAY = 0.3f;
    public readonly IReadOnlyList<Vector2> stroke;
    public readonly float tol;
    public readonly TraceRules rules;
    public readonly List<Vector2> samples;
    readonly List<Vector2> _path = new List<Vector2>();
    readonly int _window;
    readonly float _step;
    int _cursor, _hits;
    Vector2? _last;

    public StrokeTracker(IReadOnlyList<Vector2> stroke, float tol, TraceRules rules = default)
    {
        this.stroke = stroke; this.tol = tol; this.rules = rules;
        _step = tol / 2f;
        samples = TraceShape.Resample(stroke, _step);
        _window = Math.Max(3, Mathf.RoundToInt(1.5f * tol / _step));
    }

    /// <summary>Lo que lleva recorrido del trazo (0–1), para dibujarlo llenándose.</summary>
    public float Progress => (float)_cursor / samples.Count;
    public float Coverage => (float)_hits / samples.Count;
    /// <summary>El recorrido del dedo hasta ahora (densificado).</summary>
    public IReadOnlyList<Vector2> Trail => _path;

    /// <summary>El dedo en p. Devuelve el progreso.</summary>
    public float Add(Vector2 p)
    {
        Vector2? from = _last;
        _last = p;
        if (from == null) Visit(p);
        else
        {
            Vector2 f = from.Value;
            int n = Math.Max(1, Mathf.CeilToInt(Vector2.Distance(f, p) / (_step / 2f)));
            for (int i = 1; i <= n; i++) Visit(f + (p - f) * ((float)i / n));
        }
        return Progress;
    }

    void Visit(Vector2 q)
    {
        _path.Add(q);
        for (;;)
        {
            int found = -1, end = Math.Min(samples.Count, _cursor + _window);
            for (int j = _cursor; j < end; j++)
                if (Vector2.Distance(q, samples[j]) <= tol) { found = j; break; }
            if (found < 0) return;
            _hits++;
            _cursor = found + 1;
        }
    }

    /// <summary>El veredicto al levantar el dedo.</summary>
    public TraceCheck Finish()
    {
        float need = rules.Need;
        int far = 0;
        foreach (var q in _path) if (TraceShape.ToLine(q, stroke) > 1.8f * tol) far++;
        float stray = _path.Count > 0 ? (float)far / _path.Count : 1f;
        float coverage = Coverage;
        if (coverage >= need && stray <= rules.MaxStray) return new TraceCheck { ok = true, coverage = coverage, stray = stray };
        TraceWhy why = TraceWhy.Corto;
        if (coverage >= need) why = TraceWhy.Fuera;
        else if (_path.Count > 0 && TraceShape.Length(stroke) > 2f * tol)
        {
            var rev = new List<Vector2>(stroke); rev.Reverse();
            var back = new StrokeTracker(rev, tol);
            foreach (var q in _path) back.Add(q);
            if (back.Coverage >= need) why = TraceWhy.Sentido;
            else if (coverage < 0.2f && Vector2.Distance(_path[0], stroke[0]) > 1.5f * tol) why = TraceWhy.Inicio;
        }
        return new TraceCheck { ok = false, coverage = coverage, stray = stray, why = why };
    }

    /// <summary>Comprueba de una vez un recorrido entero contra un trazo.</summary>
    public static TraceCheck Check(IReadOnlyList<Vector2> stroke, IReadOnlyList<Vector2> path, float tol, TraceRules rules = default)
    {
        var t = new StrokeTracker(stroke, tol, rules);
        foreach (var p in path) t.Add(p);
        return t.Finish();
    }
}

/// <summary>
/// UNA FÓRMULA COMO GLIFOS que se dibujan de uno en uno: «C6H12O6», «Al(C2H5)3», «(C6H10O5)n», «SO4^2-». Los dígitos tras un símbolo o
/// un paréntesis son subíndices; tras «^», superíndices (la carga con «+» o «-»); una «n» justo tras «)» es el subíndice del polímero.
/// «-» se dibuja como el signo menos «−».
/// </summary>
public static class TraceFormula
{
    public enum Role { Base, Sub, Sup }
    public struct Glyph { public char ch; public Role role; }

    public static List<Glyph> Parse(string formula)
    {
        var o = new List<Glyph>();
        bool sup = false; char prev = '\0';
        foreach (char c in formula)
        {
            if (c == '^') { sup = true; continue; }
            if (c == ' ') continue;
            char ch = c == '-' ? '−' : c;
            Role role = Role.Base;
            if (sup) role = Role.Sup;
            else if (char.IsDigit(c)) role = Role.Sub;
            else if (c == 'n' && prev == ')') role = Role.Sub;
            o.Add(new Glyph { ch = ch, role = role });
            prev = c;
        }
        return o;
    }

    const string SubD = "₀₁₂₃₄₅₆₇₈₉", SupD = "⁰¹²³⁴⁵⁶⁷⁸⁹";

    /// <summary>La fórmula como texto con subíndices y superíndices Unicode (etiquetas).</summary>
    public static string Text(string formula)
    {
        var sb = new System.Text.StringBuilder();
        foreach (var g in Parse(formula))
        {
            if (g.role == Role.Sub) sb.Append(char.IsDigit(g.ch) ? SubD[g.ch - '0'] : g.ch == 'n' ? 'ₙ' : g.ch);
            else if (g.role == Role.Sup) sb.Append(char.IsDigit(g.ch) ? SupD[g.ch - '0'] : g.ch == '+' ? '⁺' : g.ch == '−' ? '⁻' : g.ch);
            else sb.Append(g.ch);
        }
        return sb.ToString();
    }

    /// <summary>Cuántos átomos de cada elemento tiene (paréntesis multiplicados; la «n» del polímero y la carga no cuentan).</summary>
    public static Dictionary<string, int> ElementCounts(string formula)
    {
        string body = formula.Split('^')[0];
        int i = 0;
        int Count()
        {
            int s = i;
            while (i < body.Length && char.IsDigit(body[i])) i++;
            if (i == s && i < body.Length && body[i] == 'n') { i++; return 1; }
            return i > s ? int.Parse(body.Substring(s, i - s)) : 1;
        }
        Dictionary<string, int> Group()
        {
            var o = new Dictionary<string, int>();
            void Add(string el, int n) => o[el] = (o.TryGetValue(el, out int k) ? k : 0) + n;
            while (i < body.Length)
            {
                char c = body[i];
                if (c == '(')
                {
                    i++;
                    var inner = Group();
                    int n = Count();
                    foreach (var kv in inner) Add(kv.Key, kv.Value * n);
                }
                else if (c == ')') { i++; return o; }
                else if (char.IsUpper(c))
                {
                    string el = c.ToString(); i++;
                    if (i < body.Length && char.IsLower(body[i]) && !(body[i] == 'n' && body[i - 1] == ')')) el += body[i++];
                    Add(el, Count());
                }
                else i++;
            }
            return o;
        }
        return Group();
    }
}

/// <summary>Qué pasó con el trazo entregado.</summary>
public enum TraceEvent { Trazo, Glifo, Compuesto, Repite }

/// <summary>
/// DIBUJAR UNA FÓRMULA, GLIFO A GLIFO: los trazos de cada glifo en orden; un trazo que no cuenta se repite (SIN vidas ni castigo), y tras
/// dos fallos en el mismo trazo la tolerancia crece ×1,4 (tras cuatro, ×1,8 con un 75 % de cobertura), para que nadie se atasque.
/// </summary>
public class TraceRun
{
    public readonly List<TraceFormula.Glyph> glyphs;
    readonly Func<char, TraceGlyph> _lookup;
    int _g, _s, _miss;
    /// <summary>Fallos en toda la fórmula (solo para el registro: no cuestan nada).</summary>
    public int Misses { get; private set; }

    public TraceRun(List<TraceFormula.Glyph> glyphs, Func<char, TraceGlyph> lookup)
    {
        if (glyphs == null || glyphs.Count == 0) throw new ArgumentException("Fórmula vacía");
        this.glyphs = glyphs; _lookup = lookup;
    }
    public TraceRun(string formula) : this(TraceFormula.Parse(formula), TraceGlyphs.Of) { }

    public int GlyphIndex => _g;
    public int StrokeIndex => _s;
    public bool Done => _g >= glyphs.Count;
    public TraceGlyph Glyph => _g < glyphs.Count ? _lookup(glyphs[_g].ch) : null;
    public IReadOnlyList<Vector2> Stroke => Glyph != null && _s < Glyph.strokes.Length ? Glyph.strokes[_s] : null;
    public int StrokeMisses => _miss;
    /// <summary>El factor de la tolerancia y las reglas del trazo de ahora (más anchas tras fallar).</summary>
    public float Widen => _miss >= 4 ? 1.8f : _miss >= 2 ? 1.4f : 1f;
    public TraceRules Rules => _miss >= 4 ? new TraceRules { need = 0.75f, maxStray = 0.4f } : default;

    /// <summary>El veredicto del trazo recién dibujado.</summary>
    public TraceEvent Submit(TraceCheck check)
    {
        if (Done) throw new InvalidOperationException("Fórmula terminada");
        if (!check.ok) { _miss++; Misses++; return TraceEvent.Repite; }
        _miss = 0;
        _s++;
        if (_s < Glyph.strokes.Length) return TraceEvent.Trazo;
        _s = 0;
        _g++;
        return Done ? TraceEvent.Compuesto : TraceEvent.Glifo;
    }
}

/// <summary>
/// LOS PASOS DEL RETO DIBUJADOS COMO FÓRMULA: un reto de N pasos dibujado con G glifos conserva sus pasos: al terminar el glifo i se dan
/// por hechos hasta ⌈(i+1)·N/G⌉, así que cada paso sigue lanzando su animación (beat(índice, parte); un paso de ordenar, todas sus partes).
/// </summary>
public static class TraceSteps
{
    public static int StepsUpTo(int glyph, int glyphs, int steps) => Math.Min(steps, (int)Math.Ceiling((double)(glyph + 1) * steps / glyphs));

    /// <summary>Las partes de cada paso de una tarea: los bloques de un reto de ordenar, 1 para los demás.</summary>
    public static int[] Parts(ChoreTemplate t)
    {
        if (t == null) return new int[0];
        var o = new int[t.exercises.Length];
        for (int i = 0; i < o.Length; i++) o[i] = t.exercises[i].kind == CodeExercise.Kind.Order ? Math.Max(1, t.exercises[i].solution.Length) : 1;
        return o;
    }

    /// <summary>Los golpes (paso, parte) que completa el glifo <paramref name="glyph"/> de <paramref name="glyphs"/>.</summary>
    public static List<(int step, int part)> GlyphBeats(IReadOnlyList<int> parts, int glyph, int glyphs)
    {
        int from = glyph > 0 ? StepsUpTo(glyph - 1, glyphs, parts.Count) : 0;
        int to = StepsUpTo(glyph, glyphs, parts.Count);
        var o = new List<(int, int)>();
        for (int i = from; i < to; i++) for (int p = 0; p < parts[i]; p++) o.Add((i, p));
        return o;
    }
}
