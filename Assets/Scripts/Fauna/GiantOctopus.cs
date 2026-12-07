using System;
using System.Collections.Generic;

/// <summary>
/// EL PULPO GIGANTE DEL SANTUARIO 1 (PB-171 lote M2, docs/fauna/pulpo-gigante.md; portado de CodeShip <c>sanctuary-one/domain/pulpo.ts</c>,
/// <c>pulpo-miembro.ts</c> y <c>fauna/data/morfologia/pulpo.ts</c>, commit 85f426f). Lógica pura, sin escena:
///  · MIEMBRO (Berón 2026-11-29: «este pulpo será un miembro del santuario y tendrá su ciclo de vida de pulpo pero tendrá inteligencia humana…
///    cuando aprenda todo pasará a tener su propia jornada»): su especie para <see cref="AnimalMember"/> (Octopus vulgaris, 540 días; bebé,
///    joven, adulto, mayor), su día de cría y su jornada (guardias, alimentar orcas y focas, revisar y reparar los edificios-árbol).
///  · FORMA: las proporciones reales de su edad (<see cref="Proportions"/>): nace con los brazos de un tercio del manto y nada encoge nunca.
///  · HUEVO (rehecho en CodeShip T12, 2026-12-07): los estadios de Naef con las dos inversiones, nace el manto primero y sale por abajo, baja
///    a chorro por la boquilla al mar, y el globo queda vacío UNA HORA REAL antes del siguiente huevo (<see cref="Advance"/>, <see cref="LookAt"/>).
/// Fuentes: Mangold 1983; Iglesias et al. 2007, Aquaculture 266; Anderson et al. 2002, J. Molluscan Stud.; Deryckere et al. 2020, BMC Dev.
/// Biol. 20: 7 (estadios de Naef 1928); Fernández-Gago et al. 2017, Front. Physiol. 8: 462; Jereb et al. 2016 (FAO).
/// </summary>
public static class GiantOctopus
{
    public const string Id = "pulpo";

    // ── EL MIEMBRO ────────────────────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Días que vive (~18 meses, el extremo largo: como miembro no cría ni muere tras la puesta).</summary>
    public const float LifeDays = 540f;

    /// <summary>Su especie para <see cref="AnimalMember"/>: etapas reales, 12 lecciones (<see cref="GiantOctopusLessons"/>), día de cría y jornada.
    /// El tamaño (<c>grows</c> 0,2) es el del manto (ficción: el real crece ~100 veces); los brazos, que sí crecen mucho, los da <see cref="Proportions"/>.</summary>
    public static readonly AnimalMember.Species Species = new AnimalMember.Species
    {
        id = Id, name = "Pulpo gigante",
        stages = new[]
        {
            new AnimalMember.Stage(0, "Bebé (como una paralarva: los primeros dos meses)"),
            new AnimalMember.Stage(60, "Joven (asentado en el fondo)"),
            new AnimalMember.Stage(300, "Adulto (maduro hacia el año)"),
            new AnimalMember.Stage(450, "Mayor (la senescencia: come menos, la piel se aclara)"),
        },
        lifeDays = LifeDays, adultDays = Days.Adult, grows = 0.2f,
        lessons = GiantOctopusLessons.Ids,
        // Mientras aprende, un día de bebé (horas: supuesto).
        babyDay = new[]
        {
            new AnimalMember.Segment(0, "dormir", "Duerme en su guarida, bajo el globo"),
            new AnimalMember.Segment(8, "aprender", "Aprende y juega junto al globo"),
            new AnimalMember.Segment(20, "dormir", "Duerme en su guarida, bajo el globo"),
        },
        // Cuando sabe todo, su propia jornada (Berón 2026-11-29; horas: supuesto).
        workday = new[]
        {
            new AnimalMember.Segment(0, "dormir", "Duerme en su guarida, bajo el globo"),
            new AnimalMember.Segment(6, "guardia", "Hace guardia: recorre el mar entre los casquetes"),
            new AnimalMember.Segment(9, "alimentar", "Da de comer a los depredadores del mar (orcas y focas)"),
            new AnimalMember.Segment(11, "comer", "Come y descansa"),
            new AnimalMember.Segment(13, "revisar", "Revisa y repara los edificios-árbol"),
            new AnimalMember.Segment(17, "guardia", "Hace guardia"),
            new AnimalMember.Segment(20, "dormir", "Duerme en su guarida"),
        },
    };

