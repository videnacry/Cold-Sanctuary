using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// EL GRIMORIO (2026-11-20, Berón: «para los hechizos vamos a hacer una prueba del sistema móvil: agregamos el botón de grimorio, debe
/// mostrar una modal con todos los hechizos existentes y se lanzan con los retos de código»). Es la forma de lanzar hechizos sin teclado:
/// «Todos» del modo hechizos (inicio en el mando, 0 en el teclado; antes R/F8, ver abajo) abre una ventana con TODOS los hechizos del lanzador (<see cref="SpellConsole.Catalog"/>),
/// los de prueba aparte; al tocar uno se abre su RETO DE CÓDIGO en la hoja de CodeShip (<see cref="CodeChallengeSheet"/>) y, al acertarlo,
/// se lanza (<see cref="SpellConsole.CastFromUi"/>) con sus parámetros por defecto y el destino que sugiere el interés del poseído
/// (<see cref="SpellConsole.LineFor"/>). Los que el poseído no ha aprendido se ven, apagados. El reto lo fabrica <see cref="SpellChallenge"/>:
/// ordenar las piezas de la llamada si tiene parámetros, o elegir la línea buena si no. Tema: <see cref="CsTheme"/>. docs/sistemas/mandos-tactiles.md §5.
/// </summary>
///
/// (2026-12-07, PB-171 lote M6, portado de CodeShip T23, docs/design/grimorio.md) EL CONMUTADOR: Berón, «lo que imagino es que podemos tener
/// un toggle que podría ser un botón al tope bajo de la pantalla y en medio de los pads, y reemplaza los controles actuales por los botones
/// de hechizos». El botón del centro abajo, entre los joysticks (o F8), pone el MANDO EN MODO HECHIZOS (<see cref="PadMode"/>): los seis
/// botones de la derecha (X, A, B, Y, R, ZR) pasan a ser los hechizos que conoce, en el orden del lanzador (teclado numérico 1–6); ◄ ► de la cruceta
/// (o RePág/AvPág) pasan la página; inicio («Todos») abre la ventana con todos, también los no aprendidos. Los joysticks y lo demás siguen
/// igual. Tocar un hechizo abre su reto, como antes. Otro toque (o F8) devuelve el mando. Se cierra solo al cambiar de escena.
/// docs/sistemas/grimorio-y-marchas.md.
public class Grimorio : MonoBehaviour
{
    public const KeyCode ToggleKey = KeyCode.F8;   // libre: F1–F7 son el HUD y las ventanas, F10 la pausa

    // ── EL MODO HECHIZOS DEL MANDO (PB-171 M6) ──
    /// <summary>¿El mando está en modo hechizos? (el botón del centro o F8)</summary>
    public static bool PadMode { get; private set; }
    /// <summary>La página de hechizos que se ve (de <see cref="Slots"/> en <see cref="Slots"/>).</summary>
    public static int Page { get; private set; }
    /// <summary>Cuántos hechizos caben en el mando a la vez: los seis botones de la derecha.</summary>
    public const int Slots = 6;
    public static readonly JoyConMap.Pad[] SlotPads = { JoyConMap.Pad.X, JoyConMap.Pad.A, JoyConMap.Pad.B, JoyConMap.Pad.Y, JoyConMap.Pad.R, JoyConMap.Pad.ZR };

    static List<string> _known = new List<string>();
    static float _knownAt = -10f;
    /// <summary>Los hechizos del juego que el poseído conoce, en el orden del lanzador (sin los de prueba). Se recalcula cada medio segundo
    /// como mucho: saber a quién se posee busca en la escena (regla 10: nada de FindObjects por fotograma).</summary>
    public static List<string> Known()
    {
        if (Time.unscaledTime - _knownAt < 0.5f && _knownAt >= 0f) return _known;
        _knownAt = Time.unscaledTime;
        var l = new List<string>();
        if (SpellConsole.HasPossessed)
            foreach (var e in SpellConsole.Catalog) if (!SpellConsole.AdminSpells.Contains(e.name) && SpellConsole.PlayerKnows(e.name)) l.Add(e.name);
        return _known = l;
    }
    /// <summary>Que la próxima lectura de <see cref="Known"/> la recalcule (al abrir el modo; si no, cada 0,5 s).</summary>
    public static void Refresh() => _knownAt = -10f;
    /// <summary>Cuántas páginas hay (al menos una).</summary>
    public static int Pages(int count) => Mathf.Max(1, (count + Slots - 1) / Slots);
    /// <summary>El hechizo del hueco <paramref name="slot"/> (0–5) en la página <paramref name="page"/>, o null si está vacío. Pura.</summary>
    public static string SlotSpell(IList<string> known, int page, int slot)
    {
        int i = page * Slots + slot;
        return slot >= 0 && slot < Slots && i >= 0 && i < known.Count ? known[i] : null;
    }
    /// <summary>El hueco de un botón del mando (−1 si no es de hechizo).</summary>
    public static int SlotOf(JoyConMap.Pad p) => System.Array.IndexOf(SlotPads, p);

