using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// LA JORNADA DE UN INSECTO-HUMANO de una era civilizada (docs/microcosmos/microcosmos-civilizaciones.md §2; Berón 2026-11-01: «al igual
/// que en el santuario se han creado jornadas para los personajes, en el microcosmos de eras civilizadas se crearía jornadas
/// para los insectos-humanos»). Con el reloj del juego y el mismo horario del santuario (<see cref="WorkRoster"/>):
/// 8–11 trabajo · 11–12 comida · 12–14 trabajo · 14–16 práctica · después, casa. Trabaja en SU edificio con las funciones del
/// registro que le tocan por su papel (el cocinero cocina, el médico pasa visita), come en el comedor de la era, practica
/// en el dojo o la sala de yoga (si la hay) y descansa en casa. Va andando a su puesto (MicroMove); si en 60 s no llega,
/// aparece junto a él (ninguna espera sin tope). Se para mientras la historia le necesita quieto (<see cref="hold"/>).
/// (2026-11-02) Es la CAPA DE HORARIO sobre el ciclo de vida de una persona (<see cref="PersonLife"/>), como WorkdayDirector para
/// el personal del santuario: el cuerpo (<see cref="NeedsDriver"/>) pide dormir, el baño, comer o lavarse y lo atiende en su
/// casa (<see cref="Household"/>); mientras, la jornada no lo mueve. En el bloque de la comida come en el comedor de la era.
/// </summary>
public class MicroJornada : MonoBehaviour
{
    public AreaFunctionSite work, dine, practice, home;
    [Tooltip("Su papel (cocinero, camarero, medico, enfermera, maestro, alumno, mecanico, sabio, comerciante, soldado…).")]
    public string role = "";
    [Tooltip("Velocidad al andar (m/s): 2,4 a escala humana × MicroBuildRules.FolkScale (los microcosmos montados antes guardan 2,4 con sus cuerpos de entonces).")]
    public float speed = 2.4f * MicroBuildRules.FolkScale;
    public bool hold;
    [Tooltip("Un niño sigue a su madre (FolkCouple).")]
    public Transform follow;
    [Tooltip("(2026-11-18) Su OFICIO de verdad (soldador, maquinista, técnico de aviónica…), para el rótulo y las misiones.")]
    public string trade = "";
    [Tooltip("(2026-11-18) El NOMBRE EXACTO de su puesto en el edificio de trabajo (el mueble: «Banco del Merlin 1C»…). Vacío: el que le toque por su papel.")]
    public string post = "";
    [Tooltip("(2026-11-18) La hora a la que EMPIEZA SU TURNO (8 de día; 14 de tarde; 20 de noche: en 2008 la fábrica de SpaceX trabajaba 24 h, Satellite Today 24-11-2008). Todo su horario —trabajo, comida, práctica, casa— se corre con ella.")]
    public float shiftStart = WorkRoster.StartHour;

    /// <summary>El bloque de SU horario a la hora <paramref name="h"/>: el de <see cref="BlockAt"/>, corrido a su turno.</summary>
    public string Block(float h) => BlockAt(Mathf.Repeat(h - (shiftStart - WorkRoster.StartHour), 24f));

    AreaFunctionSite _site; AreaFunctions.AreaFunction _fn; AreaFunctionStation _st;
    string _block; float _since; int _salt;
    readonly WalkWatch _walk = new WalkWatch();   // (2026-11-18) el tope de andar, a la medida del camino (MIC-93)
    WorldLabel _label; string _name;
    Anima _a; ActionQueue _q; BodyMetabolism _body;
    bool _resume; float _arrivedAt = -1f; int _ateDay = int.MinValue;

    /// <summary>Qué está haciendo ahora («Cocinando: …»), para el rótulo y las pruebas.</summary>
    public string Doing { get; private set; } = "";
    public AreaFunctionStation Station => _st;
    /// <summary>Su nombre en el rótulo (sin lo que está haciendo).</summary>
    public string DisplayName => _name ?? (TryGetComponent(out WorldLabel wl) ? wl.text : name);

