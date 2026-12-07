using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// LA INICIACIÓN POR PASOS (portada de CodeShip 85f426f: src/modules/sanctuary-one/data/iniciacion.ts y domain/iniciacion.ts;
/// docs/sistemas/iniciacion-por-pasos.md). Berón (2026-11-29, en CodeShip): «la iniciación… ahora mismo solo son animaciones,
/// pero debería pasar al modelo del microcosmos de Platón… por medio de retos se realizarían las animaciones… animaciones que
/// involucren a varios personajes… ya existen las jornadas para decidir al compañero».
/// Los 15 pasos, en orden: el examen de llegada como 8 RETOS DE EQUIPO en el hospital (<see cref="ArrivalExam.Beats"/>: el
/// recién llegado es el paciente y el médico de turno, el de la jornada, hace su parte; cada reto acertado se ve con su
/// animación en su sitio, <see cref="NewcomerInitiator"/>), la primera virtualización, la Magnate que lo lleva a la sala de yoga,
/// el upa-yoga de cuello con quien esté de turno (<see cref="AreaInitiator"/>), la República, la Magnate que lo lleva a la
/// cocina, el guiso por mayor con el cocinero de turno y el Liceo. Los microcosmos griegos (Academia, República, Liceo) los
/// porta el lote M5: hasta entonces la primera virtualización es la de siempre (Ambrosio) y la República y el Liceo se SALTAN
/// (<see cref="Skipped"/>). Datos y lógica pura; el progreso de cada recién llegado se apunta aquí (<see cref="Mark"/>).
/// </summary>
public static class InitiationSteps
{
    public enum Kind { Exam, Virtualization, Magnate, Area }

    public class Step
    {
        public string id, icon, title;
        public Kind kind;
        /// <summary>Examen: el id del paso de <see cref="ArrivalExam.Beats"/>.</summary>
        public string beat;
        /// <summary>Virtualización: el microcosmos de CodeShip (data/simulacion.ts) y la escena de aquí (vacía = aún no existe).</summary>
        public string micro, scene;
        /// <summary>Magnate y área: la iniciación de área que hace el trabajador de turno.</summary>
        public AreaInitiator.Kind area;
        /// <summary>Lo que dice la Magnate al recibirlo (pasos de la Magnate).</summary>
        public string says;
        /// <summary>Examen: el reto (un reto por paso del procedimiento real, con su fuente).</summary>
        public ChoreTemplate reto;
    }

    const string CS = "Cold Sanctuary, ArrivalExam y NewcomerInitiator (docs/areas/iniciacion-medica-investigacion.md); CodeShip, sanctuary-one/data/iniciacion.ts";

    static List<Step> _all;
    public static IReadOnlyList<Step> All { get { if (_all == null) Build(); return _all; } }

    public static Step Find(string id) { foreach (Step s in All) if (s.id == id) return s; return null; }

    /// <summary>El paso del examen con el id de <paramref name="beat"/> de <see cref="ArrivalExam.Beats"/>.</summary>
    public static Step OfBeat(string beat) { foreach (Step s in All) if (s.kind == Kind.Exam && s.beat == beat) return s; return null; }

    /// <summary>¿Se salta este paso? Un viaje a un microcosmos que aún no tiene escena aquí (la República y el Liceo, hasta M5).</summary>
    public static bool Skipped(Step s) => s.kind == Kind.Virtualization && string.IsNullOrEmpty(s.scene);

    // ── Lógica pura (CodeShip domain/iniciacion.ts) ──────────────────────────────────────────────────────────────

    /// <summary>El paso en que va: el primero sin hacer, en orden, saltando los que aún no existen (null: iniciado).</summary>
    public static Step Current(ICollection<string> done)
    {
        foreach (Step s in All) if (!Skipped(s) && (done == null || !done.Contains(s.id))) return s;
        return null;
    }

    /// <summary>Un paso hecho: solo cuenta el de ahora (van en orden). true si contó.</summary>
    public static bool Do(ISet<string> done, string id)
    {
        Step cur = Current(done);
        if (cur == null || cur.id != id) return false;
        done.Add(id);
        return true;
    }

    public static bool Initiated(ICollection<string> done) => Current(done) == null;