    public static void TogglePad() { PadMode = !PadMode; Page = 0; Refresh(); Debug.Log($"[Grimorio] mando {(PadMode ? "en modo hechizos" : "normal")}"); }
    public static void ClosePad() { PadMode = false; Page = 0; }
    /// <summary>Pasa la página (±1), dando la vuelta.</summary>
    public static void PageShift(int dir)
    {
        int n = Pages(Known().Count);
        Page = ((Page + (dir > 0 ? 1 : -1)) % n + n) % n;
    }
    /// <summary>Lanza el hechizo de un hueco (abre su reto). false si el hueco está vacío.</summary>
    public static bool ChooseSlot(int slot)
    {
        string spell = SlotSpell(Known(), Page, slot);
        return spell != null && Choose(spell);
    }

    void OnEnable() => UnityEngine.SceneManagement.SceneManager.activeSceneChanged += OnScene;
    void OnDisable() => UnityEngine.SceneManagement.SceneManager.activeSceneChanged -= OnScene;
    static void OnScene(UnityEngine.SceneManagement.Scene a, UnityEngine.SceneManagement.Scene b) { ClosePad(); Close(); }
    static Grimorio _i;
    public static bool IsOpen => _i != null && _i._open;
    /// <summary>(pruebas) Sustituye al lanzador: recibe la línea y devuelve la respuesta. null = el lanzador de verdad.</summary>
    public static Func<string, string> CastHook;
    /// <summary>La última línea lanzada desde el Grimorio y lo que contestó (pruebas y HUD).</summary>
    public static string LastLine, LastAnswer;

    bool _open, _menuWasOpen;
    int _openedFrame;
    Vector2 _scroll;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() => Ensure();

    public static Grimorio Ensure()
    {
        if (_i != null) return _i;
        _i = FindAnyObjectByType<Grimorio>();
        if (_i != null) return _i;
        var go = new GameObject("Grimorio_AUTO");
        DontDestroyOnLoad(go);
        return _i = go.AddComponent<Grimorio>();
    }

    public static void Toggle() { if (IsOpen) Close(); else Open(); }

    public static void Open()
    {
        Grimorio g = Ensure();
        if (g._open) return;
        g._open = true; g._openedFrame = Time.frameCount; g._scroll = Vector2.zero;
        g._menuWasOpen = GameKeys.MenuOpen;
        GameKeys.MenuOpen = true;   // el teclado y el mando del juego, mudos mientras se elige (los toques llegan a la ventana)
    }

    public static void Close()
    {
        if (_i == null || !_i._open) return;
        _i._open = false;
        GameKeys.MenuOpen = _i._menuWasOpen;
    }

    void Update()
    {
        if (ColdSanctuary.TestRunner.Running && CastHook == null) return;   // (las pruebas lo abren a mano)
        if (_open)
        {
            if (Time.frameCount != _openedFrame && (GameKeys.UiKeyDown(ToggleKey) || GameKeys.UiKeyDown(KeyCode.Escape))) Close();
            return;
        }
        if (CodeChallengeSheet.IsOpen) return;
        // F8 (o el botón del centro del mando, que pulsa F8): el mando en modo hechizos y vuelta.
        if (GameKeys.GetKeyDown(ToggleKey)) { TogglePad(); return; }
        if (!PadMode) return;
        // El teclado numérico (los números de arriba son de CombatAbilityBar y GuardBoard: pulsar 1 lanzaría las dos cosas).
        for (int k = 0; k < Slots; k++) if (GameKeys.GetKeyDown(KeyCode.Keypad1 + k)) { ChooseSlot(k); return; }
        if (GameKeys.GetKeyDown(KeyCode.Keypad0)) { Open(); return; }   // «Todos»: la ventana con todos
        if (GameKeys.GetKeyDown(KeyCode.PageUp)) PageShift(-1);
        if (GameKeys.GetKeyDown(KeyCode.PageDown)) PageShift(1);
    }

