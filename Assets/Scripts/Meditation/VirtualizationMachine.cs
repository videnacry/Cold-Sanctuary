using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The virtualization machine — the universal trigger for mob / Microcosmos missions,
/// present in every area (docs §3). Replaces the door-based KitchenEntrance flow.
///
/// Flow:
///   Player approaches → InteractionController shows the prompt.
///   Interact → ConfirmationPanel "¿Entrar a la simulación?"
///   Confirm  → onEnterAnimation (player enters machine + closes eyes) → MeditationSession.Open()
///              → black screen → mission menu → chosen mission plays.
///   Interact again while in a mission → ends it (MeditationSession.EndMission()).
/// </summary>
[RequireComponent(typeof(Collider))]
public class VirtualizationMachine : MonoBehaviour, IInteractable
{
    [Header("Area")]
    public string areaName = "esta zona";

    [Header("References")]
    [Tooltip("This area's reality-shift driver.")]
    public RealityShiftController shift;

    [Tooltip("Missions offered by this machine (only isAvailable ones are listed). Modo misión in-place.")]
    public MobMission[] missions;

    [Header("Mundo mob (escena propia)")]
    [Tooltip("Si se rellena, la máquina carga esta ESCENA de mundo mob (MobWorldLoader) en vez del " +
             "menú de misiones in-place. Debe estar en Build Settings (ver MobWorldSceneBuilder).")]
    public string mobWorldSceneName = "";

    [Header("Cinematic")]
    [Tooltip("Player entering the machine and closing eyes. Plays before the screen goes black.")]
    public UnityEvent onEnterAnimation;

    bool SceneMode => !string.IsNullOrEmpty(mobWorldSceneName);

    // ── IInteractable ─────────────────────────────────────────────────────────

    public string InteractLabel =>
        (!SceneMode && MeditationSession.Instance.IsInMission)
            ? "Salir de la simulación"
            : $"Usar la máquina de {areaName} (virtualización o simulación)";

    public bool CanInteract =>
        SceneMode
            ? (MobWorldLoader.Instance != null && !MobWorldLoader.Instance.IsBusy && !MobWorldLoader.Instance.IsInMobWorld)
            : (shift == null || !MeditationSession.Instance.IsBusy);   // sin microcosmos: solo virtualización

    public void Interact()
    {
        // VIRTUALIZACIÓN o SIMULACIÓN: la máquina sirve para las dos. Primero se elige (docs/sistemas/jornada-y-rotacion.md).
        if (!SceneMode && MeditationSession.Instance.IsInMission) { EnterSimulation(); return; }   // dentro de una misión in-place: salir
        ShowMenu();
    }

    /// <summary>SIMULACIÓN: el microcosmos (o el mundo mob) del área.</summary>
    public void EnterSimulation()
    {
        // Modo escena: cargar el mundo mob propio (salida vía WorldExitPortal dentro de la escena).
        if (SceneMode)
        {
            EnterWithTank(GameObject.FindGameObjectWithTag("Player")?.transform);   // ya se eligió en el diálogo
            return;
        }

        // Modo in-place (menú de misiones + RealityShiftController).
        if (shift == null) return;
        if (MeditationSession.Instance.IsInMission) { MeditationSession.Instance.EndMission(); return; }
        Confirm(OpenSession);
    }

    /// <summary>Entra al microcosmos POR EL TANQUE: máscara, subir, sumergirse y entonces cargar la escena. Sin tanque, directo.</summary>
    public void EnterWithTank(Transform who, string scene = null)
    {
        scene = string.IsNullOrEmpty(scene) ? mobWorldSceneName : scene;
        VirtualizationTank tank = GetComponentInChildren<VirtualizationTank>();
        if (tank != null && who != null) StartCoroutine(tank.Enter(who, () => MobWorldLoader.Instance.EnterMobWorld(scene)));
        else MobWorldLoader.Instance.EnterMobWorld(scene);
    }

    void Confirm(System.Action onConfirm)
    {
        if (ConfirmationPanel.Instance != null)
            ConfirmationPanel.Instance.Show(
                title:       "Máquina de virtualización",
                message:     $"¿Entrar a la simulación de {areaName}?",
                onConfirm:   () => onConfirm(),
                onCancel:    null,
                confirmText: "Entrar",
                cancelText:  "Cancelar");
        else
            onConfirm(); // fallback: no panel wired
    }

