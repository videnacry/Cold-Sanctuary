using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// EL PULPO GIGANTE EN LA ESCENA DEL SANTUARIO 1 (PB-171 lote M2, docs/fauna/pulpo-gigante.md; portado de CodeShip <c>sanctuary-one.ts</c>,
/// <c>adapters/three/s1-pulpo.ts</c> y <c>s1-pulpo-huevo.ts</c>, 85f426f). Un componente en la escena (lo coloca el probador junto al globo de
/// agua, lote M12/F5; sin globo asignado, el huevo está donde está este objeto):
///  · EL HUEVO del globo (<see cref="GiantOctopus.LookAt"/>): corre con los minutos del ajuste (<see cref="eggMinutes"/>), pasa sus estadios, nace
///    el manto primero, baja a chorro hasta la boquilla y sale al mar; entonces NACE UN MIEMBRO (<see cref="AnimalMemberStore.Born"/>) y el globo
///    queda vacío UNA HORA REAL. Sin colisionadores: nunca queda una caja invisible.
///  · LOS MIEMBROS vivos (<see cref="AnimalMemberStore.Alive"/>), cada uno con su cuerpo de cubos de su edad (<see cref="GiantOctopusBody"/>) y su día
///    (<see cref="AnimalMember.SegmentAt(AnimalMember.Species, float)"/>): duerme en la guarida, aprende junto al globo, hace guardia por el mar,
///    da de comer a orcas y focas, revisa los edificios-árbol por turnos (<see cref="GiantOctopus.TreeAt"/>). La jornada la lleva el plan del día
///    (<see cref="WorkRoster.AnimalDay"/>): no ocupa horas de personas.
///  · ENSEÑAR: cerca de uno que no duerme y aún no sabe todo, el botón «Enseñar al pulpo…» abre su siguiente lección como misión de retos
///    (<see cref="CodeChallengeSheet.OpenRun"/>); hecha, la aprende (<see cref="AnimalMemberStore.Learn"/>). Mientras, el pulpo responde a su modo.
/// </summary>
public class GiantOctopusDirector : MonoBehaviour
{
    [Header("El globo y el mar (los pone el probador; F5/M12)")]
    [Tooltip("El centro del huevo dentro del globo de agua")] public Transform globe;
    [Tooltip("Ancho del globo por la barriga (m): el recién nacido mide 0,4 de él")] public float globeAcross = 120f;
    [Tooltip("La salida de la boquilla, bajo el globo: allí sale al mar")] public Transform nozzle;
    [Tooltip("Su guarida, bajo el globo (duerme)")] public Transform den;
    [Tooltip("El centro del mar entre los casquetes (guardia)")] public Transform sea;
    public float seaRadius = 150f;
    [Tooltip("Donde da de comer a orcas y focas")] public Transform feeding;
    [Tooltip("Los troncos de los edificios-árbol que revisa por turnos")] public Transform[] trees = new Transform[0];
    [Tooltip("La superficie del mar (y)")] public float waterY = 0f;

    [Header("Ajustes")]
    [Tooltip("Minutos reales del huevo hasta nacer (CodeShip: 1, 3, 10 o 120)")] public float eggMinutes = 3f;
    [Tooltip("Velocidad máxima nadando (m/s; es enorme)")] public float swimSpeed = 25f;

    const string EggKey = "cs_pulpo_huevo";
    float _k;
    float _saveAt;
    GiantOctopusBody _embryo;
    Transform _eggRoot, _yolk, _cap;
    readonly Transform[] _chorion = new Transform[4];
    readonly Dictionary<int, GiantOctopusBody> _bodies = new Dictionary<int, GiantOctopusBody>();
    readonly List<AnimalMember> _alive = new List<AnimalMember>();
    Transform _player; float _playerRetry;
    AnimalMember _near, _teaching;
    GiantOctopusLessons.Lesson _lesson;

    static TimeController TC => TimeController.timeController;
    float Now => TC != null ? AnimalMember.Now(TC.Day, TC.Hour) : 0f;
    float Hour => TC != null ? TC.Hour : 12f;
    Vector3 EggAt => globe != null ? globe.position : transform.position;
    float Hatchling => globeAcross * GiantOctopus.HatchlingOfGlobe;