    /// <summary>Elige un hechizo: cierra la ventana y abre su reto; al acertarlo, se lanza.</summary>
    public static bool Choose(string spell)
    {
        if (!SpellConsole.PlayerKnows(spell)) return false;
        Close();
        string line = SpellConsole.LineFor(spell);
        CodeExercise ex = SpellChallenge.For(spell, line);
        CodeChallengeSheet.Open(ex, a =>
        {
            if (!ex.IsCorrect(a)) return false;
            LastLine = line;
            LastAnswer = CastHook != null ? CastHook(line) : SpellConsole.CastFromUi(line);
            ex.explain = $"Lanzado: <b>{line}</b>. {LastAnswer}";   // la hoja lo enseña al acertar
            return true;
        });
        return true;
    }

    bool _laid;

    GUIStyle _bar;

    // Sin mando táctil (escritorio), el modo hechizos se ve como una barra abajo en el centro: «1 Nombre · 2 Nombre…».
    void DrawPadBar()
    {
        if (Event.current.type != EventType.Repaint || TouchControls.Showing || CsUi.ModalOpen) return;
        if (_bar == null) { _bar = new GUIStyle(GUI.skin.box) { richText = true, fontSize = 13, alignment = TextAnchor.MiddleCenter, wordWrap = true }; _bar.normal.textColor = Color.white; }
        List<string> known = Known();
        var parts = new List<string>();
        for (int k = 0; k < Slots; k++) { string sp = SlotSpell(known, Page, k); if (sp != null) parts.Add($"<b>Num{k + 1}</b> {sp}"); }
        string text = known.Count == 0 ? "Grimorio vacío: aún no conoces hechizos" : string.Join("  ·  ", parts);
        text += $"   <color=#c9a7ff>pág. {Page + 1}/{Pages(known.Count)} (RePág/AvPág) · Num0 Todos · F8 Mando</color>";
        float w = Mathf.Min(Screen.width - 24f, 760f);
        GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 64f, w, 46f), text, _bar);
    }

    void OnGUI()
    {
        if (PadMode && !_open) DrawPadBar();
        if (!CsUi.Draw(ref _laid, _open)) return;
        CsTheme.Use();
        GUI.depth = -1400;
        // (2026-11-20, PB-169) La hoja de CodeShip (CsUi.SheetFrame: abajo en vertical, a la derecha en horizontal; la escena se ve):
        // cabecera en versalitas con su ✕, y cada hechizo una fila con «Lanzar» (o apagada con por qué).
        Rect inner = CsUi.SheetFrame();
        float y = inner.y;
        if (CsUi.SheetHead(inner, ref y, "Grimorio", SpellConsole.HasPossessed
            ? "Toca «Lanzar» y resuelve su reto de código. Los apagados aún no los has aprendido."
            : "<color=#ffb347>No manejas a nadie ahora mismo: los hechizos no se pueden lanzar.</color>") == 0) { Close(); return; }

        var game = new List<(string name, string template)>();
        var admin = new List<(string name, string template)>();
        foreach (var e in SpellConsole.Catalog) (SpellConsole.AdminSpells.Contains(e.name) ? admin : game).Add(e);
        GUILayout.BeginArea(new Rect(inner.x, y, inner.width, inner.yMax - y));
        _scroll = GUILayout.BeginScrollView(_scroll);
        string chosen = Section("Hechizos", game), chosenAdmin = Section("De prueba (administrador)", admin);   // las dos siempre (GUILayout)
        GUILayout.EndScrollView();
        GUILayout.EndArea();
        if ((chosen ?? chosenAdmin) != null) Choose(chosen ?? chosenAdmin);   // después de cerrar los grupos del dibujo
    }

    static string Section(string title, List<(string name, string template)> list)
    {
        if (list.Count == 0) return null;
        CsUi.SectionLabel(title);
        bool can = SpellConsole.HasPossessed;
        string hit = null;
        foreach (var e in list)
        {
            bool known = SpellConsole.PlayerKnows(e.name);
            if (CsUi.Row(e.name, e.template, known ? null : "⊘ Aún no aprendido", "Lanzar", known && can)) hit = e.name;
        }
        return hit;
    }
}