    void OpenSession()
    {
        MeditationSession.Instance.Open(
            missions,
            shift,
            enterAnimation: () => onEnterAnimation?.Invoke());
    }

    // ── Diálogo al TOCAR la máquina (o F): virtualización (misiones de trabajo, cada una en su escena) o simulación ──
    // Se elige con ↑/↓ + Intro o con clic (ChoiceDialog). Todas las misiones del catálogo son accesibles desde cualquier
    // máquina (las áreas sin máquina, como el laboratorio, el gimnasio, la obra o la guardia, por «otras áreas»).
    string _toast; float _toastUntil;

    System.Collections.Generic.List<WorkRoster.Mission> TodayMissions() =>
        AreaWork.Today(TimeController.timeController != null ? TimeController.timeController.Day : 0, ConstructionProject.All);

    /// <summary>Abre el diálogo de la máquina.</summary>
    public void ShowMenu()
    {
        if (ChoiceDialog.IsOpen) return;
        // Cada máquina, SOLO lo de su área: sus misiones de trabajo (virtualización) y su microcosmos (simulación), si lo hay.
        var opts = new System.Collections.Generic.List<string>();
        var acts = new System.Collections.Generic.List<System.Action>();
        if (areaName == "Cocina") { opts.Add("Virtualización: servicio a los turistas (eres el cocinero)"); acts.Add(() => ChooseId("coc_servicio")); }
        if (areaName == AreaWork.Hospital) { opts.Add("Virtualización: iniciar a un turista (examen de llegada, vacuna y normas)"); acts.Add(() => ChooseId("enf_iniciacion")); }
        opts.Add("Virtualización: misiones de trabajo de esta área"); acts.Add(() => ShowArea(areaName));
        if (SceneMode || shift != null) { opts.Add("Simulación: el microcosmos del área"); acts.Add(EnterSimulation); }
        // Simulaciones de COMPASIÓN (docs/microcosmos/compassion-simulations.md): momentos históricos reales, sobre esta misma área agrandada.
        if (areaName == "Cocina") { opts.Add("Simulación: Le Chambon-sur-Lignon, 1942 (el pueblo que escondió a miles)"); acts.Add(() => EnterWithTank(GameObject.FindGameObjectWithTag("Player")?.transform, "Microcosmos_LeChambon")); }
        if (areaName == AreaWork.Hospital) { opts.Add("Simulación: Irena Sendler, Varsovia 1942 (los niños del gueto)"); acts.Add(() => EnterWithTank(GameObject.FindGameObjectWithTag("Player")?.transform, "Microcosmos_IrenaSendler")); }
        // MITO (docs/microcosmos/microcosmos-myrmidons.md): Egina y los mirmidones, sobre la Construcción agrandada.
        if (areaName == "Construcción") { opts.Add("Simulación: Egina, el reino de los mirmidones (Éaco y Zeus)"); acts.Add(() => EnterWithTank(GameObject.FindGameObjectWithTag("Player")?.transform, "Microcosmos_Egina")); }
        // FÍSICA (docs/areas/atomic-plant.md): la escalera de la física vive en la planta atómica. «El microcosmos del área» (arriba) es el
        // de Newton, Curie y Einstein; Eratóstenes, el primer tramo, tiene el suyo.
        if (areaName == "Aula" && Application.CanStreamedLevelBeLoaded("Microcosmos_Eratostenes"))   // (2026-11-04) al Aula (la biblioteca de Alejandría)
            { opts.Add("Simulación: Eratóstenes mide la Tierra (~240 a. C.)"); acts.Add(() => EnterWithTank(GameObject.FindGameObjectWithTag("Player")?.transform, "Microcosmos_Eratostenes")); }
        // HISTORIAS (docs/microcosmos/microcosmos-historias.md): grandes figuras sobre el área que mejor las cuenta.
        foreach (var (area, label, scene) in StoryScenes)
            if (areaName == area) { string sc = scene; opts.Add(label); acts.Add(() => EnterWithTank(GameObject.FindGameObjectWithTag("Player")?.transform, sc)); }
        ChoiceDialog.Show($"Máquina de virtualización · {areaName}", opts.ToArray(), i => acts[i](), null, transform, 4.5f);
    }

