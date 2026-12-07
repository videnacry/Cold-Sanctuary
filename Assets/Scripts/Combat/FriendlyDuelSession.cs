using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// EL DUELO AMISTOSO EN EL JUEGO (docs/sistemas/duelo-amistoso.md; Berón 2026-12-07). Cerca (≤ <see cref="Reach"/> m) de una criatura poderosa
/// de su santuario (<see cref="FriendlyDuelCreatures"/>: en el 1, ballena, orca, morsa y oso polar), «T» la reta a jugar. Mientras dura:
///   aviso en rojo del ataque que carga (su gesto, por dónde viene, qué vale y el tiempo que queda);
///   ESPACIO bloquear (solo golpes) · ← / → esquivar a ese lado · ↓ recibir a propósito;
///   entre ataques: 1 caricia · 2 jugar (moverle la mano) · 3 broma · 4 alabar · 5 premio comestible; ESC deja el duelo.
/// Arriba, cuatro barras: tu energía, su tensión, su frustración y el vínculo (con el umbral). Vinculada, se apunta (Progress) y cuenta para abrir
/// el santuario siguiente. La lógica es <see cref="FriendlyDuel"/>; esto solo la lleva con el reloj y el teclado (ningún Find por frame:
/// la fauna se recorre solo al pulsar «T»). Durante el duelo el teclado del juego está mudo (<see cref="GameKeys.MenuOpen"/>) y sus teclas se leen con
/// <see cref="GameKeys.UiKeyDown"/> (también los botones virtuales del móvil). Se instala sola en cada partida (un objeto que no se destruye).
/// PENDIENTE para el probador: las animaciones (la criatura carga su gesto y se lanza; el jugador se aparta, se protege o abre los brazos).
/// </summary>
public class FriendlyDuelSession : MonoBehaviour
{
    public const float Reach = 6f;
    public const KeyCode StartKey = KeyCode.T;

    public static FriendlyDuelSession Instance { get; private set; }
    public FriendlyDuel duel { get; private set; }
    public Transform target { get; private set; }
    int _sanctuary;
    string _line = "";
    float _lineUntil;
    Transform _player;
    // (Re-test 2026-12-07) SUJETOS durante el duelo: el jugador y la criatura quedan en su sitio (anclas) y nada los mueve (ni la jornada,
    // ni el horario libre, ni una misión: PathMover.StepToward no da pasos a quien <see cref="Holds"/>, y LateUpdate los devuelve a su ancla).
    // Sobre el ancla, la COREOGRAFÍA de cubos: ella se echa atrás al cargar y se lanza al golpear; él se aparta al esquivar y retrocede si le alcanza.
    Vector3 _pAnchor, _cAnchor;
    float _since = 99f, _dodgeSide, _knock;
    FriendlyDuel.Action? _lastAct;
    PlayerController _pc;          // sujeción del cuerpo del jugador: el sistema del proyecto (contador; la usan Orchestra, TreeTrip…)
    NavMeshAgent _agent; bool _agentWasStopped;
    public const float LungeTime = 0.35f, DodgeStep = 0.9f, KnockBack = 0.5f;

    /// <summary>¿Lo tiene sujeto un duelo? (el jugador o la criatura). Lo mira <see cref="PathMover.StepToward"/>: no anda.</summary>
    public static bool Holds(GameObject g) => g != null && Instance != null && Instance.duel != null
        && ((Instance._player != null && g.transform == Instance._player) || (Instance.target != null && g.transform == Instance.target));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install()
    {
        if (Instance != null) return;
        var go = new GameObject("FriendlyDuelSession");
        DontDestroyOnLoad(go);
        go.AddComponent<FriendlyDuelSession>();
    }

    void Awake() { Instance = this; }
    void OnDisable() => End("desactivado");   // (escena descargada o sesión desactivada a mitad: suelta teclado y sujeciones)