    void Start()
    {
        _label = GetComponent<WorldLabel>(); _name = _label != null ? _label.text : name;
        _salt = Mathf.Abs(name.GetHashCode());
        _a = GetComponent<Anima>(); _q = GetComponent<ActionQueue>(); _body = GetComponent<BodyMetabolism>();
    }

    /// <summary>¿En su turno (trabajo o práctica, no siguiendo a su madre)? Entonces el hambre que no aprieta espera a la comida.</summary>
    public bool OnShift { get { string b = Block(Hour); return follow == null && work != null && (b == "trabajo" || b == "practica"); } }
    /// <summary>¿Es la hora de estar en casa (después de la práctica, la noche)?</summary>
    public bool AtHomeBlock => Block(Hour) == "casa";

    /// <summary>La hora del día (el reloj del juego; sin él, un día cada 6 min reales).</summary>
    public static float Hour => TimeController.timeController != null ? TimeController.timeController.Hour : (Time.time / 15f) % 24f;

    /// <summary>El bloque del horario a la hora <paramref name="h"/>: trabajo, comida, práctica o casa.</summary>
    public static string BlockAt(float h)
    {
        float s = WorkRoster.StartHour;
        if (h >= s && h < s + WorkRoster.FirstBlock) return "trabajo";
        if (h >= s + 3f && h < s + 4f) return "comida";
        if (h >= s + 4f && h < s + 6f) return "trabajo";
        if (h >= s + 6f && h < s + 8f) return "practica";
        return "casa";
    }

    /// <summary>Cuántas veces alguien no llegó andando a su puesto en 60 s y se le puso allí (pruebas, registro).</summary>
    public static int Fallbacks;

    /// <summary>Su estatura respecto a la de una persona (1 a escala humana; MicroBuildRules.FolkScale en los insectos-humanos encogidos):
    /// las distancias fijas de la jornada (seguir a la madre, llegar al puesto) van × esto.</summary>
    float Body => PersonLife.HeightOf(transform) / MicroBuildRules.HumanStature;

    /// <summary>EL SITIO DE TRABAJO de un puesto: delante de su cara frontal (−z del collider), a <see cref="MicroBuildRules.WorkSpot"/>
    /// m, como lo coloca CivicBuilder.Worker. (2026-11-01) Antes era 1,2 m del CENTRO hacia donde estaba: en una encimera de cocina
    /// de 2,4 m ese punto caía dentro del mueble o pegado a su costado y no se llegaba (a los 60 s, teletransporte).</summary>
    public static Vector3 WorkSpotOf(AreaFunctionStation st, Vector3 from)
    {
        BoxCollider bc = st.GetComponent<BoxCollider>();
        if (bc == null) return st.transform.position + (from - st.transform.position).normalized * (2f * MicroBuildRules.WorkSpot);
        float front = bc.center.z - bc.size.z * 0.5f;
        Vector3 p = st.transform.TransformPoint(new Vector3(bc.center.x, 0f, front - MicroBuildRules.WorkSpot / Mathf.Max(1e-3f, Mathf.Abs(st.transform.lossyScale.z))));
        p.y = st.transform.position.y;
        return p;
    }

    // ── SU SITIO EN EL MUEBLE (2026-12-07; prueba en vivo de Hawthorne: 89 parejas a < 0,35 m, los 12 oficios de la nave en un punto) ──
    // Varios en el mismo mueble (dos en el banco de aviónica, una familia en su mesa, el turno en el mostrador) ya no se apilan: cada uno
    // RESERVA un número en el mueble (Claim). El 0 es el de delante (WorkSpotOf) y es del que lo ocupa (AreaFunctionStation.occupant):
    // una sola idea. Los demás, en la rejilla de alrededor cada MicroBuildRules.PersonSpacing (2 m), solo los huecos con suelo, sin nada
    // sólido, sobre el NavMesh y a la vista del sitio 0 (sin pared en medio). La usan la jornada y el horario libre (LeisureDirector).
    static readonly Dictionary<AreaFunctionStation, Dictionary<GameObject, int>> _claims = new Dictionary<AreaFunctionStation, Dictionary<GameObject, int>>();
    static readonly Dictionary<AreaFunctionStation, List<Vector3>> _ring = new Dictionary<AreaFunctionStation, List<Vector3>>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetClaims()
    {
        _claims.Clear(); _ring.Clear(); _mesh = null;
        UnityEngine.SceneManagement.SceneManager.sceneUnloaded -= Prune; UnityEngine.SceneManagement.SceneManager.sceneUnloaded += Prune;
    }