    /// <summary>Mientras revisa los edificios-árbol (13–17 h), cuál le toca a esta hora: las cuatro horas repartidas entre los <paramref name="n"/> árboles.</summary>
    public static int TreeAt(float hour, int n) => AnimalMember.TurnAt(hour, 13f, 17f, n);

    // ── SU FORMA, POR EDAD ────────────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Días desde la eclosión (negativos: el embrión, ~30 días a 19 °C) del huevo, el esbozo (estadio VIII), el asentamiento y el adulto.</summary>
    public static class Days { public const float Egg = -30f, Bud = -22f, Settles = 60f, Adult = 300f; }

    /// <summary>Las proporciones de una edad, en largos de manto (ML), salvo <see cref="ml"/> (su largo de manto, en ML del recién nacido).</summary>
    public struct Proportions
    {
        public float days, ml, arm, thick, eye, head, mantle, web;
        public int suckers;   // segmentos de cada brazo con ventosa (de 8)
    }

    static float Lerp(float a, float b, float t) => a + (b - a) * Math.Max(0f, Math.Min(1f, t));
    /// <summary>Interpola por tramos (x creciente).</summary>
    static float Piecewise(float x, params float[] xy)
    {
        if (x <= xy[0]) return xy[1];
        for (int i = 2; i < xy.Length; i += 2)
            if (x <= xy[i]) return Lerp(xy[i - 1], xy[i + 1], (x - xy[i - 2]) / (xy[i] - xy[i - 2]));
        return xy[xy.Length - 1];
    }

    /// <summary>Las proporciones a <paramref name="days"/> de la eclosión. Del esbozo a la eclosión el embrión crece de una décima a su tamaño; después el
    /// manto crece un 20 % hasta adulto (ficción) mientras los brazos pasan de 0,3 a 3 mantos (real): el cuerpo parece menor sin encoger nunca.</summary>
    public static Proportions ProportionsAt(float days)
    {
        float d = Math.Max(Days.Egg, days);
        float e = Math.Max(0f, Math.Min(1f, (d - Days.Bud) / -Days.Bud));
        return new Proportions
        {
            days = d,
            ml = d < 0 ? 0.1f + 0.9f * e * e * (1.6f - 0.6f * e) : 1f + 0.2f * Math.Min(1f, d / Days.Adult),
            arm = d < 0 ? Lerp(0.12f, 0.3f, e) : Piecewise(d, 0, 0.3f, 35, 0.4f, Days.Settles, 1.1f, Days.Adult, 3f),
            thick = Piecewise(d, Days.Bud, 0.07f, 0, 0.1f, Days.Settles, 0.12f, Days.Adult, 0.14f),
            suckers = (int)Math.Round(Piecewise(d, -14, 0, 0, 3, 35, 7, 50, 8)),
            eye = Piecewise(d, Days.Bud, 0.12f, -10, 0.2f, 0, 0.2f, Days.Settles, 0.15f, Days.Adult, 0.12f),
            head = Piecewise(d, Days.Bud, 0.55f, 0, 0.62f, Days.Adult, 0.5f),
            mantle = Piecewise(d, Days.Bud, 0.6f, 0, 0.7f, Days.Adult, 0.6f),
            web = 0.2f,
        };
    }

    /// <summary>La cabeza (de la boca a la nuca) y dónde nace el manto, en ML.</summary>
    public const float HeadHeight = 0.38f, MantleAt = 0.34f;
    /// <summary>De punta a punta, en ML, recto con los brazos juntos (en el huevo o a chorro).</summary>
    public static float StraightLength(Proportions p) => MantleAt + 1f + p.arm;

