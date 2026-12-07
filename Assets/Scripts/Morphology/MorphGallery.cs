using System.Collections.Generic;
using System.Text;
using UnityEngine;

/// <summary>
/// LA GALERÍA DE MORFOLOGÍA Y CONDUCTAS (lote M7; `morfologia-galeria.ts` de CodeShip). Una especie a la vez, a 2 m de
/// largo, en el centro: ◀ ▶ cambian de especie (solo las que pasan los FILTROS: santuario, plan corporal y categoría de
/// conducta); «Gestos» enseña sus gestos (andar, volar, nadar, comer, alerta, calma, correr, planear, cernirse, trepar);
/// «Conductas (n)» la fila de sus conductas, con la escena entera (MorphBehaviourStage) y el rótulo del momento;
/// «Huesos» marca cada articulación; «Ficha» lista sus medidas con su etiqueta [real]/[supuesto], o, en una conducta, su
/// descripción, fuente, reparto (papel, qué es, tamaño y fuente) y momentos. La cámara gira alrededor con el botón
/// izquierdo (o las flechas) y se acerca con la rueda (o +/−). En cada insecto adulto, «Insecto-humano» lo pone erguido
/// (lote M8, MorphHumanoid) con sus tareas en una fila (las de yoga en azul); «Insecto» lo devuelve. Escena: Tools/Cold Sanctuary/Build Galería de morfología.
/// Prueba: [TEST] Morfologia en la consola al empezar (cuenta especies, huesos y conductas, y pone cada pose una vez).
/// </summary>
public class MorphGallery : MonoBehaviour
{
    public string speciesId = "oso-polar";
    public float length = 2f;
    public int sanctuary;           // 0 = todos
    public string plan = "";        // "" = todos
    public string category = "";    // "" = todas
    public bool selfTest = true;

    MorphFigure _fig;
    MorphBehaviourStage _stage;
    string _gesture = "calma", _behaviour;
    bool _joints, _sheet, _showBehaviours, _showFilters, _human;
    string _task = "tadasana";
    List<MorphLibrary.Species> _list = new List<MorphLibrary.Species>();
    Camera _cam;
    float _yaw = 35f, _pitch = 18f, _dist = 6f;
    Vector3 _focus = Vector3.up;
    Vector2 _scroll;
    static readonly string[] Gestures = { "andar", "volar", "nadar", "comer", "alerta", "calma", "correr", "planear", "cernirse", "trepar" };
    static readonly string[] Plans = { "", "insecto", "insecto-fase", "cuadrupedo", "ave", "cetaceo", "pinnipedo", "cefalopodo" };

    void Start()
    {
        _cam = Camera.main;
        if (selfTest) SelfTest();
        Refilter();
        Show(speciesId);
    }

    /// <summary>[TEST] La librería se lee entera y cada especie hace cada gesto y cada conducta sin fallar.</summary>
    void SelfTest()
    {
        int bones = 0, poses = 0, bad = 0;
        foreach (var s in MorphLibrary.All)
        {
            bones += s.skeleton.Length;
            foreach (var g in Gestures)
            {
                var p = MorphGestures.Pose(s, g, 0.37f); poses++;
                foreach (var v in p.rot.Values) if (float.IsNaN(v.x + v.y + v.z)) bad++;
            }
        }
        int acts = 0;
        foreach (var c in MorphBehaviours.All) foreach (var a in c.cast)
            {
                if (a.shape != null) continue;
                var s = MorphLibrary.Get(a.species ?? c.species);
                if (s == null) { bad++; Debug.LogWarning($"[TEST] Morfologia: {c.species}/{c.id} reparto {a.id} sin especie {a.species}"); continue; }
                foreach (var st in a.steps) if (st.action != null) { MorphActions.PoseAction(s, st.action, 0.5f); acts++; }
            }
        Debug.Log($"[TEST] Morfologia {(bad == 0 ? "PASS" : "FAIL")}: {MorphLibrary.All.Count} especies, {bones} huesos, {poses} poses de gesto, {MorphBehaviours.All.Count} conductas, {acts} acciones, {bad} fallos");
    }

