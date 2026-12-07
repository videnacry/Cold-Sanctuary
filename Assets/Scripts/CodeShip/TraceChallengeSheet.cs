using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// LA HOJA DEL RETO DE TRAZOS (IMGUI; CodeShip `ui/trace-view.ts`, retos-trazos.md §Qué es). Ocupa el sitio de la hoja de opciones (solo
/// se ven la hoja y la escena): arriba la fórmula entera con el glifo que toca resaltado; en grande ese glifo con su guía (el punto de
/// inicio numerado, la línea punteada que se va llenando, un punto que marca hacia dónde sigue) y el rastro del dedo como una varita, con
/// la paleta y las partículas del compuesto. Al terminar la fórmula aparece su molécula en 2D (los átomos uno a uno, luego los enlaces) y
/// el reto se cierra con éxito; «×» sale sin éxito. Dedo y ratón (los eventos de ratón de IMGUI; en la web el toque llega como ratón).
/// Los pasos del reto siguen sonando: al terminar el glifo i se dan por hechos los pasos hasta ⌈(i+1)·N/G⌉ (<see cref="TraceSteps"/>), y
/// cada uno llama a <c>beat(paso, parte)</c> para su animación. El pie dice «Pasos 2/5». Sin vidas: un trazo mal hecho se repite.
/// La abre quien tenga un reto con compuesto: <see cref="OpenForChore"/> (tabla del santuario 3) u <see cref="Open"/>. Pruebas:
/// <see cref="Ideal"/> (el trazo de ahora en px de pantalla) y <see cref="Feed"/> (entrega un recorrido como si fuera el dedo).
/// </summary>
public class TraceChallengeSheet : MonoBehaviour
{
    static TraceChallengeSheet _i;
    public static bool IsOpen => _i != null && _i._c != null;
    /// <summary>El compuesto que se está dibujando (null si ninguno).</summary>
    public static TraceCompound Current => IsOpen ? _i._c : null;
    public static TraceRun Run => IsOpen ? _i._run : null;

    TraceCompound _c;
    TraceRun _run;
    StrokeTracker _tracker;
    string _title = "", _why = "", _hint = "";
    int[] _parts = new int[0];
    int _stepsDone;
    Action<int, int> _beat;
    Action<bool> _done;
    int _openedFrame;
    float _closedAt = -1f;      // cuándo se terminó la fórmula (para la animación de la molécula)
    bool _laid, _dragging;
    float _em = 1f;             // píxeles por em del glifo grande
    Vector2 _origin;            // dónde cae el (0, 0) del glifo en pantalla
    readonly List<Particle> _ps = new List<Particle>();

    struct Particle { public Vector2 p, v; public float born, life, size; }

    static TraceChallengeSheet Get()
    {
        if (_i != null) return _i;
        var go = new GameObject("TraceChallengeSheet_AUTO");
        DontDestroyOnLoad(go);
        return _i = go.AddComponent<TraceChallengeSheet>();
    }

    /// <summary>Abre el reto: dibujar <paramref name="c"/>. <paramref name="parts"/> son las partes de cada paso (<see cref="TraceSteps.Parts"/>;
    /// vacío si no hay pasos). <paramref name="done"/> recibe true al terminar la fórmula o false si se sale con «×».</summary>
    public static void Open(string title, TraceCompound c, string why, int[] parts, Action<int, int> beat, Action<bool> done)
    {
        if (c == null) return;
        TraceChallengeSheet s = Get();
        if (s._c != null) s.Finish(false);
        s._c = c; s._run = new TraceRun(c.formula); s._tracker = null;
        s._title = title ?? c.name; s._why = why ?? ""; s._hint = "Sigue la figura con el dedo desde el punto 1";
        s._parts = parts ?? new int[0]; s._stepsDone = 0; s._beat = beat; s._done = done; s._closedAt = -1f; s._dragging = false; s._openedFrame = Time.frameCount;
        s._ps.Clear(); s._em = 300f; s._origin = Vector2.zero;   // (antes del primer dibujo: una escala realista para Feed)
        Debug.Log($"[Trazos] Abierto «{s._title}»: {c.Text} ({s._run.glyphs.Count} glifos, {s._parts.Length} pasos).");
    }