    /// <summary>«Iniciación 3 de 13» para el HUD (cuenta solo los pasos que existen ya).</summary>
    public static string Line(ICollection<string> done)
    {
        int n = 0, at = -1;
        Step cur = Current(done);
        foreach (Step s in All) { if (Skipped(s)) continue; if (s == cur) at = n; n++; }
        return at >= 0 ? $"Iniciación {at + 1} de {n}" : "Iniciado";
    }

    // ── El progreso de cada recién llegado ────────────────────────────────────────────────────────────────────────
    static readonly Dictionary<SanctuaryOnboarding, HashSet<string>> _done = new Dictionary<SanctuaryOnboarding, HashSet<string>>();

    public static HashSet<string> Done(SanctuaryOnboarding o)
    {
        if (o == null) return new HashSet<string>();
        if (!_done.TryGetValue(o, out HashSet<string> d)) _done[o] = d = new HashSet<string>();
        return d;
    }

    /// <summary>Apunta un paso hecho. Si llega fuera de orden (p. ej., el examen ya hecho al empezar, o una prueba que lanza solo
    /// la cocina), da por hechos los anteriores: el progreso nunca se queda atrás de lo que de verdad hizo.</summary>
    public static void Mark(SanctuaryOnboarding o, string id)
    {
        if (o == null || Find(id) == null) return;
        HashSet<string> d = Done(o);
        foreach (Step s in All) { d.Add(s.id); if (s.id == id) break; }
        Debug.Log($"[Iniciación] «{o.name}»: paso «{id}» hecho · {Line(d)}.");
    }

    /// <summary>Lo apunta la iniciación de área: al empezar, el paso de la Magnate que lo llevó; al terminar, el del área.</summary>
    public static void MarkArea(AreaInitiator.Kind k, SanctuaryOnboarding o, bool finished)
    {
        foreach (Step s in All)
            if (s.area == k && (finished ? s.kind == Kind.Area : s.kind == Kind.Magnate)) { Mark(o, s.id); return; }
    }

    public static string Line(SanctuaryOnboarding o) => Line(Done(o));

    /// <summary>Todo lo que falta en los datos (para las pruebas): pasos sin reto o sin su paso de examen, retos mal formados.</summary>
    public static string Validate()
    {
        var bad = new List<string>();
        var ids = new HashSet<string>();
        foreach (Step s in All)
        {
            if (!ids.Add(s.id)) bad.Add($"paso repetido «{s.id}»");
            if (s.kind != Kind.Exam) continue;
            if (System.Array.Find(ArrivalExam.Beats, b => b.id == s.beat) == null) bad.Add($"{s.id}: sin paso de examen «{s.beat}»");
            if (s.reto == null) { bad.Add($"{s.id}: sin reto"); continue; }
            string v = s.reto.Validate();
            if (v.Length > 0) bad.Add($"{s.id}: {v}");
            ArrivalExam.Beat beat = System.Array.Find(ArrivalExam.Beats, b => b.id == s.beat);
            if (beat != null && (beat.subs == null || beat.subs.Length != s.reto.exercises.Length)) bad.Add($"{s.id}: {s.reto.exercises.Length} retos y {beat.subs?.Length ?? 0} animaciones");
        }
        return string.Join("; ", bad);
    }

    // ── Los 15 pasos ──────────────────────────────────────────────────────────────────────────────────────────────

    static void Exam(string beat, string icon, string title, string scenario, string[] steps, string[] wrong, string source)
    {
        var t = new ChoreTemplate
        {
            id = "ini-" + beat, kind = "atender-paciente", category = ChoreCategory.Salud, title = title, scenario = scenario,
            source = source + "; " + CS, label = "real",
            exercises = ChoreKit.StepChain("ini-" + beat, 1, i => $"{title}: paso {i + 1}", steps, wrong),
        };
        foreach (CodeExercise e in t.exercises) if (string.IsNullOrEmpty(e.source)) e.source = t.source;
        _all.Add(new Step { id = "ini-" + beat, icon = icon, title = title, kind = Kind.Exam, beat = beat, reto = t });
    }