    /// <summary>Tamaño en el globo (ficción, Berón 2026-11-22 y 2026-12-07): el recién nacido mide 0,4 del ancho del globo; el huevo, 1,25 recién
    /// nacidos de largo como en la realidad (medio globo) y 0,6 de ancho, algo más que el real para darse la vuelta dentro sin apretarse.</summary>
    public const float HatchlingOfGlobe = 0.4f, EggLength = 1.25f, EggWidth = 0.6f;
    /// <summary>El largo de manto del recién nacido, en largos del recién nacido.</summary>
    public static readonly float MlNewborn = 1f / StraightLength(ProportionsAt(0));
    /// <summary>Su largo de manto en metros a una edad, en un globo de <paramref name="globeAcross"/> m.</summary>
    public static float MantleMeters(float days, float globeAcross) => globeAcross * HatchlingOfGlobe * MlNewborn * ProportionsAt(days).ml;

    /// <summary>Su envergadura con los brazos abiertos (flotando), en anchos del globo: pequeña al nacer, llega a DOS TERCIOS del globo de joven
    /// (Berón 2026-11-28), cuando le han crecido los brazos.</summary>
    public static float Span(float days)
    {
        Proportions p = ProportionsAt(days);
        return 2f * (p.head * 0.22f + p.arm * 0.85f) * p.ml * MlNewborn * HatchlingOfGlobe;
    }

    /// <summary>El id del pulpo en la librería de morfología (<see cref="MorphLibrary"/>, lote M7): su esqueleto de adulto, con fuente.</summary>
    public const string MorphId = "pulpo";
    static readonly Dictionary<int, MorphLibrary.Species> _skeletons = new Dictionary<int, MorphLibrary.Species>();

    /// <summary>EL ESQUELETO DE SU EDAD (CodeShip <c>esqueletoPulpo(proporciones(dias))</c>): el de la librería de morfología (el adulto) con las
    /// proporciones de <paramref name="days"/>: brazos (largo, grosor, ventosas y membrana), cabeza, ojos y manto. Los mismos huesos siempre (la
    /// misma pose les vale). En ML de esa edad. Cacheado por día entero. Null si la librería no tiene el pulpo.</summary>
    public static MorphLibrary.Species SkeletonAt(float days)
    {
        int key = (int)Math.Floor(Math.Max(Days.Egg, days));
        if (_skeletons.TryGetValue(key, out var hit)) return hit;
        MorphLibrary.Species a = MorphLibrary.Get(MorphId);
        if (a == null) return null;
        Proportions p = ProportionsAt(key), ad = ProportionsAt(Days.Adult);
        float ra = p.arm / ad.arm, rt = p.thick / ad.thick, rh = p.head / ad.head, re = p.eye / ad.eye, rm = p.mantle / ad.mantle;
        var s = new MorphLibrary.Species { id = a.id, name = a.name, latin = a.latin, where = a.where, plan = a.plan, sanctuary = a.sanctuary, length = a.length, move = a.move, phase = a.phase };
        foreach (var kv in a.palette) s.palette[kv.Key] = kv.Value;
        s.measures.AddRange(a.measures);
        var bones = new MorphLibrary.Bone[a.skeleton.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            MorphLibrary.Bone o = a.skeleton[i];
            var b = new MorphLibrary.Bone
            {
                id = o.id, parent = o.parent, role = o.role, color = o.color, side = o.side, index = o.index, at = o.at, rest = o.rest, center = o.center, size = o.size,
                hasRange = o.hasRange, rangeMin = o.rangeMin, rangeMax = o.rangeMax, folded = o.folded, translucent = o.translucent, soft = o.soft, order = o.order,
            };
            bool inArm = o.parent != null && o.parent.StartsWith("brazo-");   // segmentos, ventosas y membrana (la raíz del brazo cuelga de la cabeza)
            if (inArm)
            {
                var k = new UnityEngine.Vector3(rt, rt, ra);
                b.at = UnityEngine.Vector3.Scale(o.at, k); b.center = UnityEngine.Vector3.Scale(o.center, k); b.size = UnityEngine.Vector3.Scale(o.size, k);
                // Las ventosas que aún no tiene (3 al nacer, 8 segmentos con ventosa a los 50 días), a cero.
                if (o.role == "ventosa" && int.TryParse(o.id.Substring(o.id.LastIndexOf('-') + 1), out int j) && j >= p.suckers) b.size = UnityEngine.Vector3.zero;
            }
            else if (o.role == "brazo") { b.at = new UnityEngine.Vector3(o.at.x * rh, o.at.y, o.at.z * rh); b.size = o.size * rt; }
            else if (o.role == "cabeza") b.size = new UnityEngine.Vector3(o.size.x * rh, o.size.y, o.size.z * rh);
            else if (o.role == "ojo") { b.at = new UnityEngine.Vector3(o.at.x * rh, o.at.y, o.at.z); b.size = o.size * re; }
            else if (o.role == "pupila") { b.at = o.at * re; b.size = o.size * re; }
            else if (o.role == "manto") b.size = new UnityEngine.Vector3(o.size.x * rm, o.size.y, o.size.z * rm);
            bones[i] = b;
        }
        foreach (var b in bones) { s.byId[b.id] = b; b.parentBone = b.parent != null && s.byId.TryGetValue(b.parent, out var pb) ? pb : null; }
        s.skeleton = bones;
        return _skeletons[key] = s;
    }