    /// <summary>Abre el reto de una tarea si la tabla le da compuesto (santuario 3). false si no: esa tarea sigue con la hoja de opciones.</summary>
    public static bool OpenForChore(ChoreTemplate t, Action<int, int> beat, Action<bool> done)
    {
        if (t == null) return false;
        var r = TraceCompounds.RetoFor(t.id);
        if (r == null) return false;
        Open(t.title, TraceCompounds.Get(r.Value.compound), r.Value.why, TraceSteps.Parts(t), beat, done);
        return true;
    }

    /// <summary>Sale sin terminar (como «×»).</summary>
    /// <summary>Sale: sin éxito si la fórmula está a medias; con éxito si ya se terminó (como CodeShip, que cierra solo al acabar).</summary>
    public static void Close() { if (IsOpen) _i.Finish(_i._run.Done); }

    void Finish(bool ok)
    {
        Action<bool> cb = _done;
        _c = null; _run = null; _tracker = null; _done = null; _beat = null; _dragging = false;
        Debug.Log($"[Trazos] Cerrado {(ok ? "con éxito" : "sin terminar")}.");
        cb?.Invoke(ok);
    }

    // ── El dedo ───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
    /// <summary>Tolerancia en px: el 12 % del alto del glifo en pantalla, al menos 18 px (≈ 30 px en un iPhone 13), ensanchada tras fallos.</summary>
    float Tol => Mathf.Max(CsUi.Px(18f), 0.12f * _em) * (_run != null ? _run.Widen : 1f);

    Vector2 ToScreen(Vector2 em) => _origin + em * _em;

    /// <summary>El trazo de ahora en px de pantalla (para pruebas: recorrerlo tal cual cuenta). Vacío si no hay reto o ya acabó.</summary>
    public static List<Vector2> Ideal()
    {
        var o = new List<Vector2>();
        if (!IsOpen || _i._run.Done) return o;
        foreach (var p in _i._run.Stroke) o.Add(_i.ToScreen(p));
        return o;
    }

    /// <summary>Entrega un recorrido entero del dedo (px de pantalla) como si se hubiera dibujado. Devuelve qué pasó.</summary>
    public static TraceEvent Feed(IReadOnlyList<Vector2> path)
    {
        if (!IsOpen || _i._run.Done || path == null || path.Count == 0) return TraceEvent.Repite;
        _i.Down(path[0]);
        for (int k = 1; k < path.Count; k++) _i.Move(path[k]);
        return _i.Up();
    }

    void Down(Vector2 p)
    {
        if (_run == null || _run.Done) return;
        _tracker = new StrokeTracker(Ideal(), Tol, _run.Rules);
        _tracker.Add(p);
        _dragging = true;
    }

    void Move(Vector2 p)
    {
        if (!_dragging || _tracker == null) return;
        _tracker.Add(p);
        Emit(p);
    }

    TraceEvent Up()
    {
        _dragging = false;
        if (_tracker == null || _run == null || _run.Done) return TraceEvent.Repite;
        TraceCheck check = _tracker.Finish();
        int g = _run.GlyphIndex;
        TraceEvent e = _run.Submit(check);
        _tracker = null;
        if (e == TraceEvent.Repite) _hint = "✗ " + TraceCheck.WhyText(check.why) + (_run.StrokeMisses >= 2 ? " (la guía es ahora más ancha)" : "");
        else _hint = e == TraceEvent.Trazo ? "✓ Ahora el trazo siguiente" : e == TraceEvent.Glifo ? "✓ ¡Bien! El glifo siguiente" : "✓ ¡Compuesto terminado!";
        if (e == TraceEvent.Glifo || e == TraceEvent.Compuesto)
        {
            TraceRun run = _run; TraceCompound c = _c; Action<int, int> beat = _beat;   // (un beat puede cerrar la hoja)
            if (e == TraceEvent.Compuesto) { _closedAt = Time.unscaledTime; Debug.Log($"[Trazos] {c.Text} terminado ({run.Misses} trazos repetidos)."); }
            foreach (var (step, part) in TraceSteps.GlyphBeats(_parts, g, run.glyphs.Count)) { _stepsDone = step + 1; beat?.Invoke(step, part); }
        }
        return e;
    }