    static void Build()
    {
        _all = new List<Step>();
        Exam("recepcion", "📋", "Bienvenida, expediente y cuestionario", "El médico de turno te recibe en el hospital: el expediente que traes de casa y unas preguntas", new[]
        {
            "revisa en la tablet tu expediente: la analítica de los {6|24|1} meses previos, en ayunas",
            "te pregunta por síntomas: fiebre, tos o diarrea en los últimos días",
            "te pregunta por alergias a medicamentos, alimentos o látex",
            "comprueba tus vacunas: tétanos, gripe y triple vírica",
            "firmas el consentimiento del «banco de sangre andante»",
        }, new[] { "te saca sangre para repetir la analítica al llegar", "te hace la prueba de alergia en la piel" },
            "USAP, MA-WRK-0001 (analítica en los 6 meses previos, ayunas; vacunas; banco de sangre andante, NSF 1424)");
        Exam("biocontrol", "🥾", "Biocontrol: proteger la fauna y la flora", "En el lavabotas de la entrada: nada de semillas ni microbios de fuera para la fauna del santuario", new[]
        {
            "revisa con linterna el velcro, los bolsillos y los dobladillos",
            "cepilla el forro polar y aspira las semillas",
            "levantas un pie y luego el otro: te cepilla las suelas",
            "pisas la cubeta de Virkon S",
            "te lavas las manos {20|5|60} segundos y te pones la mascarilla",
        }, new[] { "entras con las botas de la ciudad sin lavar", "sacudes las semillas fuera, junto a las aves" },
            "COMNAP/SCAR, listas de bioseguridad (2019); USAP e IAATO, «Don't Pack a Pest»; NSF, guía de la gripe aviar H5N1");
        Exam("constantes", "🌡️", "Constantes: temperatura, oxígeno y tensión", "En la silla de exploración: temperatura, saturación de oxígeno y tensión arterial", new[]
        {
            "termómetro en el oído: tira del pabellón hacia arriba y atrás",
            "pinza de oxígeno en el índice, con la mano quieta y caliente",
            "espalda apoyada, pies en el suelo y {5|1|15} minutos de reposo sin hablar",
            "brazo apoyado a la altura del corazón; el manguito 3 cm sobre el codo",
            "tres lecturas: se descarta la primera",
        }, new[] { "cruzas las piernas y hablas mientras mide", "el manguito sobre la ropa gruesa" },
            "Guía de la hipertensión de Columbia Británica, apéndice A (posición y lecturas); Masimo, precisión de la pulsioximetría");
        Exam("auscultacion", "🩺", "Auscultación del corazón y los pulmones", "Sentado en la camilla: el médico escucha tu corazón y tus pulmones", new[]
        {
            "te sientas erguido, con el torso descubierto",
            "el diafragma del estetoscopio en los cuatro focos del corazón",
            "respiras hondo por la boca cuando te lo pide",
            "por la espalda, de arriba abajo, comparando los dos lados",
        }, new[] { "aguantas la respiración todo el rato", "ausculta por encima del abrigo" },
            "Bickley, L. S., Bates' Guide to Physical Examination (focos cardíacos y auscultación pulmonar comparada)");
        Exam("frotis", "🧪", "Frotis nasal (protege a la gente y a los animales)", "Un frotis para descartar gripe y otros virus que podrías pasar a la gente o a los animales", new[]
        {
            "inclinas la cabeza unos {70|20|120} grados hacia atrás y cierras los ojos",
            "te sujeta la frente",
            "el hisopo entra paralelo al paladar, hasta la distancia de la nariz a la oreja",
            "lo deja unos segundos, lo saca girándolo y lo mete en el tubo",
            "el tubo va al analizador: el resultado en 15 minutos",
        }, new[] { "el hisopo sube hacia los ojos", "con la cabeza inclinada hacia delante" },
            "CDC, póster de la toma de muestras de gripe (frotis nasofaríngeo); Universidad de Barcelona 2018 (zoonosis inversa en aves antárticas)");
        Exam("ecg", "💓", "Electrocardiograma de 12 derivaciones", "Tumbado en la camilla: diez electrodos y diez segundos de registro", new[]
        {
            "te tumbas boca arriba, relajado, con el torso y los tobillos descubiertos",
            "palpa el ángulo de Louis y baja al 4.º espacio intercostal: V1 y V2",
            "V4 en el 5.º espacio, en la línea medioclavicular; V3 entre V2 y V4",
            "V5 y V6 a la misma altura que V4, hacia el costado",
            "cuatro electrodos en las muñecas y los tobillos",
            "quieto {10|60|2} segundos: el registro",
        }, new[] { "V1 en el ombligo", "hablas durante el registro" },
            "ACT Ambulance Service, colocación de las 12 derivaciones del ECG");
        Exam("vacuna", "💉", "La vacuna que te falte", "La gripe de temporada, si te falta: en el músculo del hombro", new[]
        {
            "te sientas con el brazo relajado y colgando, el hombro descubierto",
            "busca el acromion y pincha unos {5|1|15} cm por debajo",
            "aguja a 90 grados, en el deltoides",
            "inyecta, retira y presiona con una gasa",
            "esperas 15 minutos en observación",
        }, new[] { "pincha en el codo", "la aguja tumbada a 15 grados" },
            "CDC, inyección intramuscular en adultos (deltoides, 90°, aguja de 22–25 G)");
        Exam("apto", "🪪", "Apto: las tres reglas del santuario", "El veredicto y las tres reglas que protegen a los animales", new[]
        {
            "el médico firma: apto",
            "regla 1: a {5|1|50} metros de los animales como mínimo",
            "regla 2: si enfermas, no te acerques a la fauna",
            "regla 3: botas limpias siempre, antes y después de cada colonia",
            "te da la mano y tu credencial",
        }, new[] { "puedes tocar a las aves si llevas guantes", "con fiebre puedes ir a la colonia" },
            "NSF, guía actualizada de la gripe aviar (5 m de las aves; descontaminar las botas); IAATO, protocolos de gripe aviar");

        // Luego, como en CodeShip (Berón 2026-11-29): el primer microcosmos, la Magnate lo lleva a la sala de yoga, el segundo
        // nivel (la República), la Magnate lo lleva a la cocina y el microcosmos de Aristóteles. La primera virtualización es la
        // Academia de Platón en CodeShip («era la de Ambrosio en Cold Sanctuary»): aquí sigue siendo Ambrosio hasta que M5 porte
        // la Academia; la República y el Liceo no tienen escena aún y se saltan.
        _all.Add(new Step { id = "ini-virtualizacion", icon = "🌀", kind = Kind.Virtualization, micro = "academia-platon", scene = NewcomerInitiator.FirstMicrocosmos,
            title = "Tu primera virtualización: vive su historia y vuelve" });
        _all.Add(new Step { id = "ini-magnate-yoga", icon = "🧘", kind = Kind.Magnate, area = AreaInitiator.Kind.Yoga,
            title = "La Magnate te recibe en la enfermería y te lleva a la sala de yoga",
            says = "Bienvenido de vuelta. Ahora, tu cuerpo: ven conmigo a la sala de yoga; quien esté de turno te dará tu primera clase" });
        _all.Add(new Step { id = "ini-yoga", icon = "🧘", kind = Kind.Area, area = AreaInitiator.Kind.Yoga, title = "Upa-yoga de cuello y hombros" });
        _all.Add(new Step { id = "ini-republica", icon = "🏛️", kind = Kind.Virtualization, micro = "republica-platon", scene = "",
            title = "Al segundo nivel: la República, dentro de la mente de Platón (vive su historia y vuelve)" });
        _all.Add(new Step { id = "ini-magnate-cocina", icon = "🍲", kind = Kind.Magnate, area = AreaInitiator.Kind.Kitchen,
            title = "La Magnate te espera al salir y te lleva a la cocina",
            says = "Ahora a la cocina: cocinarás con quien esté de turno para todo el personal" });
        _all.Add(new Step { id = "ini-cocina", icon = "🍲", kind = Kind.Area, area = AreaInitiator.Kind.Kitchen, title = "Cocinar por mayor para todo el personal" });
        _all.Add(new Step { id = "ini-aristoteles", icon = "📜", kind = Kind.Virtualization, micro = "aristoteles-liceo", scene = "",
            title = "Al microcosmos de Aristóteles: el Liceo y la Ética (vive su historia y vuelve)" });
    }
}