    // ── EL HUEVO EN EL GLOBO ──────────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Un estadio del huevo, desde una parte <c>at</c> del desarrollo (0 puesto … 1 nace … después, su salida al mar).</summary>
    public struct EggStage
    {
        public float at; public string naef, label;
        public EggStage(float at, string naef, string label) { this.at = at; this.naef = naef; this.label = label; }
    }

    /// <summary>El momento k de un día de desarrollo (negativo: antes de nacer).</summary>
    public static float KOf(float days) => 1f + days / -Days.Egg;

    /// <summary>Los estadios reales (Deryckere et al. 2020, tras Naef 1928), en el mes a 19 °C que aquí dura los minutos del ajuste.</summary>
    public static readonly EggStage[] Stages =
    {
        new EggStage(0f, "I–VI", "Segmentación: el blastodisco, un casquete de células sobre el vitelo, en el extremo libre del huevo"),
        new EggStage(0.18f, "VII", "Primera inversión: el embrión rodea el vitelo y pasa al extremo del pedúnculo"),
        new EggStage(KOf(Days.Bud), "VIII–X", "Esbozos de los órganos: manto, ojos y brazos, que miran al vitelo"),
        new EggStage(0.42f, "XI–XIII", "Los ojos se pigmentan; los brazos tienen sus tres primeras ventosas"),
        new EggStage(0.58f, "XIV–XVI", "Primeros cromatóforos; el vitelo externo, de su tamaño a un tercio"),
        new EggStage(0.72f, "XVII–XVIII", "Late el corazón y respira con el manto; el saco de la tinta"),
        new EggStage(0.8f, "XIX", "Segunda inversión: se da la vuelta, el manto hacia el extremo libre"),
        new EggStage(0.92f, "XX", "A punto de nacer: casi sin vitelo; la glándula de eclosión, lista en la punta del manto"),
        new EggStage(1f, "—", "Eclosión: la glándula de la punta del manto disuelve el corion y sale, el manto primero"),
        new EggStage(1.02f, "—", "Recién nacido (paralarva, brazos cortos): baja nadando a chorro hacia la boquilla"),
        new EggStage(1.075f, "—", "Pasa por la boquilla al mar (le sobra sitio: la boquilla es tres veces más ancha que él)"),
        new EggStage(1.1f, "—", "El globo, vacío: el siguiente huevo, dentro de una hora"),
    };

    /// <summary>Tras nacer: fuera del corion (→ Out), baja a la boquilla (→ Nozzle) y por ella al mar (→ Gone).</summary>
    public const float Out = 1.02f, Nozzle = 1.075f, Gone = 1.1f;
    /// <summary>Minutos reales que el globo queda vacío antes del siguiente huevo (Berón 2026-11-29: «no nacerán más pulpos gigantes hasta dentro de una hora»).</summary>
    public const float NextEggMinutes = 60f;
    /// <summary>La cola tras nacer (k desde 1), para un huevo de <paramref name="minutes"/>: la salida y la hora vacía.</summary>
    public static float LifeShare(float minutes) => Gone - 1f + NextEggMinutes / Math.Max(1e-6f, minutes);