    // ── Las partículas de la varita (el aspecto del compuesto) ──────────────────────────────────────────────────────────────────────────
    void Emit(Vector2 p)
    {
        if (_ps.Count > 160 || UnityEngine.Random.value > 0.5f) return;
        float u = CsUi.Px(1f), t = Time.unscaledTime;
        Vector2 v;
        switch (_c.particle)
        {
            case TraceParticle.Gotas: v = new Vector2(UnityEngine.Random.Range(-10f, 10f), 60f); break;          // caen
            case TraceParticle.Burbujas: v = new Vector2(UnityEngine.Random.Range(-12f, 12f), -50f); break;      // suben
            case TraceParticle.Llamas: v = new Vector2(UnityEngine.Random.Range(-8f, 8f), -80f); break;          // suben deprisa
            case TraceParticle.Humo: v = new Vector2(UnityEngine.Random.Range(-20f, 20f), -20f); break;          // se esparce
            case TraceParticle.Chispas: v = UnityEngine.Random.insideUnitCircle * 120f; break;                   // saltan
            case TraceParticle.Polvo: v = new Vector2(UnityEngine.Random.Range(-6f, 6f), 15f); break;            // cae despacio
            default: v = UnityEngine.Random.insideUnitCircle * 8f; break;                                        // cristales y fibras: quietos
        }
        float size = _c.particle == TraceParticle.Humo ? 9f : _c.particle == TraceParticle.Cristales ? 7f : _c.particle == TraceParticle.Polvo ? 3f : 5f;
        _ps.Add(new Particle { p = p, v = v * u, born = t, life = _c.particle == TraceParticle.Humo ? 1.4f : 0.9f, size = size * u });
    }