    /// <summary>Olvida las reservas y las rejillas de los muebles que ya no existen (al descargar una escena).</summary>
    static void Prune(UnityEngine.SceneManagement.Scene _)
    {
        var gone = new List<AreaFunctionStation>(); foreach (var kv in _claims) if (kv.Key == null) gone.Add(kv.Key);
        foreach (var g in gone) _claims.Remove(g);
        gone.Clear(); foreach (var kv in _ring) if (kv.Key == null) gone.Add(kv.Key);
        foreach (var g in gone) _ring.Remove(g);
        _mesh = null;
    }

    /// <summary>Para el constructor: vuelve a calcular las rejillas (los muebles se han movido).</summary>
    public static void ForgetRings() { _ring.Clear(); _mesh = null; }
    static bool? _mesh;

    static bool Holds(Object occ, GameObject who) => occ == null || occ == who || (occ is Component c && c != null && c.gameObject == who);

    /// <summary>Reserva para <paramref name="who"/> un sitio en <paramref name="st"/>: el número más bajo libre. El 0 (delante) no se da
    /// si el mueble lo ocupa otro (<see cref="AreaFunctionStation.occupant"/>).</summary>
    public static int Claim(GameObject who, AreaFunctionStation st)
    {
        if (st == null || who == null) return 0;
        if (!_claims.TryGetValue(st, out Dictionary<GameObject, int> d)) _claims[st] = d = new Dictionary<GameObject, int>();
        if (d.TryGetValue(who, out int mine)) return mine;
        var taken = new HashSet<int>();
        var dead = new List<GameObject>();
        foreach (var kv in d) { if (kv.Key == null) dead.Add(kv.Key); else taken.Add(kv.Value); }
        foreach (GameObject g in dead) d.Remove(g);
        if (!Holds(st.occupant, who)) taken.Add(0);
        int slot = 0; while (taken.Contains(slot)) slot++;
        d[who] = slot;
        return slot;
    }

    /// <summary>Suelta las reservas de <paramref name="who"/> (menos las de <paramref name="keep"/> y <paramref name="keep2"/>).</summary>
    public static void Release(GameObject who, AreaFunctionStation keep = null, AreaFunctionStation keep2 = null)
    {
        if (who == null) return;
        foreach (var kv in _claims) if (kv.Key != keep && kv.Key != keep2) kv.Value.Remove(who);
    }

    /// <summary>El sitio de <paramref name="who"/> en <paramref name="st"/> (reservándolo).</summary>
    public static Vector3 SpotFor(GameObject who, AreaFunctionStation st) => SpotOf(st, Claim(who, st), who.transform.position);

    /// <summary>El sitio número <paramref name="slot"/> de un mueble: 0, delante (<see cref="WorkSpotOf"/>); los demás, el hueco
    /// número slot de la rejilla de alrededor (<see cref="Ring"/>). Lo usa también el constructor al ponerlos (CivicBuilder.SpreadFolk).</summary>
    public static Vector3 SpotOf(AreaFunctionStation st, int slot, Vector3 from)
    {
        Vector3 c = WorkSpotOf(st, from);
        if (slot <= 0) return c;
        if (!_ring.TryGetValue(st, out List<Vector3> ring)) _ring[st] = ring = Ring(st, c);
        if (slot - 1 < ring.Count) return ring[slot - 1];
        Debug.LogWarning($"[Jornada micro] «{st.name}»: {slot + 1} personas y solo {ring.Count + 1} huecos alrededor; se repite uno.");
        return ring.Count > 0 ? ring[(slot - 1) % ring.Count] : c;
    }