/// <summary>
/// EL RETO DE CÓDIGO DE UN HECHIZO (Grimorio, docs/sistemas/mandos-tactiles.md §5). Lógica pura: de la línea que se va a lanzar fabrica un
/// <see cref="CodeExercise"/>. Con parámetros: ORDENAR las tres piezas de la llamada (nombre y paréntesis, el objeto de parámetros, el
/// cierre) con una pieza trampa. Sin parámetros: ELEGIR la línea bien escrita entre cuatro. Cada pieza tiene su cara en pseudocódigo y en JS.
/// </summary>
public static class SpellChallenge
{
    public static CodeExercise For(string spell, string line)
    {
        int p = line.IndexOf('(');
        string args = p >= 0 ? line.Substring(p + 1, Mathf.Max(0, line.LastIndexOf(')') - p - 1)).Trim() : "";
        if (args.Length > 0)
        {
            return new CodeExercise
            {
                id = "hechizo-" + spell, kind = CodeExercise.Kind.Order, concept = 1, skill = CodeSkill.Completar,
                idea = $"Un hechizo es una llamada: su nombre, sus parámetros entre llaves y el cierre.",
                question = $"Ordena las piezas para lanzar «{spell}».",
                blocks = new[]
                {
                    new CodeBlock { id = "nombre", pseudo = $"lanzar «{spell}» con…", js = spell + "(" },
                    new CodeBlock { id = "parametros", pseudo = "estos parámetros: " + Pseudo(args), js = args, indent = 1 },
                    new CodeBlock { id = "cierre", pseudo = "fin del hechizo", js = ")" },
                    new CodeBlock { id = "trampa", pseudo = "fin con corchete (mal cerrado)", js = "]" },
                },
                solution = new[] { "nombre", "parametros", "cierre" },
                source = "SpellConsole (el lanzador de hechizos de Cold Sanctuary)",
            };
        }
        string good = spell + "()";
        var opts = new List<string> { good, spell + "[]", spell + "(", "()" + spell };
        int rot = Mathf.Abs(spell.GetHashCode() % opts.Count);   // dónde cae la buena (fijo por hechizo dentro de una sesión)
        var rotated = new string[opts.Count];
        for (int i = 0; i < opts.Count; i++) rotated[(i + rot) % opts.Count] = opts[i];
        return new CodeExercise
        {
            id = "hechizo-" + spell, kind = CodeExercise.Kind.Choice, concept = 1, skill = CodeSkill.Reparar,
            idea = "Un hechizo sin parámetros se lanza igual: su nombre y los paréntesis vacíos.",
            question = $"¿Qué línea lanza «{spell}»?",
            blocks = new[] { new CodeBlock { id = "orden", pseudo = $"lanzar «{spell}» sin parámetros", js = "// " + spell + " sin parámetros" } },
            options = rotated, correct = rot,
            source = "SpellConsole (el lanzador de hechizos de Cold Sanctuary)",
        };
    }

    /// <summary>«{destiny:"Marilia", amount:20}» → «destiny = Marilia, amount = 20».</summary>
    static string Pseudo(string args)
    {
        string a = args.Trim().TrimStart('{').TrimEnd('}');
        var parts = new List<string>();
        foreach (string kv in a.Split(','))
        {
            int c = kv.IndexOf(':');
            parts.Add(c > 0 ? $"{kv.Substring(0, c).Trim()} = {kv.Substring(c + 1).Trim().Trim('"')}" : kv.Trim());
        }
        return string.Join(", ", parts);
    }

    /// <summary>La respuesta buena (pruebas).</summary>
    public static CodeAnswer Answer(CodeExercise ex) => ex.kind == CodeExercise.Kind.Order ? CodeAnswer.Order(ex.solution) : CodeAnswer.Choice(ex.correct);
}