    static readonly (string area, string label, string scene)[] StoryScenes =
    {
        ("Sala de Yoga", "Simulación: Patanjali y los ocho miembros del yoga", "Microcosmos_Patanjali"),
        ("Gimnasio",     "Simulación: la tregua de Navidad, Flandes 1914 (Primera Guerra Mundial)", "Microcosmos_Tregua1914"),
        (AreaWork.Hospital, "Simulación: Florence Nightingale en Escútari, 1854", "Microcosmos_Nightingale"),
        (AreaWork.Hospital, "Simulación: Siddhārtha y los cuatro encuentros (Buda)", "Microcosmos_Buda"),
        ("Mecánica",     "Simulación: los hermanos Wright, de la bicicleta al avión (1903)", "Microcosmos_Wright"),
        // BRUCE LEE (docs/microcosmos/microcosmos-bruce-lee.md): el microcosmos es el del DOJO, que sigue en obras y aún no tiene máquina; mientras,
        // se entra desde la del Gimnasio (la misma torre de Entrenamiento).
        ("Dojo (artes marciales)", "Simulación: Bruce Lee, del Wing Chun al Jeet Kune Do (1957–1971)", "Microcosmos_BruceLee"),
        ("Gimnasio",     "Simulación del Dojo: Bruce Lee, del Wing Chun al Jeet Kune Do (1957–1971)", "Microcosmos_BruceLee"),
        // PAKAL DE PALENQUE (docs/microcosmos/microcosmos-maya-pakal.md): pendiente de su piso representativo (un templo de los antepasados); hoy, el Huerto (la milpa).
        ("Huerto", "Simulación: Pakal de Palenque, el rey que renace como el maíz (683)", "Microcosmos_Pakal"),
        // LA TANDA 3 (docs/microcosmos/microcosmos-historias-3.md). Viena va en el piso de Música.
        ("Mecánica", "Simulación: Eloy Alfaro y el tren de Guayaquil a Quito (1908)", "Microcosmos_EloyAlfaro"),
        (AreaWork.Hospital, "Simulación: Galvarino vuelve con su gente (Arauco, 1557)", "Microcosmos_Galvarino"),
        ("Estudio Textil", "Simulación: Atahualpa y los incas: cómo vivían, Cajamarca (1532)", "Microcosmos_Atahualpa"),
        ("Sala de asambleas", "Simulación: la Gran Ley de la Paz de los Haudenosaunee (lago Onondaga)", "Microcosmos_GranLeyDeLaPaz"),
        ("Cocina", "Simulación: Cleopatra en Alejandría: los años sin crecida (42 a. C.)", "Microcosmos_Cleopatra"),
        ("Informática", "Simulación: las calculadoras de Langley: Johnson, Vaughan y Jackson (1962)", "Microcosmos_Langley"),
        ("Música", "Simulación: Beethoven en Viena: el estreno de la Novena (1824)", "Microcosmos_Beethoven"),
        ("Aula", "Simulación: Descartes en Leiden: el Discurso del método (1637)", "Microcosmos_Descartes"),
        (AreaWork.Hospital, "Simulación: Ernesto Guevara y Alberto Granado en San Pablo (1952)", "Microcosmos_CheGuevara"),
        ("Sala de asambleas", "Simulación: el Congreso de los Diputados: la moción de censura de 2018", "Microcosmos_PedroSanchez"),
        ("Sala de asambleas", "Simulación: Lincoln en Gettysburg (1863)", "Microcosmos_Lincoln"),
        ("Sala de asambleas", "Simulación: la Feria de las Hazañas de presidentes", "Microcosmos_Hazanas"),
        // LOS MICROCOSMOS GRIEGOS (docs/microcosmos/microcosmos-grecia.md): la Academia abre la República; el Liceo, el último viaje.
        ("Aula", "Simulación: la Academia de Platón (Atenas, 360 a. C.)", GreekMicrocosmos.Academia),
        ("Aula", "Simulación: la República de Platón, Calípolis (en su mente)", GreekMicrocosmos.Republica),
        ("Sala de asambleas", "Simulación: la República de Platón, Calípolis (en su mente)", GreekMicrocosmos.Republica),
        ("Aula", "Simulación: el Liceo de Aristóteles y la Ética (330 a. C.)", GreekMicrocosmos.Liceo),
        // LOS FAMOSOS (docs/microcosmos/microcosmos-famosos.md): una historia de su vida pública, en su pueblo real.
        ("Sala de Yoga", "Simulación: Sadhguru en Velliangiri: el Dhyanalinga (1999)", "Microcosmos_Sadhguru"),
        (LaunchSite.ControlArea, "Simulación: Elon Musk en Hawthorne: el Falcon 1 llega a órbita (2008)", "Microcosmos_ElonMusk"),
        (LaunchSite.ControlArea, "Simulación: Omelek, el día del lanzamiento del Falcon 1 (Kwajalein, 2008)", "Microcosmos_ElonMuskOmelek"),
        ("Dojo (artes marciales)", "Simulación: Goku en la aldea de la montaña (homenaje original)", "Microcosmos_Goku"),
        ("Gimnasio", "Simulación del Dojo: Goku en la aldea de la montaña (homenaje original)", "Microcosmos_Goku"),
        ("Informática", "Simulación: Bill Gates y Paul Allen en Albuquerque: el BASIC del Altair (1975)", "Microcosmos_BillGates"),
        ("Estudio Textil", "Simulación: Warren Buffett y la señora B en Omaha: un apretón de manos (1983)", "Microcosmos_WarrenBuffett"),
        ("Aula", "Simulación: MacKenzie Scott y Prairie View A&M: dar sin condiciones (2020)", "Microcosmos_MacKenzieScott"),
        ("Huerto", "Simulación: Uagadugú 2024: tractores para los productores (Ibrahim Traoré)", "Microcosmos_IbrahimTraore"),
        ("Música", "Simulación: grandes aportes de las canciones (seis que cambiaron algo)", "Microcosmos_GrandesCanciones"),
        ("Música", "Simulación: Public Enemy en Long Island: el noticiero del barrio (1989)", "Microcosmos_PublicEnemy"),
        ("Música", "Simulación: U2 en Belfast: el concierto del Sí (1998)", "Microcosmos_U2"),
        ("Música", "Simulación: Bob Marley y los Wailers: de Trench Town al One Love Peace Concert (1978)", "Microcosmos_Wailers"),
        ("Sala de Ballet", "Simulación: BLACKPINK en Seúl: cuatro aprendizas ante el espejo (2016)", "Microcosmos_Blackpink"),
        ("Gimnasio", "Simulación de la Sala de Ballet: BLACKPINK en Seúl (2016)", "Microcosmos_Blackpink"),
        ("Música", "Simulación: Michael Jackson y los suyos en Gary: una familia del acero (1966)", "Microcosmos_MichaelJackson"),
        ("Música", "Simulación: John Lennon y Yoko Ono en Montreal: una cama por la paz (1969)", "Microcosmos_JohnLennon"),
        ("Música", "Simulación: Bad Bunny en Vega Baja: del empaque del súper a SoundCloud (2016)", "Microcosmos_BadBunny"),
        ("Aula", "Simulación: Shakira en Barranquilla: el colegio Pies Descalzos de La Playa (2009)", "Microcosmos_Shakira"),
        // Científicos e históricos (docs/microcosmos/microcosmos-cientificos.md): el pueblo donde ocurrió, sobre el área que mejor lo cuenta.
        ("Aula", "Simulación: Pitágoras en Crotona: el número, la música y Milón (~530 a. C.)", "Microcosmos_Pitagoras"),
        ("Aula", "Simulación: Heródoto en Egipto: «el don del río» (~450 a. C.)", "Microcosmos_Herodoto"),
        ("Aula", "Simulación: al-Juarismi en Bagdad: el álgebra y los números indios (~820)", "Microcosmos_AlJuarismi"),
        ("Planta Atómica", "Simulación: Newton en Woolsthorpe: el año de la peste (1665–1666)", "Microcosmos_Newton"),
        ("Biología", "Simulación: Edward Jenner en Berkeley: la primera vacuna (1796)", "Microcosmos_Jenner"),
        ("Sala de asambleas", "Simulación: Bolívar en Angostura: el Congreso y el Orinoco (1819)", "Microcosmos_Bolivar"),
        ("Aula", "Simulación: Nietzsche en Sils Maria: caminar y el eterno retorno (1881)", "Microcosmos_Nietzsche"),
        ("Química", "Simulación: Marie y Pierre Curie: el polonio y el radio (París, 1898)", "Microcosmos_Curie"),
        ("Construcción", "Simulación: Tesla en Colorado Springs: el rayo artificial (1899)", "Microcosmos_Tesla"),
        ("Planta Atómica", "Simulación: Einstein en Berna: el año milagroso (1905)", "Microcosmos_Einstein"),
        ("Química", "Simulación: Clair Patterson: la edad de la Tierra y el plomo (1953)", "Microcosmos_Patterson"),
        ("Central Nuclear", "Simulación: Chernóbil 1986: Ananenko, Bespalov y Baranov bajan al agua", "Microcosmos_Chernobil"),
    };