    /// <summary>La rejilla de alrededor del sitio 0: hacia los lados y hacia fuera (nunca hacia el mueble), cada PersonSpacing m, hasta
    /// 5 pasos; de la más cercana a la más lejana; solo los huecos buenos (<see cref="Usable"/>).</summary>
    static List<Vector3> Ring(AreaFunctionStation st, Vector3 c)
    {
        Vector3 right = st.transform.right; right.y = 0f; right = right.sqrMagnitude < 1e-4f ? Vector3.right : right.normalized;
        Vector3 outw = -st.transform.forward; outw.y = 0f; outw = outw.sqrMagnitude < 1e-4f ? Vector3.back : outw.normalized;
        float d = MicroBuildRules.PersonSpacing;
        var cells = new List<Vector2>();
        for (int x = -5; x <= 5; x++) for (int y = 0; y <= 5; y++) if (x != 0 || y != 0) cells.Add(new Vector2(x, y));
        cells.Sort((a, b) => { int r = a.sqrMagnitude.CompareTo(b.sqrMagnitude); return r != 0 ? r : a.y.CompareTo(b.y); });
        var free = new List<Vector3>();
        foreach (Vector2 o in cells)
        {
            Vector3 p = c + (right * o.x + outw * o.y) * d;
            if (Usable(c, ref p)) free.Add(p);
        }
        return free;
    }

    /// <summary>¿Puede ponerse alguien en <paramref name="p"/>, viniendo del sitio <paramref name="from"/>? Con suelo debajo, sin nada
    /// sólido (<see cref="Free"/>), sobre el NavMesh (si hay) y sin pared en medio.</summary>
    public static bool Usable(Vector3 from, ref Vector3 p)
    {
        if (!Grounded(p, out float y)) return false;
        p.y = y;
        return Free(p, null) && OnMesh(p) && Clear(from, p);
    }

    /// <summary>¿Cabe un cuerpo de pie en <paramref name="p"/>? Ningún colisor sólido de 5 cm sobre el suelo a la altura con antenas
    /// (los muebles bajos cuentan: camas, bancos). No cuentan los de <paramref name="ignore"/>, los seres vivos, las losas del suelo ni
    /// las tarimas de puesto (se pisan).</summary>
    public static bool Free(Vector3 p, Transform ignore)
    {
        float k = MicroBuildRules.FolkScale, h = 2.1f * k;
        foreach (Collider c in Physics.OverlapBox(p + Vector3.up * (0.05f + 0.5f * h), new Vector3(0.7f * k, 0.5f * h, 0.7f * k)))
            if (Solid(c, ignore) && c.bounds.max.y > p.y + 0.06f && !c.name.StartsWith("Tarima")) return false;
        return true;
    }

    static bool Solid(Collider c, Transform ignore) => !c.isTrigger && (ignore == null || !c.transform.IsChildOf(ignore)) && c.GetComponentInParent<Anima>() == null && c.GetComponentInParent<MicroJornada>() == null;