    void Refilter()
    {
        _list = MorphBehaviours.Filter(sanctuary, plan, category);
        if (_list.Count == 0) _list = new List<MorphLibrary.Species>(MorphLibrary.All);
        // Si la especie a la vista ya no pasa los filtros, se enseña la primera que pasa.
        if (_fig != null && !_list.Exists(x => x.id == speciesId)) { _showBehaviours = false; Show(_list[0].id); }
    }

    void Clear()
    {
        if (_fig) Destroy(_fig.gameObject);
        if (_stage) Destroy(_stage.gameObject);
        _fig = null; _stage = null;
    }

    public void Show(string id)
    {
        Clear();
        var s = MorphLibrary.Get(id) ?? (_list.Count > 0 ? _list[0] : null);
        if (s == null) return;
        speciesId = s.id; _behaviour = null;
        var human = _human ? MorphLibrary.HumanoidOf(s.id) : null;
        if (human == null) _human = false;
        _fig = MorphFigure.Create(human ?? s, transform, length);
        _gesture = MorphGestures.GestureOf(s, _gesture);   // el que tiene (o el más cercano): su botón queda marcado
        _fig.gesture = _gesture;
        if (human != null) { _fig.task = _task; _fig.exactTasks = true; }   // el insecto-humano hace su tarea (yoga, andar, coger…)
        _fig.ShowJoints(_joints);
        Frame(new Vector3(0f, length * 0.4f, 0f), length * 2.6f);
    }

    public void ShowBehaviour(string id)
    {
        Clear();
        _stage = MorphBehaviourStage.Create(speciesId, id, transform, length);
        if (_stage == null) { Show(speciesId); return; }
        _behaviour = id;
        var b = _stage.Box;
        Frame(b.center, Mathf.Max(b.extents.magnitude * 2.2f, length * 2.5f));
    }

    void Frame(Vector3 center, float dist) { _focus = transform.TransformPoint(center); _dist = dist; }

    void Step(int d)
    {
        if (_list.Count == 0) return;
        int i = _list.FindIndex(x => x.id == speciesId);
        i = ((i < 0 ? 0 : i + d) % _list.Count + _list.Count) % _list.Count;
        Show(_list[i].id);
    }

    void Update()
    {
        if (Input.GetMouseButton(0) && !OverGui()) { _yaw += Input.GetAxis("Mouse X") * 4f; _pitch = Mathf.Clamp(_pitch - Input.GetAxis("Mouse Y") * 4f, -10f, 85f); }
        if (Input.GetKey(KeyCode.LeftArrow)) _yaw -= 60f * Time.deltaTime;
        if (Input.GetKey(KeyCode.RightArrow)) _yaw += 60f * Time.deltaTime;
        if (Input.GetKey(KeyCode.UpArrow)) _pitch = Mathf.Min(85f, _pitch + 40f * Time.deltaTime);
        if (Input.GetKey(KeyCode.DownArrow)) _pitch = Mathf.Max(-10f, _pitch - 40f * Time.deltaTime);
        float wheel = Input.mouseScrollDelta.y + (Input.GetKey(KeyCode.Equals) || Input.GetKey(KeyCode.KeypadPlus) ? 0.1f : 0f) - (Input.GetKey(KeyCode.Minus) || Input.GetKey(KeyCode.KeypadMinus) ? 0.1f : 0f);
        _dist = Mathf.Clamp(_dist * (1f - wheel * 0.1f), 0.5f, 200f);
        if (Input.GetKeyDown(KeyCode.PageDown)) Step(1);
        if (Input.GetKeyDown(KeyCode.PageUp)) Step(-1);
        if (_cam == null) _cam = Camera.main;
        if (_cam != null)
        {
            Vector3 f = _focus;
            // Al volar, la cámara sigue la altura del cuerpo.
            if (_fig != null) f.y = transform.position.y + length * 0.4f + _fig.transform.GetChild(0).localPosition.y * _fig.Scale;
            _cam.transform.position = f + Quaternion.Euler(_pitch, _yaw, 0f) * new Vector3(0f, 0f, -_dist);
            _cam.transform.LookAt(f);
        }
    }