    public static float Smooth(float x) { float t = Math.Max(0f, Math.Min(1f, x)); return t * t * (3f - 2f * t); }
    public static float Ramp(float k, float k0, float k1, float a, float b) => a + (b - a) * Smooth((k - k0) / (k1 - k0));

    public static EggStage StageAt(float k)
    {
        EggStage s = Stages[0];
        foreach (EggStage q in Stages) if (q.at <= k + 1e-6f) s = q;
        return s;
    }

    /// <summary>Lo que se dibuja en un momento (tamaños en largos del recién nacido; ángulos en radianes). Todo cambia de forma continua.</summary>
    public struct Look
    {
        public EggStage stage;
        public float days;              // edad desde la eclosión (negativa en el huevo): sus proporciones
        public bool body;               // se ve el cuerpo del embrión (desde el estadio VIII)
        public float cap, capPole;      // el blastodisco: su diámetro y dónde rodea el vitelo (0 extremo libre, abajo … π el del pedúnculo, arriba)
        public float yolk, yolkW;       // el vitelo externo
        public float turn, curl;        // la segunda inversión (0 manto arriba … 1 manto abajo) y cuánto se enrosca al darse la vuelta
        public float beat, chromato, eyeDark;
        public float chorion;           // el corion: 1 entero … 0 desvanecido
        public float @out, down, nozzle, jet;
    }

    public static Look LookAt(float k)
    {
        float kk = Math.Max(0f, Math.Min(Gone, k));
        float bud = KOf(Days.Bud);
        float yolk = kk < 0.58f ? Ramp(kk, bud, 0.58f, 1.12f, 0.62f) : kk < 0.8f ? Ramp(kk, 0.58f, 0.8f, 0.62f, 0.26f) : Ramp(kk, 0.8f, 0.99f, 0.26f, 0f);
        return new Look
        {
            stage = StageAt(kk),
            days = kk < 1f ? (kk - 1f) * -Days.Egg : 0f,
            body = kk >= bud,
            cap = Ramp(kk, 0f, 0.18f, 0.12f, 0.3f) * (1f - Smooth((kk - bud + 0.02f) / 0.06f)),
            capPole = Ramp(kk, 0.18f, bud - 0.02f, 0f, (float)Math.PI),
            yolk = yolk,
            yolkW = Math.Min(EggWidth * 0.92f, yolk * 0.55f),
            turn = Smooth((kk - 0.805f) / 0.03f),
            curl = Smooth((kk - 0.795f) / 0.015f) * (1f - Smooth((kk - 0.83f) / 0.015f)),
            beat = Ramp(kk, 0.72f, 0.78f, 0f, 1f),
            chromato = Ramp(kk, 0.58f, 0.95f, 0f, 1f),
            eyeDark = Ramp(kk, 0.42f, 0.55f, 0f, 1f),
            chorion = 1f - Ramp(kk, 1.01f, 1.05f, 0f, 1f),
            @out = Ramp(kk, 1f, Out, 0f, 1f),
            down = Ramp(kk, Out, Nozzle, 0f, 1f),
            nozzle = Ramp(kk, Nozzle, Gone, 0f, 1f),
            jet = Ramp(kk, 0.995f, 1.01f, 0f, 1f),
        };
    }

    /// <summary>El huevo es sólido solo mientras está entero: tras nacer no queda ninguna caja invisible.</summary>
    public static bool EggSolid(float k) => k < 1f;

    /// <summary>El reloj del huevo: avanza por segundos reales (los minutos del ajuste hasta nacer), luego la salida y una hora vacía, y otro huevo (k 0).</summary>
    public static float Advance(float k, float dtSeconds, float minutes)
    {
        float next = k + dtSeconds / (minutes * 60f);
        return next > 1f + LifeShare(minutes) ? 0f : next;
    }

    /// <summary>Segundos hasta el siguiente huevo mientras el globo está vacío (−1 si no lo está).</summary>
    public static float NextEggIn(float k, float minutes) => k >= Gone ? Math.Max(0f, (1f + LifeShare(minutes) - k) * minutes * 60f) : -1f;
}