    /// <summary>El suelo bajo <paramref name="p"/> (a ±0,6 m): su altura en <paramref name="y"/>.</summary>
    public static bool Grounded(Vector3 p, out float y)
    {
        y = p.y;
        float best = float.MaxValue; bool any = false;
        foreach (RaycastHit h in Physics.RaycastAll(p + Vector3.up * 0.6f, Vector3.down, 1.2f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (!Solid(h.collider, null)) continue;
            float dy = Mathf.Abs(h.point.y - p.y);
            if (dy < best) { best = dy; y = h.point.y; any = true; }
        }
        return any;
    }

    /// <summary>Sobre el NavMesh (a ≤ 0,3 m). Sin NavMesh horneado (el constructor), vale.</summary>
    public static bool OnMesh(Vector3 p)
    {
        if (UnityEngine.AI.NavMesh.SamplePosition(p, out _, 0.3f, UnityEngine.AI.NavMesh.AllAreas)) return true;
        if (_mesh == null) _mesh = UnityEngine.AI.NavMesh.CalculateTriangulation().indices.Length > 0;   // (una vez por escena: ¿hay malla?)
        return !_mesh.Value;
    }

    /// <summary>Sin pared entre <paramref name="a"/> y <paramref name="b"/> (a 1,2 m: por encima de los muebles a la medida del insecto-humano).</summary>
    public static bool Clear(Vector3 a, Vector3 b)
    {
        Vector3 u = Vector3.up * 1.2f, d = b - a;
        if (d.sqrMagnitude < 1e-4f) return true;
        foreach (RaycastHit h in Physics.RaycastAll(a + u, d.normalized, d.magnitude, ~0, QueryTriggerInteraction.Ignore))
            if (Solid(h.collider, null)) return false;
        return true;
    }

    /// <summary>Su sitio en el mueble <paramref name="st"/> (reservándolo); suelta el del objetivo anterior (el mostrador, al volver a su mesa).</summary>
    Vector3 MySpot(AreaFunctionStation st)
    {
        if (st != _aim) { Release(gameObject, st, _st); _aim = st; }   // (solo al cambiar de objetivo: Release recorre todos los muebles)
        return SpotFor(gameObject, st);
    }
    AreaFunctionStation _aim;
    /// <summary>Su sitio ahora (pruebas): en su mueble, con su número.</summary>
    public Vector3 Spot => _st != null ? MySpot(_st) : transform.position;

    void Update()
    {
        if (hold) return;
        if (_q == null) { _a = GetComponent<Anima>(); _q = GetComponent<ActionQueue>(); }
        if (_a != null && (_a.death || _a.asleep)) return;
        if (NeedsDriver.Attending(_q)) { _resume = true; HistoricClass.Pause(this); return; }   // el cuerpo atiende una necesidad (en casa): la jornada espera
        if (LeisureDirector.Drives(gameObject)) { _resume = true; return; }   // sus horas libres: lo lleva el HORARIO LIBRE (docs/sistemas/horario-libre.md)
        float k = Body;   // (2026-11-18) las distancias, a la estatura del cuerpo (× s en los encogidos)
        if (follow != null) { MicroMove.Step(transform, follow.position - follow.forward * 1.2f * k, speed * 1.2f, 1.5f * k); return; }
        string block = Block(Hour);
        // ENTRENAR COMO EN SU ÉPOCA (2026-11-04, docs/areas/gimnasio-maquinas.md §16): en la práctica, si su sitio es un edificio de entrenamiento
        // (plantilla «Centro de entrenamiento» o «Dojo»), sigue su rutina de época con series y descanso, o da la clase si es el maestro.
        if (block == "practica") { if (HistoricClass.Drive(this)) { _resume = true; Say(HistoricClass.StatusOf(this) ?? "Entrenando"); return; } }
        else HistoricClass.Leave(this);
        if (block != _block || _st == null || _resume) { _resume = false; Choose(block); }
        if (_st == null) return;
        // (2026-11-04) A LA HORA DE COMER, primero al MOSTRADOR por la bandeja y, al acabar, de vuelta a él a devolverla (MealRitual).
        AreaFunctionStation target = _block == "comida" && _counter != null && (_mealStage == 1 || _mealStage == 4) ? _counter : _st;
        Vector3 spot = MySpot(target), to = _walk.Target(spot);
        bool there = MicroMove.Step(transform, to, speed, Mathf.Max(0.5f, 1.6f * k));
        // ya junto al mueble (×2): lo usa. (2026-12-07) Si comparte mueble, además cerca de SU sitio: si no, se paraba en el del otro.
        if (!there && WalkWatch.AtPiece(transform, target.transform, 0.8f + 1.8f * k) && (Claim(gameObject, target) == 0 || Flat(transform.position - spot) <= 0.5f * MicroBuildRules.PersonSpacing)) there = true;
        // Sin quedarse dando vueltas para siempre, pero a la medida del camino (WalkWatch): mientras se acerca, sigue; si se rinde, dice por qué.
        if (!there && _walk.GiveUp(transform, to, speed, 60f / Mathf.Clamp(k, 0.2f, 1f), out string why))
        {
            WalkWatch.Record("Jornada micro", name, transform.position, to, target.name + " de " + (_site != null ? _site.title : "?") + ", bloque " + _block, why);
            transform.position = to; there = true; Fallbacks++;
        }
        if (there) _walk.Reset();
        if (!there) { _meal?.Carry(gameObject); Say(_block == "casa" ? "A casa" : _block == "comida" && _mealStage == 4 ? "Devuelve la bandeja" : "Va a " + (_site != null ? _site.title : "su puesto")); return; }
        if (_arrivedAt < 0f) _arrivedAt = Time.time;
        Vector3 look = target.transform.position - transform.position; look.y = 0f;
        if (look.sqrMagnitude > 0.01f && _mealStage != 3) transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), Time.deltaTime * 4f);
        if (_block == "comida") { Lunch(); return; }
        if (_fn != null)
        {
            // (2026-11-04) HACERLO DE VERDAD (docs/sistemas/actividades-y-uniformes.md §3): la actuación de su función —herramienta de su era en la
            // mano, el gesto y su efecto— y, en el trabajo, el delantal de su oficio (antes solo un gesto de brazos sin nada en las manos).
            ActivityPerformer.Keep(gameObject, Performances.ForMission(_fn.id), _st.transform.position);
            if (_block == "trabajo") UniformWearer.Want(gameObject, Uniforms.ForFunction(_fn));
            Say(AreaFunctions.Verb(_fn.kind));
        }
    }

    static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }

    void Choose(string block)
    {
        if (_st != null && _st.occupant == this) _st.occupant = null;
        Release(gameObject); _aim = null;
        _block = block; _since = Time.time; _fn = null; _st = null; _arrivedAt = -1f; _walk.Reset();
        _site = block == "trabajo" ? work : block == "comida" ? (dine ?? work) : block == "practica" ? (practice ?? work) : (home ?? work);
        if (_site == null) return;
        string r = block == "trabajo" ? role : "todos";
        _fn = _site.Pick(r, _salt + (block == "trabajo" ? 0 : 1));
        _st = _fn != null ? _site.StationFor(_fn, this) : null;
        // (2026-11-18) SU PUESTO DE VERDAD: en el trabajo, el mueble que dice su oficio (post), y la función del edificio que se hace en él.
        if (block == "trabajo" && !string.IsNullOrEmpty(post))
            foreach (AreaFunctionStation s in _site.Stations)
            {
                if (s == null || s.name != post) continue;
                _st = s; _fn = null;
                foreach (var f in _site.Functions()) if (f.stations.Length == 0 || System.Array.IndexOf(f.stations, s.station) >= 0) { _fn = f; break; }
                break;
            }
        if (_st == null) { AreaFunctionStation[] all = _site.Stations; if (all.Length > 0) _st = all[_salt % all.Length]; }
        if (_st != null) { if (_st.occupant == null) _st.occupant = this; if (_fn != null) _st.uses++; Claim(gameObject, _st); }   // (el que lo ocupa, el sitio 0)
        Doing = _fn != null ? $"{AreaFunctions.Verb(_fn.kind)}: {_fn.title}" : "";
        // Fuera del trabajo, con su ropa; la comida a medias (si la historia o una necesidad lo sacó), recogida.
        if (block != "trabajo") UniformWearer.Want(gameObject, Uniforms.Kind.None);
        _meal?.Abort(); _meal = null; _counter = null; _mealStage = 0;
        if (block == "comida" && _site != null)
        {
            foreach (AreaFunctionStation s in _site.Stations)
                if (s != null && s != _st && System.Array.IndexOf(CounterKeys, s.station) >= 0) { _counter = s; break; }
            _mealStage = Day == _ateDay ? 5 : _counter != null ? 1 : 2;
        }
    }

    // ── LA COMIDA DEL MEDIODÍA en el comedor de la era, CON SU ORQUESTA (MealRitual; docs/sistemas/actividades-y-uniformes.md §2) ──
    // 1 al mostrador por la bandeja · 2 a su mesa (sin mostrador, le sirven en ella) · 3 comer a bocados (~20 min de juego) ·
    // 4 devolver la bandeja al mostrador · 5 ya comió. El mismo efecto que comer en casa (HomeNeedSpell) o en el restaurante (DineSpell),
    // pero repartido por bocados.
    static readonly string[] CounterKeys = { "barra", "mostrador", "granero", "fogon", "puesto" };
    AreaFunctionStation _counter;
    int _mealStage; float _mealUntil;
    MealRitual _meal;
    /// <summary>La comida de hoy (pruebas): null si aún no recogió su bandeja.</summary>
    public MealRitual Meal => _meal;
    /// <summary>En qué paso de la comida va (0 nada · 1 al mostrador · 2 a la mesa · 3 comiendo · 4 a devolver · 5 comió).</summary>
    public int MealStage => _mealStage;
    static int Day => TimeController.timeController != null ? TimeController.timeController.Day : 0;

    void Lunch()
    {
        if (_body == null) _body = GetComponent<BodyMetabolism>();
        float minute = TimeController.timeController != null ? TimeController.timeController.TimeSpeedMinuteSecs : 1f;
        switch (_mealStage)
        {
            case 1:   // en el mostrador: la bandeja
                _meal = new MealRitual(EraDish(Eras.Now)); _meal.TakeTray(gameObject, true, 0.75f);
                _mealStage = 2; _since = Time.time;
                Say("Recoge su bandeja");
                return;
            case 2:   // en su mesa: el plato a la mesa y los cubiertos
                if (_meal == null) { _meal = new MealRitual(EraDish(Eras.Now)); _meal.TakeTray(gameObject, false, 0.75f); }   // (sin mostrador: le sirven en la mesa)
                _meal.SitDown(gameObject, _st.transform, ActivityKit.IsHuman(gameObject));
                _mealUntil = Time.time + 20f * minute; _mealStage = 3;
                return;
            case 3:
                Say("Comiendo");
                if (!_meal.Eat(gameObject, _mealUntil)) return;
                _ateDay = Day;
                if (_body != null) _body.toilet = Mathf.Clamp01(_body.toilet + 0.25f);
                PersonLife.Report(gameObject, "comer");
                Debug.Log($"[Jornada micro] «{name}» come en {(_site != null ? _site.title : "el comedor")} ({_meal.dish}, {_meal.bitesTaken} bocados).");
                _meal.PickUp(gameObject); _since = Time.time;
                if (_counter != null) { _mealStage = 4; return; }
                _meal.Return(gameObject); _mealStage = 5;   // sin mostrador: la deja recogida en la mesa
                return;
            case 4:   // en el mostrador: la devuelve
                _meal.Return(gameObject); _mealStage = 5;
                return;
            default:
                Say("Sobremesa");
                return;
        }
    }

    /// <summary>La comida de cada época (para el plato y sus nutrientes).</summary>
    public static string EraDish(int year) => year < -3000 ? "gachas de cebada" : year < 500 ? "pan, aceitunas y queso" : year < 1800 ? "potaje de legumbres" : year < 1950 ? "estofado con pan" : "arroz con verduras";

    void Say(string what) { if (_label != null) _label.text = $"{_name} · {what}"; }

    void OnDisable() { if (_st != null && _st.occupant == this) _st.occupant = null; Release(gameObject); }

    /// <summary>Para las pruebas: elige ya lo del bloque <paramref name="block"/>.</summary>
    public void ChooseNow(string block) { if (_label == null) Start(); Choose(block); }
}