    void ShowArea(string area)
    {
        var list = new System.Collections.Generic.List<WorkRoster.Mission>();
        foreach (WorkRoster.Mission m in TodayMissions()) if (m.area == area) list.Add(m);
        var opts = new System.Collections.Generic.List<string>();
        foreach (WorkRoster.Mission m in list) opts.Add($"{m.title} ({m.hours:0.#} h)");
        opts.Add("← Volver");
        ChoiceDialog.Show($"Virtualización · {area}", opts.ToArray(), i => { if (i >= list.Count) ShowMenu(); else Choose(list[i]); }, ShowMenu, transform, 4.5f);
    }

    void ChooseId(string id)
    {
        foreach (WorkRoster.Mission m in TodayMissions()) if (m.id == id) { Choose(m); return; }
        foreach (WorkRoster.Mission m in AreaWork.Catalog) if (m.id == id) { Choose(m.Copy()); return; }
    }

    void Choose(WorkRoster.Mission m)
    {
        // Cada virtualización tiene SU ESCENA (Virtual_<clave>), con una copia del área real y de su gente: se entra por el
        // tanque y se carga. (Si aún no se ha generado, se juega en el área real como respaldo.)
        string scene = VirtualMissions.SceneName(m.id);
        if (Application.CanStreamedLevelBeLoaded(scene) && MobWorldLoader.Instance != null && !MobWorldLoader.Instance.IsInMobWorld)
        {
            VirtualMissionRunner.Pending = m;
            EnterWithTank(GameObject.FindGameObjectWithTag("Player")?.transform, scene);
            return;
        }
        Transform who = GameObject.FindGameObjectWithTag("Player")?.transform;
        VirtualizationTank tank = GetComponentInChildren<VirtualizationTank>();
        Transform front = tank != null && tank.front != null ? tank.front : transform;
        Transform area = transform.parent != null ? transform.parent : transform;
        void Go()
        {
            if (who != null) WorkdayDirector.Teleport(who, front.position + Vector3.up * 0.1f);
            VirtualInPlace.Begin(m, area, front);
        }
        if (tank != null && who != null) StartCoroutine(tank.Enter(who, Go)); else Go();
    }

    // Al TOCARLA el jugador se muestra el diálogo (no hace falta pulsar nada).
    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player") || !CanInteract) return;
        if (MobWorldLoader.HasInstance && (MobWorldLoader.Instance.IsBusy || MobWorldLoader.Instance.IsInMobWorld)) return;
        ShowMenu();
    }

    void OnGUI()
    {
        if (Time.time < _toastUntil) GUI.Box(new Rect(Screen.width * 0.5f - 220, 60, 440, 28), _toast);
    }

    // ── Startup / Gizmos ────────────────────────────────────────────────────────

    void Start()
    {
        var col = GetComponent<Collider>();
        if (col != null && !col.isTrigger) col.isTrigger = true;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.4f, 0.7f, 1f, 0.35f);
        var col = GetComponent<Collider>();
        if (col != null) Gizmos.DrawCube(col.bounds.center, col.bounds.size);
    }
}