    bool OverGui() { Vector2 m = Input.mousePosition; m.y = Screen.height - m.y; return m.x < 450f; }

    void OnGUI()
    {
        var s = MorphLibrary.Get(speciesId);
        if (s == null) return;
        GUILayout.BeginArea(new Rect(10, 10, 430, Screen.height - 20));
        _scroll = GUILayout.BeginScrollView(_scroll);
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("◀", GUILayout.Width(44), GUILayout.Height(44))) Step(-1);
        GUILayout.Label($"<b>{s.name}</b>\n<i>{s.latin}</i> · santuario {s.sanctuary} · {s.plan} · {s.Length:0.###} m", new GUIStyle(GUI.skin.label) { richText = true, wordWrap = true });
        if (GUILayout.Button("▶", GUILayout.Width(44), GUILayout.Height(44))) Step(1);
        GUILayout.EndHorizontal();

        var bs = MorphBehaviours.Of(s.id);
        GUILayout.BeginHorizontal();
        if (GUILayout.Toggle(!_showBehaviours, "Gestos", "Button", GUILayout.Height(32)) && _showBehaviours) { _showBehaviours = false; Show(s.id); }
        if (GUILayout.Toggle(_showBehaviours, $"Conductas ({bs.Count})", "Button", GUILayout.Height(32)) && !_showBehaviours) _showBehaviours = true;
        if (GUILayout.Toggle(_joints, "Huesos", "Button", GUILayout.Height(32)) != _joints) { _joints = !_joints; if (_fig) _fig.ShowJoints(_joints); }
        _sheet = GUILayout.Toggle(_sheet, "Ficha", "Button", GUILayout.Height(32));
        _showFilters = GUILayout.Toggle(_showFilters, "Filtros", "Button", GUILayout.Height(32));
        GUILayout.EndHorizontal();
        // El insecto-humano erguido (lote M8): dos piernas y cuatro brazos con mano.
        if (MorphLibrary.HumanoidOf(s.id) != null && GUILayout.Button(_human ? "Insecto" : "Insecto-humano", GUILayout.Height(32)))
        { _human = !_human; _showBehaviours = false; Show(s.id); }

        if (_showFilters) Filters();

        if (!_showBehaviours && _human) Tasks();
        else if (!_showBehaviours)
        {
            GUILayout.BeginHorizontal();
            int n = 0;
            foreach (var g in Gestures)
            {
                if (!s.move.Has(g)) continue;
                if (n++ % 5 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                if (GUILayout.Toggle(_gesture == g, MorphBehaviours.GestureNames[g], "Button", GUILayout.Height(32)) && _gesture != g) { _gesture = g; if (_fig) _fig.gesture = g; }
            }
            GUILayout.EndHorizontal();
        }
        else
        {
            foreach (var b in bs)
            {
                var cat = MorphBehaviours.CategoryOf(b.category);
                if (!string.IsNullOrEmpty(category) && !b.In(category)) continue;
                if (GUILayout.Toggle(_behaviour == b.id, $"{b.name}  ·  {(cat != null ? cat.name : b.category)}", "Button", GUILayout.MinHeight(30)) && _behaviour != b.id) ShowBehaviour(b.id);
            }
            if (_stage != null && !string.IsNullOrEmpty(_stage.Moment)) GUILayout.Box(_stage.Moment);
        }

        if (_sheet) GUILayout.Label(_stage != null ? BehaviourSheet(_stage.Behaviour) : _human && _fig != null ? SpeciesSheet(_fig.Species) + TaskSheet(_task) : SpeciesSheet(s), new GUIStyle(GUI.skin.box) { wordWrap = true, alignment = TextAnchor.UpperLeft, richText = true });
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }

    /// <summary>La fila de tareas del insecto-humano: las de yoga en azul.</summary>
    void Tasks()
    {
        GUILayout.BeginHorizontal();
        int n = 0;
        Color bg = GUI.backgroundColor;
        foreach (var t in MorphHumanoid.Tasks)
        {
            if (n++ % 4 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
            GUI.backgroundColor = t.IsYoga ? new Color(0.45f, 0.65f, 1f) : bg;
            if (GUILayout.Toggle(_task == t.id, t.shortName, "Button", GUILayout.Height(32)) && _task != t.id) { _task = t.id; if (_fig) _fig.task = t.id; }
        }
        GUI.backgroundColor = bg;
        GUILayout.EndHorizontal();
        var cur = MorphHumanoid.TaskOf(_task);
        if (cur != null) GUILayout.Box($"{cur.name}: {cur.does}");
    }

    static string TaskSheet(string id)
    {
        var t = MorphHumanoid.TaskOf(id);
        return t == null ? "" : $"<b>Tarea: {t.name}</b> ({(t.IsYoga ? "yoga" : "tarea")}, apoyo {t.support})\n{t.does}\n{Tag(t.source)} {t.source.text}\n";
    }

    void Filters()
    {
        GUILayout.BeginHorizontal();
        foreach (int sv in new[] { 0, 1, 3 }) if (GUILayout.Toggle(sanctuary == sv, sv == 0 ? "Todos" : $"Santuario {sv}", "Button") && sanctuary != sv) { sanctuary = sv; Refilter(); }
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        for (int i = 0; i < Plans.Length; i++)
        {
            if (i == 4) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
            if (GUILayout.Toggle(plan == Plans[i], Plans[i] == "" ? "Todo plan" : Plans[i], "Button") && plan != Plans[i]) { plan = Plans[i]; Refilter(); }
        }
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if (GUILayout.Toggle(category == "", "Toda conducta", "Button") && category != "") { category = ""; Refilter(); }
        int k = 1;
        foreach (var c in MorphBehaviours.Categories)
        {
            if (k++ % 4 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
            if (GUILayout.Toggle(category == c.id, c.name, "Button") && category != c.id) { category = c.id; Refilter(); }
        }
        GUILayout.EndHorizontal();
        GUILayout.Label($"{_list.Count} especies pasan los filtros");
    }

    static string Tag(MorphLibrary.Source s) => s.IsReal ? "<color=#7fd17f>[real]</color>" : "<color=#e0b060>[supuesto]</color>";

    static string SpeciesSheet(MorphLibrary.Species s)
    {
        var sb = new StringBuilder();
        sb.Append($"<b>{s.name}</b> ({s.latin}), {s.where}. Largo {s.Length:0.####} m {Tag(s.length.source)} {s.length.source.text}\n");
        if (s.phase != null) sb.Append($"Fase: {s.phase.stage} ({s.phase.type}) de {s.phase.of}; metamorfosis {s.phase.development}.\n");
        sb.Append($"{s.skeleton.Length} huesos. Marcha: {s.move.gait.text}. Come: {s.move.eats.text}\n");
        foreach (var m in s.measures) sb.Append($"• {m.what} {Tag(m.source)} {m.source.text}\n");
        return sb.ToString();
    }

    static string BehaviourSheet(MorphBehaviours.Behaviour c)
    {
        var sb = new StringBuilder();
        var cat = MorphBehaviours.CategoryOf(c.category);
        sb.Append($"<b>{c.name}</b> · {(cat != null ? cat.name : c.category)} · {c.medium} · {c.duration:0} s\n{c.describe}\n{Tag(c.source)} {c.source.text}\n");
        if (c.pending != null) sb.Append($"Pendiente: {c.pending}\n");
        sb.Append("<b>Reparto</b>\n");
        foreach (var a in c.cast)
        {
            string what = a.shape ?? MorphLibrary.Get(a.species ?? c.species)?.name ?? a.species;
            sb.Append($"• {a.role}: {a.label ?? what}{(a.hasSize ? $", {a.size:0.###} largos" : "")}{(a.hasSizeSource ? $" {Tag(a.sizeSource)} {a.sizeSource.text}" : "")}\n");
        }
        if (c.moments.Count > 0) { sb.Append("<b>Momentos</b>\n"); foreach (var m in c.moments) sb.Append($"{m.t:0} s: {m.text}\n"); }
        return sb.ToString();
    }
}