    /// <summary>Empieza un duelo con esa criatura (la usan «T» y las pruebas). false si no es poderosa en ningún santuario o ya hay uno.</summary>
    public bool Begin(Anima creature)
    {
        if (duel != null || creature == null || creature.death) return false;
        if (_player == null) { GameObject p = GameObject.FindGameObjectWithTag("Player"); _player = p != null ? p.transform : null; }
        if (_player == null) return false;
        if (!FriendlyDuelCreatures.TryGet(creature.SpeciesName, out FriendlyDuel.Creature c, out _sanctuary)) return false;
        duel = new FriendlyDuel(c, seed: 1 + Mathf.Abs(creature.name.GetHashCode()) % c.attacks.Length);
        target = creature.transform;
        _pAnchor = _player.position; _cAnchor = target.position; _since = 99f; _dodgeSide = 0f; _knock = 0f; _lastAct = null;
        _pc = _player.GetComponent<PlayerController>();
        if (_pc != null) _pc.HoldBody(true);   // sin HandleMovement (ni _cc.Move ni gravedad) mientras dure; el ancla de LateUpdate es la coreografía
        _agent = target.GetComponent<NavMeshAgent>();
        if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh) { _agentWasStopped = _agent.isStopped; _agent.isStopped = true; } else _agent = null;
        GameKeys.MenuOpen = true;   // el teclado del juego, mudo mientras (Espacio, flechas y 1–5 son del duelo; como el Grimorio)
        Say($"Retas a {c.name} a jugar. Bloquea, esquiva, déjate atinar y respóndele con cariño.");
        Debug.Log($"[Duelo] Empieza con {c.name} (tensión {c.tension:0.00}).");
        return true;
    }

    public void End(string why = null)
    {
        if (duel == null) return;
        if (_player != null) _player.position = _pAnchor;
        if (target != null) target.position = _cAnchor;
        Physics.SyncTransforms();
        if (_pc != null) { _pc.HoldBody(false); _pc = null; }
        // El agente de la criatura, a su ancla (si alguien la teletransportó con Warp durante el duelo, que no dé un salto al soltarla).
        if (_agent != null && _agent.isActiveAndEnabled && _agent.isOnNavMesh) { _agent.Warp(_cAnchor); _agent.isStopped = _agentWasStopped; }
        _agent = null;
        Debug.Log($"[Duelo] {duel.creature.name}: {duel.outcome}{(why != null ? $" ({why})" : "")}.");
        duel = null; target = null;
        GameKeys.MenuOpen = false;
    }

    void Say(string s) { _line = s; _lineUntil = Time.unscaledTime + 4f; }

    void Update()
    {
        if (duel == null)
        {
            if (GameKeys.GetKeyDown(StartKey) && !GameKeys.DialogOpen) TryStartNearby();
            return;
        }
        if (target == null || _player == null) { Say("El duelo se interrumpe."); End(target == null ? "sin criatura" : "sin jugador"); return; }
        if (GameKeys.UiKeyDown(KeyCode.Escape)) { Say("Dejas el duelo."); End("Esc"); return; }
        int before = duel.Resolved;
        foreach (FriendlyDuel.Attack a in duel.Tick(Time.deltaTime)) Say($"{Cap(duel.creature.name)} {a.gesture}…");
        if (duel.Resolved != before && duel.last.Value.how == FriendlyDuel.How.Unanswered) Say($"Sin respuesta: {duel.last.Value.attack.name} te alcanza sin control.");
        FriendlyDuel.Action? act = ReadAction();
        if (act.HasValue) { _lastAct = act; Report(duel.Act(act.Value)); }
        if (duel.Resolved != before) Struck(duel.last.Value);
        _since += Time.deltaTime;
        _dodgeSide = Mathf.MoveTowards(_dodgeSide, 0f, Time.deltaTime / 0.45f * DodgeStep);
        _knock = Mathf.MoveTowards(_knock, 0f, Time.deltaTime / 0.45f * KnockBack);
        if (duel.Over) Finish();
    }

    /// <summary>Un ataque resuelto: ella se lanza; él se aparta (esquivar), retrocede (le alcanza) o aguanta (bloquear, recibir).</summary>
    void Struck(FriendlyDuel.Resolution r)
    {
        _since = 0f;
        if (r.how == FriendlyDuel.How.Dodged) _dodgeSide = _lastAct == FriendlyDuel.Action.DodgeLeft ? -DodgeStep : DodgeStep;
        else if (r.how == FriendlyDuel.How.Hit || r.how == FriendlyDuel.How.Unanswered) _knock = KnockBack;
        else if (r.how == FriendlyDuel.How.Blocked || r.how == FriendlyDuel.How.Taken) _knock = KnockBack * 0.3f;
        _lastAct = null;
    }

    /// <summary>Después de todo lo demás: los dos en su ancla, frente a frente, más la coreografía del momento.</summary>
    void LateUpdate()
    {
        if (duel == null || _player == null || target == null) return;
        Vector3 toC = _cAnchor - _pAnchor; toC.y = 0f;
        float dist = toC.magnitude;
        Vector3 f = dist > 0.01f ? toC / dist : _player.forward;
        Vector3 right = Vector3.Cross(Vector3.up, f);
        // Ella: se echa atrás mientras carga (hasta 0,4 m) y se lanza al golpear (hasta quedar a 1,2 m de él), y vuelve.
        float off = 0f;
        FriendlyDuel.Attack a = duel.Charging;
        if (a != null && a.warning > 0f) off = -0.4f * (1f - Mathf.Clamp01(duel.TimeLeft / a.warning));
        else if (_since < LungeTime) off = Mathf.Max(0f, dist - 1.2f) * 0.7f * Mathf.Sin(Mathf.PI * _since / LungeTime);
        target.position = _cAnchor - f * off;
        target.rotation = Quaternion.LookRotation(-f);
        _player.position = _pAnchor + right * _dodgeSide - f * _knock;
        _player.rotation = Quaternion.LookRotation(f);
        Physics.SyncTransforms();   // (con CharacterController o Rigidbody, que no los devuelva a donde estaban)
    }

    static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

    void TryStartNearby()
    {
        if (_player == null) { GameObject p = GameObject.FindGameObjectWithTag("Player"); _player = p != null ? p.transform : null; }
        if (_player == null) return;
        Anima best = null; float bd = Reach * Reach;
        foreach (GameObject go in Animal.wholePopulation)
        {
            if (go == null || !go.TryGetComponent(out Anima a) || a.death) continue;
            if (!FriendlyDuelCreatures.TryGet(a.SpeciesName, out _, out _)) continue;
            float d = (go.transform.position - _player.position).sqrMagnitude;
            if (d < bd) { bd = d; best = a; }
        }
        if (best != null) Begin(best);
    }

    static FriendlyDuel.Action? ReadAction()
    {
        if (GameKeys.UiKeyDown(KeyCode.Space)) return FriendlyDuel.Action.Block;
        if (GameKeys.UiKeyDown(KeyCode.LeftArrow)) return FriendlyDuel.Action.DodgeLeft;
        if (GameKeys.UiKeyDown(KeyCode.RightArrow)) return FriendlyDuel.Action.DodgeRight;
        if (GameKeys.UiKeyDown(KeyCode.DownArrow)) return FriendlyDuel.Action.Take;
        if (GameKeys.UiKeyDown(KeyCode.Alpha1)) return FriendlyDuel.Action.Pet;
        if (GameKeys.UiKeyDown(KeyCode.Alpha2)) return FriendlyDuel.Action.Play;
        if (GameKeys.UiKeyDown(KeyCode.Alpha3)) return FriendlyDuel.Action.Joke;
        if (GameKeys.UiKeyDown(KeyCode.Alpha4)) return FriendlyDuel.Action.Praise;
        if (GameKeys.UiKeyDown(KeyCode.Alpha5)) return FriendlyDuel.Action.Treat;
        return null;
    }

    void Report(FriendlyDuel.Resolution r)
    {
        string who = duel.creature.name;
        switch (r.how)
        {
            case FriendlyDuel.How.Blocked: Say($"Bloqueas: {r.attack.name}."); break;
            case FriendlyDuel.How.Dodged: Say($"Esquivas: {r.attack.name}."); break;
            case FriendlyDuel.How.Taken: Say($"Te dejas atinar: {who} se alegra."); break;
            case FriendlyDuel.How.Hit: Say(r.attack.kind == FriendlyDuel.Kind.Spell ? "Un hechizo no se bloquea: ¡te alcanza!" : "¡Te alcanza!"); break;
            case FriendlyDuel.How.Pet: Say($"Acaricias a {who}."); break;
            case FriendlyDuel.How.Play: Say($"Le mueves la mano y {who} intenta cazarla."); break;
            case FriendlyDuel.How.Joke: Say($"Le haces una broma a {who}."); break;
            case FriendlyDuel.How.Praise: Say($"Alabas a {who}."); break;
            case FriendlyDuel.How.Treat: Say($"Le das un premio a {who}."); break;
            case FriendlyDuel.How.NoTreats: Say("No te quedan premios."); break;
            case FriendlyDuel.How.NoAttack: Say("No hay ataque que parar: respóndele con cariño (1–5)."); break;
            case FriendlyDuel.How.NotNow: Say("Ahora no: ¡viene un ataque!"); break;
        }
    }

    void Finish()
    {
        string who = Cap(duel.creature.name);
        switch (duel.outcome)
        {
            case FriendlyDuel.Outcome.Bonded:
                FriendlyDuelCreatures.MarkBonded(_sanctuary, duel.creature.id);
                var (done, total) = FriendlyDuelCreatures.Count(_sanctuary);
                Say($"{who} descarga toda su fuerza, satisfecha: ¡vinculada! Poderosas superadas {done}/{total}." + (done >= total ? " Se abre el santuario siguiente." : ""));
                break;
            case FriendlyDuel.Outcome.Tired: Say($"{who} se cansa sin vincularse: otro día."); break;
            case FriendlyDuel.Outcome.Exhausted: Say("Te quedas sin energía."); break;
            case FriendlyDuel.Outcome.Frustrated: Say($"{who} se frustra y se va: déjate atinar alguna vez."); break;
        }
        End(duel.outcome.ToString());
    }

    void OnGUI()
    {
        if (duel == null && Time.unscaledTime > _lineUntil) return;
        float w = 420f, x = (Screen.width - w) / 2f, y = 12f;
        if (duel != null)
        {
            FriendlyDuel.State s = duel.state;
            GUI.Box(new Rect(x - 8, y - 6, w + 16, 128), "");
            GUI.Label(new Rect(x, y, w, 20), $"Duelo amistoso con {duel.creature.name} · premios {s.treats}"); y += 22;
            Bar(x, ref y, w, "Tu energía", s.energy, 1f, new Color(0.3f, 0.8f, 0.4f));
            Bar(x, ref y, w, "Su tensión", s.tension, duel.creature.tension, new Color(0.9f, 0.6f, 0.2f));
            Bar(x, ref y, w, "Frustración", s.frustration, 1f, new Color(0.85f, 0.3f, 0.3f));
            Bar(x, ref y, w, "Vínculo", s.satisfaction, 1f, new Color(0.4f, 0.6f, 1f), FriendlyDuel.Rules.BondThreshold);
            FriendlyDuel.Attack a = duel.Charging;
            if (a != null)
            {
                string side = a.side == FriendlyDuel.Side.Front ? "de frente" : a.side == FriendlyDuel.Side.Left ? "por la izquierda (esquiva →)" : "por la derecha (esquiva ←)";
                string can = a.kind == FriendlyDuel.Kind.Spell ? "hechizo: solo se esquiva" : "golpe: bloquea o esquiva";
                var st = new GUIStyle(GUI.skin.label) { normal = { textColor = new Color(1f, 0.35f, 0.3f) }, fontStyle = FontStyle.Bold };
                GUI.Label(new Rect(x, y + 4, w, 20), $"¡{a.name}! {side} · {can} · ↓ recibir · {duel.TimeLeft:0.0} s", st);
            }
            y += 26;
        }
        if (Time.unscaledTime < _lineUntil) GUI.Label(new Rect(x, y, w, 40), _line);
    }

    static void Bar(float x, ref float y, float w, string label, float v, float max, Color c, float mark = -1f)
    {
        GUI.Label(new Rect(x, y, 90, 18), label);
        Rect r = new Rect(x + 95, y + 4, w - 95, 10);
        GUI.DrawTexture(r, Texture2D.grayTexture);
        Color old = GUI.color; GUI.color = c;
        GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(max > 0f ? v / max : 0f), r.height), Texture2D.whiteTexture);
        if (mark >= 0f) { GUI.color = Color.white; GUI.DrawTexture(new Rect(r.x + r.width * mark - 1, r.y - 2, 2, r.height + 4), Texture2D.whiteTexture); }
        GUI.color = old;
        y += 18;
    }
}