    void Awake()
    {
        AnimalMemberStore.Register(GiantOctopus.Species);
        if (!ColdSanctuary.TestRunner.Running) _k = PlayerPrefs.GetFloat(EggKey, 0f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        float before = _k;
        _k = GiantOctopus.Advance(_k, dt, Mathf.Max(0.1f, eggMinutes));
        if (before < GiantOctopus.Gone && _k >= GiantOctopus.Gone) { Hatched(); SaveEgg(); }
        DrawEgg();
        if (Time.unscaledTime > _saveAt) SaveEgg();
        Members(dt);
    }

    /// <summary>Guarda el reloj del huevo (cada 5 s y al nacer: <see cref="AnimalMemberStore.Born"/> ya guardó al miembro, y si el juego se cerrara antes,
    /// el mismo huevo volvería a nacer y saldría un pulpo repetido).</summary>
    void SaveEgg()
    {
        _saveAt = Time.unscaledTime + 5f;
        if (ColdSanctuary.TestRunner.Running) return;
        PlayerPrefs.SetFloat(EggKey, _k);
        PlayerPrefs.Save();
    }

    /// <summary>Ha salido por la boquilla: ya es un miembro del santuario.</summary>
    void Hatched()
    {
        AnimalMember m = AnimalMemberStore.Born(GiantOctopus.Id, Now);
        Debug.Log($"[Pulpo] El pulpo n.º {m.n} ha salido al mar por la boquilla: aprenderá como un bebé ({GiantOctopusLessons.All.Length} lecciones). El globo, vacío una hora.");
    }

    // ── EL HUEVO ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

    void DrawEgg()
    {
        GiantOctopus.Look l = GiantOctopus.LookAt(_k);
        bool empty = _k >= GiantOctopus.Gone;
        if (_eggRoot == null) BuildEgg();
        _eggRoot.gameObject.SetActive(!empty);
        if (empty) return;
        float H = Hatchling, len = GiantOctopus.EggLength * H, wid = GiantOctopus.EggWidth * H;
        _eggRoot.position = EggAt;
        // El corion: cuatro aristas (opacas) que se desvanecen tras nacer; cuelga del pedúnculo, arriba.
        for (int i = 0; i < 4; i++)
        {
            _chorion[i].gameObject.SetActive(l.chorion > 0.02f);
            float sx = i % 2 == 0 ? 1 : -1, sz = i < 2 ? 1 : -1;
            _chorion[i].localPosition = new Vector3(sx * wid * 0.5f, 0, sz * wid * 0.5f);
            _chorion[i].localScale = new Vector3(0.03f * H, len * l.chorion, 0.03f * H);
        }
        _yolk.gameObject.SetActive(l.yolk > 0.01f);
        _yolk.localScale = new Vector3(l.yolkW, l.yolk * 0.8f, l.yolkW) * H;
        _yolk.localPosition = new Vector3(0, -len * 0.5f + l.yolk * H * 0.4f, 0);
        _cap.gameObject.SetActive(l.cap > 0.01f);
        _cap.localScale = new Vector3(l.cap, 0.05f, l.cap) * H;
        _cap.localPosition = new Vector3(0, -Mathf.Cos(l.capPole) * (l.yolk * H * 0.45f), 0);

        _embryo.gameObject.SetActive(l.body);
        if (!l.body) return;
        float ml = H * GiantOctopus.MlNewborn * GiantOctopus.ProportionsAt(l.days).ml;
        _embryo.Shape(l.days, ml);
        _embryo.curl = l.curl;
        _embryo.pose = l.jet > 0.5f ? GiantOctopusBody.Pose.Jet : GiantOctopusBody.Pose.Folded;
        // Antes de la segunda inversión, el manto hacia el pedúnculo (arriba); después, hacia abajo: nace por abajo, el manto primero.
        Quaternion flip = Quaternion.Euler(180f * l.turn, 0, 0);
        _embryo.transform.localRotation = flip;
        float straight = GiantOctopus.StraightLength(GiantOctopus.ProportionsAt(l.days)) * ml;
        Vector3 inEgg = new Vector3(0, Mathf.Lerp(-straight * 0.5f, straight * 0.5f, l.turn), 0);
        Vector3 outEgg = inEgg + Vector3.down * len * l.@out;
        Vector3 toNozzle = nozzle != null ? _eggRoot.InverseTransformPoint(nozzle.position) : new Vector3(0, -globeAcross * 0.6f, 0);
        Vector3 pos = Vector3.Lerp(outEgg, toNozzle, l.down) + Vector3.down * H * l.nozzle;
        _embryo.transform.localPosition = pos;
    }

    void BuildEgg()
    {
        _eggRoot = new GameObject("Pulpo_Huevo").transform;
        _eggRoot.SetParent(transform, false);
        Material shell = CheapMaterials.Opaque(new Color(0.9f, 0.9f, 0.82f), "Pulpo");
        for (int i = 0; i < 4; i++) _chorion[i] = Prim("Corion", shell);
        _yolk = Prim("Vitelo", CheapMaterials.Opaque(new Color(0.95f, 0.78f, 0.35f), "Pulpo"));
        _cap = Prim("Blastodisco", CheapMaterials.Opaque(new Color(0.95f, 0.9f, 0.85f), "Pulpo"));
        _embryo = new GameObject("Pulpo_Embrion").AddComponent<GiantOctopusBody>();
        _embryo.transform.SetParent(_eggRoot, false);
    }

    Transform Prim(string name, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(g.GetComponent<Collider>());
        g.name = name;
        g.transform.SetParent(_eggRoot, false);
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g.transform;
    }

    // ── LOS MIEMBROS ──────────────────────────────────────────────────────────────────────────────────────────────────────────────────

    void Members(float dt)
    {
        float now = Now, hour = Hour;
        _alive.Clear();
        _alive.AddRange(AnimalMemberStore.Alive(GiantOctopus.Id, now));
        foreach (int n in _bodies.Keys.ToList())
            if (!_alive.Any(m => m.n == n)) { if (_bodies[n] != null) Destroy(_bodies[n].gameObject); _bodies.Remove(n); }

        Vector3 player = Player();
        _near = null; float best = float.MaxValue;
        foreach (AnimalMember m in _alive)
        {
            float days = m.Age(now);
            float ml = GiantOctopus.MantleMeters(days, globeAcross);
            if (!_bodies.TryGetValue(m.n, out GiantOctopusBody b) || b == null)
            {
                b = new GameObject($"Pulpo_{m.n}").AddComponent<GiantOctopusBody>();
                b.transform.SetParent(transform, false);
                b.transform.position = nozzle != null ? nozzle.position : EggAt + Vector3.down * globeAcross * 0.6f;   // recoge al recién nacido bajo la boquilla
                _bodies[m.n] = b;
            }
            b.Shape(days, ml);
            AnimalMember.Segment seg = m.SegmentAt(GiantOctopus.Species, hour);
            Vector3 want = Where(m, seg.what, hour, ml);
            Vector3 d = want - b.transform.position;
            float dist = d.magnitude;
            bool moving = dist > 2f && dist <= 600f;
            if (dist > 600f) b.transform.position = want;   // un salto de horas: ya está allí
            else if (dist > 0.5f) b.transform.position += d / dist * Mathf.Min(dist, swimSpeed * dt);
            // El manto por delante en el camino; al llegar, derecho (o como pide su tarea).
            Quaternion rot = moving ? Quaternion.FromToRotation(Vector3.up, d / dist) : Quaternion.identity;
            b.transform.rotation = Quaternion.Slerp(b.transform.rotation, rot, 1f - Mathf.Exp(-3f * dt));
            b.pose = moving ? GiantOctopusBody.Pose.Jet : seg.what == "dormir" ? GiantOctopusBody.Pose.Sleep : seg.what == "revisar" ? GiantOctopusBody.Pose.Climb : GiantOctopusBody.Pose.Hover;
            b.showing = _teaching != null && _teaching.n == m.n && _lesson != null ? _lesson.show : (GiantOctopusLessons.Show?)null;

            float reach = GiantOctopus.Span(days) * globeAcross * 0.6f + 40f;
            float pd = Vector2.Distance(new Vector2(player.x, player.z), new Vector2(b.transform.position.x, b.transform.position.z));
            if (_player != null && pd < reach && pd < best) { best = pd; _near = m; }
        }
    }

    /// <summary>Dónde lo lleva su día (el punto de su boca).</summary>
    Vector3 Where(AnimalMember m, string what, float hour, float ml)
    {
        float hover = waterY - 1.45f * ml;   // flota con el manto justo bajo la superficie
        Vector3 egg = EggAt, c = sea != null ? sea.position : egg;
        Vector3 near = new Vector3(egg.x + globeAcross * 0.3f, hover, egg.z + globeAcross * 0.07f);
        switch (what)
        {
            case "dormir": { Vector3 p = den != null ? den.position : new Vector3(egg.x, waterY - 3f * ml, egg.z); return p; }
            case "guardia": { float a = (hour % 1f) * Mathf.PI * 2f + m.n; return new Vector3(c.x + Mathf.Cos(a) * seaRadius * 1.2f, hover, c.z + Mathf.Sin(a) * seaRadius * 1.2f); }
            case "alimentar": return feeding != null ? new Vector3(feeding.position.x, hover, feeding.position.z) : new Vector3(c.x - seaRadius * 0.8f, hover, c.z + seaRadius * 0.6f);
            case "revisar":
            {
                var ts = trees.Where(t => t != null).ToArray();
                if (ts.Length == 0) return near;
                Transform tw = ts[GiantOctopus.TreeAt(hour, ts.Length)];
                Vector3 away = c - tw.position; away.y = 0;
                away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward;
                return tw.position + away * 22f + Vector3.up * 10f;   // en el tronco, fuera del agua
            }
            default: return near;   // aprender, comer
        }
    }

    Vector3 Player()
    {
        if (_player == null && Time.unscaledTime > _playerRetry)
        {
            _playerRetry = Time.unscaledTime + 2f;
            GameObject g = WorkdayDirector.Body("Player");
            _player = g != null ? g.transform : null;
        }
        return _player != null ? _player.position : new Vector3(float.MaxValue, 0, float.MaxValue);
    }

    // ── ENSEÑAR ───────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Lo que se puede hacer junto al pulpo cercano ahora (null: nada): su siguiente lección, si no duerme.</summary>
    public GiantOctopusLessons.Lesson TeachableNow(out AnimalMember who)
    {
        who = _near;
        if (who == null || _teaching != null || CodeChallengeSheet.IsOpen) return null;
        if (who.SegmentAt(GiantOctopus.Species, Hour).what == "dormir") return null;
        return GiantOctopusLessons.Find(who.NextLesson(GiantOctopus.Species));
    }

    public void Teach(AnimalMember m, GiantOctopusLessons.Lesson l)
    {
        if (m == null || l == null) return;
        _teaching = m; _lesson = l;
        ChoreTemplate t = l.Template;
        CodeChallengeSheet.OpenRun(new ChoreRun(t), t.title, t.scenario, run =>
        {
            _teaching = null; _lesson = null;
            if (run.Status != ChoreRun.State.Done) return;
            if (AnimalMemberStore.Learn(m, l.id) && m.KnowsAll(GiantOctopus.Species))
                Debug.Log($"[Pulpo] El pulpo n.º {m.n} ya sabe todo lo que le hemos enseñado: desde hoy tiene su propia jornada (guardias, dar de comer a los depredadores del mar, revisar y reparar los edificios-árbol).");
        }, () => new ChoreRun(t));
    }

    void OnGUI()
    {
        if (_teaching != null && !CodeChallengeSheet.IsOpen) { _teaching = null; _lesson = null; }   // la hoja se cerró a medias
        GiantOctopusLessons.Lesson l = TeachableNow(out AnimalMember m);
        if (_player != null && Vector3.Distance(_player.position, EggAt) < globeAcross)
            GUI.Label(new Rect(10f, Screen.height - 150f, Mathf.Min(700f, Screen.width - 20f), 24f), $"Globo: {EggStatus()}");
        if (m == null) return;
        var s = GiantOctopus.Species;
        string line = $"Pulpo n.º {m.n}: {m.StageAt(s, Now).label.Split('(')[0].Trim()}, {m.lessons.Count}/{s.lessons.Length} lecciones · {m.SegmentAt(s, Hour).label}";
        float w = Mathf.Min(560f, Screen.width - 20f);
        GUI.Label(new Rect((Screen.width - w) / 2f, Screen.height - 120f, w, 24f), line);
        if (l != null && GUI.Button(new Rect((Screen.width - w) / 2f, Screen.height - 92f, w, 36f),
                $"Enseñar al pulpo n.º {m.n}: {l.icon} {l.title} ({m.lessons.Count + 1} de {s.lessons.Length})"))
            Teach(m, l);
    }

    /// <summary>Para el HUD del globo: qué pasa en el huevo, o cuánto falta para el siguiente.</summary>
    public string EggStatus()
    {
        float wait = GiantOctopus.NextEggIn(_k, Mathf.Max(0.1f, eggMinutes));
        return wait >= 0f ? $"El globo, vacío: el siguiente huevo dentro de {Mathf.CeilToInt(wait / 60f)} min" : GiantOctopus.StageAt(_k).label;
    }
}