    // ── El dibujo ─────────────────────────────────────────────────────────────────────────────────────────────────────────────────────
    static void Dot(Vector2 c, float size, Color col)
    {
        Color was = GUI.color; GUI.color = col;
        GUI.DrawTexture(new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size), Texture2D.whiteTexture);
        GUI.color = was;
    }
    /// <summary>Una línea de cubitos (el estilo de cubos del juego), cada <paramref name="gap"/> px.</summary>
    static void Line(Vector2 a, Vector2 b, float size, Color col, float gap)
    {
        int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / gap));
        for (int k = 0; k <= n; k++) Dot(Vector2.Lerp(a, b, (float)k / n), size, col);
    }
    static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

    void OnGUI()
    {
        if (!CsUi.Draw(ref _laid, IsOpen)) return;
        CsTheme.Use();
        GUI.depth = -900;
        Rect inner = CsUi.SheetFrame(true);
        float y = inner.y;
        string where = $"Dibuja {_c.name}: {_c.Text}";
        if (CsUi.SheetHead(inner, ref y, _title, where) == 0) { Finish(_run.Done); return; }

        // La fórmula, con el glifo que toca resaltado y los hechos en el color del rastro.
        var sb = new System.Text.StringBuilder();
        string text = _c.Text;
        for (int k = 0; k < text.Length && k < _run.glyphs.Count; k++)
        {
            string ch = text[k].ToString();
            if (_run.Done || k < _run.GlyphIndex) sb.Append($"<color=#{Hex(_c.trail)}>{ch}</color>");
            else if (k == _run.GlyphIndex) sb.Append($"<b><color=#{Hex(_c.glow)}><size={CsUi.Fs(30f)}>{ch}</size></color></b>");
            else sb.Append($"<color=#6a7488>{ch}</color>");
        }
        var big = new GUIStyle(CsUi.Body) { fontSize = CsUi.Fs(24f), richText = true, alignment = TextAnchor.MiddleCenter };
        float fh = CsUi.Px(40f);
        GUI.Label(new Rect(inner.x, y, inner.width, fh), sb.ToString(), big);
        y += fh + CsUi.Px(4f);

        float foot = CsUi.Px(46f);
        var area = new Rect(inner.x, y, inner.width, Mathf.Max(CsUi.Px(80f), inner.yMax - y - foot));
        Color was = GUI.color; GUI.color = new Color(_c.deep.r, _c.deep.g, _c.deep.b, 0.85f);
        GUI.DrawTexture(area, Texture2D.whiteTexture); GUI.color = was;

        if (_run.Done) DrawMolecule(area);
        else DrawGlyph(area);
        DrawParticles();

        // El pie: la pista y los pasos.
        var small = new GUIStyle(CsUi.Body) { richText = true, wordWrap = true, fontSize = CsUi.Fs(14f) };
        string steps = _parts.Length > 0 ? $"   ·   Pasos {_stepsDone}/{_parts.Length}" : "";
        string foottext = _run.Done ? $"<b>{_c.name}</b> — {_c.real}. {_why}" : $"{_hint}{steps}";
        GUI.Label(new Rect(inner.x, area.yMax + CsUi.Px(4f), inner.width - (_run.Done ? CsUi.Px(110f) : 0f), foot), foottext, small);
        if (_run.Done && Time.unscaledTime - _closedAt > 0.6f &&
            GUI.Button(new Rect(inner.xMax - CsUi.Px(100f), area.yMax + CsUi.Px(4f), CsUi.Px(100f), CsUi.Touch), "Hecho ✓")) { Finish(true); return; }

        if (!_run.Done) HandleInput(area);
    }

    void HandleInput(Rect area)
    {
        Event e = Event.current;
        if (e.type == EventType.MouseDown && area.Contains(e.mousePosition)) { Down(e.mousePosition); e.Use(); }
        else if (e.type == EventType.MouseDrag && _dragging) { Move(e.mousePosition); e.Use(); }
        else if (e.type == EventType.MouseUp && _dragging) { Up(); e.Use(); }
    }

    void DrawGlyph(Rect area)
    {
        TraceGlyph g = _run.Glyph;
        // El glifo grande: su caja de 1,32 em de alto (con la descendente) centrada en el recuadro.
        _em = Mathf.Min(area.height * 0.85f / 1.32f, area.width * 0.8f / Mathf.Max(0.5f, g.width));
        _origin = new Vector2(area.center.x - g.width * _em * 0.5f, area.y + (area.height - 1.32f * _em) * 0.5f);
        float u = CsUi.Px(1f);
        // La línea base y la altura de la minúscula, tenues.
        Color rule = new Color(1f, 1f, 1f, 0.08f);
        Line(ToScreen(new Vector2(-0.2f, 1f)), ToScreen(new Vector2(g.width + 0.2f, 1f)), 2f * u, rule, 6f * u);
        Line(ToScreen(new Vector2(-0.2f, 0.42f)), ToScreen(new Vector2(g.width + 0.2f, 0.42f)), 2f * u, rule, 10f * u);

        for (int s = 0; s < g.strokes.Length; s++)
        {
            var st = g.strokes[s];
            bool done = s < _run.StrokeIndex, now = s == _run.StrokeIndex;
            Color c = done ? _c.trail : now ? new Color(1f, 1f, 1f, 0.55f) : new Color(1f, 1f, 1f, 0.18f);
            float filled = now && _tracker != null ? _tracker.Progress : 0f;
            float total = TraceShape.Length(st), run = 0f;
            for (int k = 1; k < st.Count; k++)
            {
                float seg = Vector2.Distance(st[k - 1], st[k]);
                bool lit = now && total > 0f && (run + seg * 0.5f) / total <= filled;
                Line(ToScreen(st[k - 1]), ToScreen(st[k]), (done || lit ? 7f : 4f) * u, lit ? _c.glow : c, (done || lit ? 4f : 9f) * u);
                run += seg;
            }
            if (st.Count == 1) Dot(ToScreen(st[0]), 7f * u, c);
            if (now)
            {
                // El punto de inicio, numerado, y un punto más adelante que marca el sentido.
                Vector2 a = ToScreen(st[0]);
                float pulse = 1f + 0.15f * Mathf.Sin(Time.unscaledTime * 6f);
                Dot(a, 22f * u * pulse, _c.glow);
                var num = new GUIStyle(CsUi.Body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = CsUi.Fs(13f) };
                num.normal.textColor = _c.deep;
                GUI.Label(new Rect(a.x - 11f * u, a.y - 11f * u, 22f * u, 22f * u), (s + 1).ToString(), num);
                var along = TraceShape.Resample(st, Mathf.Max(0.05f, total * 0.18f));
                if (along.Count > 1) Dot(ToScreen(along[1]), 10f * u, new Color(_c.glow.r, _c.glow.g, _c.glow.b, 0.7f));
            }
        }
        // El rastro del dedo: la varita.
        if (_tracker != null)
        {
            var tr = _tracker.Trail;
            for (int k = Mathf.Max(0, tr.Count - 400); k < tr.Count; k += 2) { Dot(tr[k], 9f * u, new Color(_c.glow.r, _c.glow.g, _c.glow.b, 0.35f)); Dot(tr[k], 5f * u, _c.trail); }
        }
    }

    void DrawParticles()
    {
        if (Event.current.type != EventType.Repaint) return;
        float t = Time.unscaledTime;
        for (int k = _ps.Count - 1; k >= 0; k--)
        {
            Particle p = _ps[k];
            float age = t - p.born;
            if (age > p.life) { _ps.RemoveAt(k); continue; }
            float f = 1f - age / p.life;
            Vector2 at = p.p + p.v * age;
            float size = _c.particle == TraceParticle.Humo ? p.size * (1f + age * 2f) : p.size;
            Color c = _c.particle == TraceParticle.Humo ? new Color(_c.trail.r, _c.trail.g, _c.trail.b, 0.35f * f) : new Color(_c.glow.r, _c.glow.g, _c.glow.b, f);
            if (_c.particle == TraceParticle.Fibras) Line(at, at + new Vector2(p.size * 2f, p.size), 2f * CsUi.Px(1f), c, 2f * CsUi.Px(1f));
            else Dot(at, size, c);
        }
    }

    /// <summary>La molécula (o el trozo de red) en 2D: los átomos aparecen uno a uno y luego se enlazan (colores CPK).</summary>
    void DrawMolecule(Rect area)
    {
        TraceMolecule m = _c.molecule;
        if (m.atoms.Count == 0) return;
        float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
        foreach (var a in m.atoms) { x0 = Mathf.Min(x0, a.x); y0 = Mathf.Min(y0, a.y); x1 = Mathf.Max(x1, a.x); y1 = Mathf.Max(y1, a.y); }
        float s = Mathf.Min(area.width * 0.8f / Mathf.Max(1f, x1 - x0), area.height * 0.75f / Mathf.Max(1f, y1 - y0));
        s = Mathf.Min(s, CsUi.Px(70f));
        Vector2 c0 = new Vector2((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
        Vector2 P(TraceAtom a) => area.center + (new Vector2(a.x, a.y) - c0) * s;
        float age = Time.unscaledTime - _closedAt;
        int shown = Mathf.Min(m.atoms.Count, Mathf.FloorToInt(age / 0.06f) + 1);
        float u = CsUi.Px(1f);
        if (shown >= m.atoms.Count)
            foreach (var b in m.bonds)
            {
                Vector2 a = P(m.atoms[b.a]), z = P(m.atoms[b.b]);
                if (b.n == 0) { Line(a, z, 3f * u, new Color(1f, 1f, 1f, 0.35f), 9f * u); continue; }
                Vector2 nrm = new Vector2(-(z - a).y, (z - a).x).normalized * 4f * u;
                for (int k = 0; k < b.n; k++) { Vector2 off = nrm * (k - (b.n - 1) * 0.5f); Line(a + off, z + off, 3f * u, new Color(0.85f, 0.85f, 0.9f), 3f * u); }
            }
        var lab = new GUIStyle(CsUi.Body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, fontSize = CsUi.Fs(12f) };
        for (int k = 0; k < shown; k++)
        {
            TraceAtom a = m.atoms[k];
            Color col = TraceCompounds.ElementColor.TryGetValue(a.el, out Color cc) ? cc : Color.white;
            float r = (a.el == "H" ? 14f : 22f) * u;
            Vector2 p = P(a);
            Dot(p, r, col);
            lab.normal.textColor = col.grayscale > 0.6f ? Color.black : Color.white;
            GUI.Label(new Rect(p.x - r, p.y - r * 0.5f, 2f * r, r), a.el, lab);
        }
        GUI.Label(new Rect(area.x, area.y + CsUi.Px(6f), area.width, CsUi.Px(24f)),
            $"<color=#{Hex(_c.glow)}>{(m.lattice ? "Un trozo de su red" : m.withH ? "Su molécula" : "Su molécula (sin los H, como la dibujan los químicos)")}</color>",
            new GUIStyle(CsUi.Body) { richText = true, alignment = TextAnchor.UpperCenter, fontSize = CsUi.Fs(13f) });
    }

    void Update()
    {
        if (!IsOpen || Time.frameCount == _openedFrame) return;
        if (GameKeys.UiKeyDown(KeyCode.Escape)) { Close(); return; }
        if (!_run.Done) return;
        float since = Time.unscaledTime - _closedAt;
        // Terminada: Intro o «Hecho ✓» cierran ya; si no, se cierra sola con éxito a los 2,6 s (CodeShip trace-view).
        if ((since > 0.6f && (GameKeys.UiKeyDown(KeyCode.Return) || GameKeys.UiKeyDown(KeyCode.KeypadEnter))) || since > AutoClose) Finish(true);
    }

    /// <summary>Segundos que se ve la molécula antes de cerrarse sola con éxito.</summary>
    public const float AutoClose = 2.6f;
}
