using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// LAS TAREAS DE LOS INSECTO-HUMANOS (lote M8, PB-171; portado de CodeShip `morfologia/insecto-humano-tareas.ts` @ 85f426f;
/// doc docs/sistemas/insecto-humanos-erguidos.md). Berón, 2026-12-07: «los insectos pueden convertirse en insecto-humanos,
/// pero en lugar de usar centauros como en Cold Sanctuary, usaremos dos piernas grandes, que serán sus patas traseras… y el
/// resto de patas serán como brazos con manos; tienen que tener animaciones por tarea, especialmente de clases de yoga».
///
/// El esqueleto erguido de cada insecto (`insectoHumano`, con su equilibrio ya resuelto) viene GENERADO en
/// MorphLibrary.Humanoid.Data.cs; las tareas (nombre, fuente, sobre qué se sostiene) y la Vrksasana resuelta por especie, en
/// MorphHumanoid.Data.cs (tools/morfologia/gen.py). Aquí, <see cref="Pose"/>: funciones puras del tiempo con los mismos
/// huesos y rangos humanos (cadera, rodilla, tobillo, hombro, codo, muñeca, dedos); después de componer, la pierna de atrás
/// se abre lo justo para que los dos pies pisen (Virabhadrasana), las caderas llevan los pies bajo el centro de masa y los
/// tobillos dejan la planta horizontal, el abdomen y las alas se apartan del suelo, las manos llegan al suelo (Balasana) y
/// lo más bajo queda a ras. El yoga va por respiraciones Ujjayi (8 s de inhalar y 8 de exhalar, como UpaYoga.cs): cada asana
/// se toma en 3 s, se sostiene 16 y se deshace en 3 (<see cref="InAsana"/>); al respirar, el abdomen se hincha.
/// </summary>
public static partial class MorphHumanoid
{
    public const string Yoga = "yoga", Chore = "tarea";

    /// <summary>Una tarea: «dos» pies, «izq»/«der» (sobre un pie), «suelo» (lo que toque), «sentado» o «aire» (volando).</summary>
    public sealed class Task
    {
        public string id, name, shortName, category, support, does;
        public MorphLibrary.Source source;
        public bool IsYoga => category == Yoga;
    }

    /// <summary>La Vrksasana de una especie, resuelta en CodeShip (`vrksasana-resuelta.ts`).</summary>
    public sealed class Tree
    {
        public readonly Dictionary<string, Vector3> giro = new Dictionary<string, Vector3>();
        public float pitch, roll;
        public float errSole, errLeg, errCm, errFacing;   // planta-muslo y centro de masa en largos de pierna; pierna en rad
    }

    /// <summary>Hueso de cada articulación (`hueso` de insecto-humano.ts): pares 0 y 1 = brazos, 2 = piernas.</summary>
    public const int LegPair = 2, Fingers = 3;
    public static readonly int[] ArmPairs = { 0, 1 };
    static string Side(int s) => s < 0 ? "izq" : "der";
    public static string Shoulder(int par, int s) => $"pata-{par}-{Side(s)}-coxa";
    public static string Elbow(int par, int s) => $"pata-{par}-{Side(s)}-tibia";
    public static string Hand(int par, int s) => $"pata-{par}-{Side(s)}-tarso";
    public static string Finger(int par, int s, int k, int f = 1) => $"pata-{par}-{Side(s)}-dedo-{k}" + (f > 1 ? $"-{f}" : "");
    public static string Thumb(int par, int s, int f = 1) => $"pata-{par}-{Side(s)}-pulgar" + (f > 1 ? $"-{f}" : "");
    public static string Hip(int s) => $"pata-{LegPair}-{Side(s)}-coxa";
    public static string Knee(int s) => $"pata-{LegPair}-{Side(s)}-tibia";
    public static string Foot(int s) => $"pata-{LegPair}-{Side(s)}-tarso";

    // ── Datos ───────────────────────────────────────────────────────────────────────────────────
    static List<Task> _tasks;
    static Dictionary<string, Tree> _trees;

    /// <summary>Las 16 tareas en el orden de CodeShip: 5 de cuello y hombros, 4 asanas, andar, coger, señalar y la jornada (T11).</summary>
    public static IReadOnlyList<Task> Tasks { get { Load(); return _tasks; } }
    public static Task TaskOf(string id) { foreach (var t in Tasks) if (t.id == id) return t; return null; }

    /// <summary>Los gestos de la librería en el insecto-humano (`TAREA_DE_GESTO`).</summary>
    public static string TaskOfGesture(string g)
    {
        switch (g)
        {
            case "volar": case "planear": case "cernirse": return "volar";
            case "comer": return "coger";
            case "alerta": return "senalar";
            case "calma": return "tadasana";
            default: return "andar-erguido";   // andar, nadar, correr, trepar
        }
    }

    static void Load()
    {
        if (_tasks != null) return;
        _tasks = new List<Task>(); _trees = new Dictionary<string, Tree>();
        Tree cur = null;
        foreach (string raw in Data.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length < 2) continue;
            string[] f = line.Split('|');
            switch (f[0])
            {
                case "K":
                    _tasks.Add(new Task { id = f[1], name = f[2], shortName = f[3], category = f[4], support = f[5], does = f[6], source = MorphLibrary.Src(f[7], f[8]) });
                    break;
                case "V":
                    cur = new Tree { pitch = MorphLibrary.Num(f[2]), roll = MorphLibrary.Num(f[3]), errSole = MorphLibrary.Num(f[4]), errLeg = MorphLibrary.Num(f[5]), errCm = MorphLibrary.Num(f[6]), errFacing = MorphLibrary.Num(f[7]) };
                    _trees[f[1]] = cur;
                    break;
                case "g": cur.giro[f[1]] = MorphLibrary.V(f[2]); break;
            }
        }
    }

    /// <summary>La Vrksasana resuelta de la especie (null si CodeShip no la guardó: entonces se equilibra con las caderas).</summary>
    public static Tree TreeOf(MorphLibrary.Species m) { Load(); return m != null && _trees.TryGetValue(m.id, out var v) ? v : null; }

    // ── El ritmo ────────────────────────────────────────────────────────────────────────────────
    const float TAU = Mathf.PI * 2f;
    /// <summary>Lo que se aparta del suelo lo que no es pie (L).</summary>
    const float Clearance = 0.03f;
    /// <summary>Una fase de la respiración Ujjayi (s): inhala 8, exhala 8.</summary>
    public const float Breath = 8f;
    /// <summary>Una asana: se toma en 3 s, se sostiene una respiración (16 s) y se deshace en 3.</summary>
    public const float AsanaIn = 3f, AsanaHold = 2f * Breath, AsanaOut = 3f;
    public const float AsanaCycle = AsanaIn + AsanaHold + AsanaOut;

    static float Smooth(float u) { float x = Mathf.Clamp01(u); return x * x * (3f - 2f * x); }
    static float Mod(float a, float n) => ((a % n) + n) % n;

    /// <summary>Cuánto de la asana hay en el instante t (0 de pie, 1 en la postura; `enAsana`).</summary>
    public static float InAsana(float t)
    {
        float u = Mod(t, AsanaCycle);
        if (u < AsanaIn) return Smooth(u / AsanaIn);
        if (u < AsanaIn + AsanaHold) return 1f;
        return 1f - Smooth((u - AsanaIn - AsanaHold) / AsanaOut);
    }

    // ── La pose ─────────────────────────────────────────────────────────────────────────────────
    static bool IsWing(string role) => role == "ala-anterior" || role == "ala-posterior";

    /// <summary>La pose de la tarea <paramref name="id"/> en el instante t (s) (`poseTarea`).</summary>
    public static MorphPose Pose(MorphLibrary.Species m, string id, float t)
    {
        var tarea = TaskOf(id) ?? TaskOf("tadasana");
        id = tarea.id;
        var meta = new Dictionary<string, Vector3>();
        var fijo = new Dictionary<string, Vector3>();
        var escala = new Dictionary<string, Vector3>();
        int[] lados = { -1, 1 };

        // Suma un giro dado para el lado derecho (el izquierdo se refleja).
        void Pon(Dictionary<string, Vector3> a, string bid, Vector3 d)
        {
            var h = m.Bone(bid);
            if (h == null) return;
            float s = h.side < 0 ? -1f : 1f;
            a.TryGetValue(bid, out Vector3 c);
            a[bid] = new Vector3(c.x + d.x, c.y + s * d.y, c.z + s * d.z);
        }
        void Put(string bid, Vector3 d) => Pon(meta, bid, d);
        void Always(string bid, Vector3 d) => Pon(fijo, bid, d);
        void Dedos(int par, int s, float c, float? indice = null, float? pulgar = null)
        {
            float ix = indice ?? c, pg = pulgar ?? c * 0.6f;
            for (int k = 0; k < Fingers; k++)
            {
                float cc = k == Fingers - 1 ? ix : c;
                Put(Finger(par, s, k), new Vector3(cc, 0f, 0f));
                Put(Finger(par, s, k, 2), new Vector3(cc, 0f, 0f));
            }
            Put(Thumb(par, s), new Vector3(pg, 0f, -Mathf.Abs(pg) * 0.5f));
            Put(Thumb(par, s, 2), new Vector3(pg, 0f, 0f));
        }
        void Antenas(float x, float y) { Always("antena-izq", new Vector3(x, y, 0f)); Always("antena-der", new Vector3(x, y, 0f)); }
        // La respiración: el abdomen se hincha al inhalar; el pecho sube un poco.
        void Respira(float k = 1f)
        {
            float r = Mathf.Sin(TAU * t / (2f * Breath));
            foreach (var h in m.skeleton) if (h.role == "abdomen") escala[h.id] = new Vector3(1f + 0.05f * k * r, 1f + 0.05f * k * r, 1f);
            Always("protorax", new Vector3(-0.04f * k * r, 0f, 0f));
        }
        void Abdomen(float first, float rest) { foreach (var h in m.skeleton) if (h.role == "abdomen") Put(h.id, new Vector3(h.index > 0 ? rest : first, 0f, 0f)); }
        void Wings(float x) { foreach (var h in m.skeleton) if (IsWing(h.role)) Put(h.id, new Vector3(x, 0f, 0f)); }

        float w = 1f;
        string igualaCadera = null; float igualaMin = 0f, igualaMax = 0f;   // la cadera de atrás se abre hasta que los pies pisen
        bool alcanza = false; float alcanzaMin = 0f, alcanzaMax = 0f;      // los brazos de arriba llegan al suelo (Balasana)
        float metaPitch = 0f, metaRoll = 0f;
        bool propio = false;   // la postura trae su equilibrio (la Vrksasana resuelta): las caderas no se mueven

        switch (id)
        {
            // ── Upa-yoga de cuello y hombros (UpaYoga.cs): 45° abajo, 35° atrás, 70° a los lados, 40° de lado. ──
            case "cuello-flexion":
            {
                float u = (1f - Mathf.Cos(TAU * t / (2f * Breath))) / 2f;
                Put("cabeza", new Vector3(-0.1f + (-0.6f + 1.38f * u), 0f, 0f));
                Antenas(0.1f * u, 0f);
                Respira();
                break;
            }
            case "cuello-giro":
                Put("cabeza", new Vector3(-0.1f, 1.22f * Mathf.Sin(TAU * t / (2f * Breath)), 0f));
                Respira();
                break;
            case "cuello-lado":
            {
                float a = 0.7f * Mathf.Sin(TAU * t / (2f * Breath));
                Put("cabeza", new Vector3(-0.1f, 0f, a));
                Antenas(0f, 0.15f * a);
                Respira();
                break;
            }
            case "cuello-rueda":
            {
                float ph = TAU * t / (2f * Breath);
                Put("cabeza", new Vector3(-0.1f + 0.5f * Mathf.Cos(ph), 0f, 0.6f * Mathf.Sin(ph)));
                Respira();
                break;
            }
            case "hombros-rueda":
            {
                float ph = TAU * t / (2f * Breath);
                foreach (int s in lados)
                    foreach (int par in ArmPairs)
                    {
                        float d = par == 0 ? 0f : 0.6f;
                        Put(Shoulder(par, s), new Vector3(0.25f * Mathf.Sin(ph - d), 0f, -0.12f * (1f + Mathf.Cos(ph - d))));
                    }
                Put("cabeza", new Vector3(-0.1f, 0f, 0f));
                Respira();
                break;
            }
            // ── Asanas (Iyengar 1966). ──
            case "tadasana":
                Put("cabeza", new Vector3(-0.1f, 0f, 0f));
                foreach (int s in lados) foreach (int par in ArmPairs) Put(Shoulder(par, s), new Vector3(0f, 0f, -0.08f));
                Antenas(-0.1f, 0f);
                Respira();
                w = InAsana(t);
                break;
            case "vrksasana":
            {
                // Resuelta una vez por especie en CodeShip: la planta derecha contra la cara interna del muslo izquierdo, la
                // pierna de apoyo vertical y el cuerpo algo inclinado sobre ella; los brazos de arriba sobre la cabeza con las
                // palmas juntas, los de abajo en oración. Si ni así se sostiene, las caderas lo equilibran.
                var v = TreeOf(m);
                if (v != null)
                {
                    foreach (var kv in v.giro) meta[kv.Key] = kv.Value;
                    propio = v.errCm < 0.01f;
                    if (propio) { metaPitch = v.pitch; metaRoll = v.roll; }
                }
                foreach (int s in lados) { Dedos(0, s, 0.1f); Dedos(1, s, 0.1f); }
                Antenas(-0.3f, 0f);
                Respira();
                w = InAsana(t);
                break;
            }
            case "virabhadrasana-1":
            {
                // Delante: el muslo casi horizontal y la tibia vertical; detrás, la pierna estirada (la ajusta «iguala»).
                Put(Hip(1), new Vector3(-1.0f, 0f, 0f));
                Put(Knee(1), new Vector3(1.0f, 0f, 0f));
                Abdomen(0.5f, 0.15f);
                Wings(0.8f);
                Put(Foot(1), Vector3.zero);
                Put(Hip(-1), new Vector3(0.6f, 0f, 0f));
                Put(Knee(-1), new Vector3(-0.1f, 0f, 0f));
                Put("mesotorax", new Vector3(-0.08f, 0f, 0f));
                Put("protorax", new Vector3(-0.15f, 0f, 0f));
                Put("cabeza", new Vector3(-0.45f, 0f, 0f));
                foreach (int s in lados)
                {
                    Put(Shoulder(0, s), new Vector3(-3.0f, -0.4f, -0.05f));
                    Put(Elbow(0, s), new Vector3(0.25f, 0f, 0f));
                    Put(Shoulder(1, s), new Vector3(0f, 0f, 1.5f));
                    Put(Elbow(1, s), new Vector3(0.25f, 0f, 0f));
                    Dedos(0, s, 0.1f);
                    Dedos(1, s, 0.15f);
                }
                Antenas(-0.35f, 0f);
                Respira();
                w = InAsana(t);
                igualaCadera = Hip(-1); igualaMin = 0f; igualaMax = 1.0f;
                break;
            }
            case "balasana":
            case "dormir":
            {
                bool sleep = id == "dormir";
                // El tronco tumbado hacia delante sobre los muslos, la frente en el suelo, de rodillas sobre los talones.
                Put("mesotorax", new Vector3(2.15f, 0f, 0f));
                Put("cabeza", new Vector3(0.6f, 0f, 0f));
                foreach (int s in lados)
                {
                    Put(Hip(s), new Vector3(-3.0f, 0f, 0f));
                    Put(Knee(s), new Vector3(2.22f, 0f, 0f));
                    Put(Foot(s), new Vector3(1.55f, 0f, 0f));
                    if (sleep)
                    {
                        // Dormir: Balasana sostenida, acurrucado, la frente entre los brazos.
                        Put(Shoulder(0, s), new Vector3(-2.4f, 0f, -0.2f));
                        Put(Elbow(0, s), new Vector3(-1.6f, 0f, 0f));
                        Put(Shoulder(1, s), new Vector3(-0.7f, 0f, 0.3f));
                        Put(Elbow(1, s), new Vector3(-0.4f, 0f, 0f));
                        Dedos(0, s, -0.5f);
                        Dedos(1, s, -0.5f);
                    }
                    else
                    {
                        Put(Shoulder(0, s), new Vector3(-3.15f, 0f, 0.15f));
                        Put(Elbow(0, s), new Vector3(0.25f, 0f, 0f));
                        Put(Hand(0, s), new Vector3(-0.4f, 0f, 0f));
                        Put(Shoulder(1, s), new Vector3(-0.7f, 0f, 0.3f));
                        Put(Elbow(1, s), new Vector3(0.2f, 0f, 0f));
                        Dedos(0, s, 0.2f);
                        Dedos(1, s, -0.3f);
                    }
                }
                Abdomen(-0.5f, -0.05f);
                Wings(-0.3f);
                if (sleep)
                {
                    Antenas(0.6f, 0f);
                    float r = Mathf.Sin(TAU * t / (4f * Breath));
                    foreach (var h in m.skeleton) if (h.role == "abdomen") escala[h.id] = new Vector3(1f + 0.04f * r, 1f + 0.04f * r, 1f);
                }
                else
                {
                    Antenas(0.4f, 0f);
                    Respira(1.4f);
                    w = InAsana(t);
                    alcanza = true; alcanzaMin = -3.6f; alcanzaMax = -1.8f;
                }
                break;
            }
            // ── Las básicas de tarea. ──
            case "andar-erguido":
            {
                float phi = TAU * (m.move.stepHz.has ? m.move.stepHz.value : 0.9f) * t;
                foreach (int s in lados)
                {
                    float ph = phi + (s < 0 ? Mathf.PI : 0f);
                    float hip = -0.42f * Mathf.Sin(ph);
                    float knee = 0.12f + 0.95f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(ph)), 1.5f);
                    Put(Hip(s), new Vector3(hip, 0f, 0f));
                    Put(Knee(s), new Vector3(knee, 0f, 0f));
                    Put(Foot(s), new Vector3(-(hip + knee) * 0.8f + 0.1f * Mathf.Max(0f, -Mathf.Cos(ph)), 0f, 0f));
                    // Los brazos a contratiempo de su pierna; los de abajo, más cortos.
                    Put(Shoulder(0, s), new Vector3(0.38f * Mathf.Sin(ph), 0f, 0f));
                    Put(Elbow(0, s), new Vector3(-0.35f - 0.2f * Mathf.Max(0f, -Mathf.Sin(ph)), 0f, 0f));
                    Put(Shoulder(1, s), new Vector3(0.25f * Mathf.Sin(ph), 0f, 0f));
                    Put(Elbow(1, s), new Vector3(-0.5f, 0f, 0f));
                    Dedos(0, s, -0.25f);
                    Dedos(1, s, -0.35f);
                }
                Put("mesotorax", new Vector3(0.05f, 0.1f * Mathf.Sin(phi), 0f));
                Put("cabeza", new Vector3(-0.1f, -0.08f * Mathf.Sin(phi), 0f));
                Antenas(-0.1f, 0.12f * Mathf.Sin(TAU * 0.9f * t));
                foreach (var h in m.skeleton) if (h.role == "abdomen") Put(h.id, new Vector3(0.04f * Mathf.Sin(2f * phi - Mathf.Max(0, h.index) * 0.5f), 0f, 0f));
                break;
            }
            case "coger":
            {
                // 5 s: se agacha (0–1,5), cierra la mano (2), sube con el objeto (2,5–4), lo sostiene y lo suelta (4,8).
                float u = Mod(t, 5f);
                float k = u < 1.5f ? Smooth(u / 1.5f) : u < 2.5f ? 1f : u < 4f ? 1f - Smooth((u - 2.5f) / 1.5f) : 0f;
                bool cierra = u > 2f && u < 4.8f;
                float inclina = 0.85f * k;
                Put("mesotorax", new Vector3(inclina, 0f, 0f));
                Put("cabeza", new Vector3(0.35f * k, 0f, 0f));
                foreach (int s in lados)
                {
                    float hip = -inclina - 0.6f * k, knee = 1.15f * k;
                    Put(Hip(s), new Vector3(hip, 0f, 0f));
                    Put(Knee(s), new Vector3(knee, 0f, 0f));
                    Put(Foot(s), new Vector3(-(inclina + hip + knee), 0f, 0f));
                    Put(Shoulder(1, s), new Vector3(-0.25f - 0.75f * k, -0.3f, -0.05f));
                    Put(Elbow(1, s), new Vector3(-0.15f - (cierra ? 0.5f * (1f - k) : 0f), 0f, 0f));
                    Dedos(1, s, cierra ? -1.35f : 0.15f, cierra ? -1.35f : 0.15f, cierra ? -0.9f : 0.2f);
                    Put(Shoulder(0, s), new Vector3(0f, 0f, 0.45f * k));
                    Put(Elbow(0, s), new Vector3(-0.5f, 0f, 0f));
                }
                Antenas(0.2f * k, 0f);
                break;
            }
            case "senalar":
            {
                float habla = Mathf.Sin(TAU * 3f * t);
                // El brazo de arriba derecho señala la pizarra con el índice; recorre lo escrito despacio.
                Put(Shoulder(0, 1), new Vector3(-1.75f + 0.15f * Mathf.Sin(TAU * 0.2f * t), 0f, 0.25f + 0.25f * Mathf.Sin(TAU * 0.1f * t)));
                Put(Elbow(0, 1), new Vector3(0.25f, 0f, 0f));
                Dedos(0, 1, -1.5f, 0.05f, -0.8f);
                // El de arriba izquierdo, en la cadera.
                Put(Shoulder(0, -1), new Vector3(0.25f, 0f, 0.55f));
                Put(Elbow(0, -1), new Vector3(-1.7f, 0f, 0f));
                Dedos(0, -1, -0.4f);
                // Los de abajo explican con las palmas abiertas, alternando.
                foreach (int s in lados)
                {
                    float ph = TAU * 0.6f * t + (s < 0 ? Mathf.PI : 0f);
                    Put(Shoulder(1, s), new Vector3(-0.45f - 0.25f * Mathf.Sin(ph), -0.2f, 0.3f));
                    Put(Elbow(1, s), new Vector3(-1.3f - 0.2f * Mathf.Cos(ph), 0f, 0f));
                    Put(Hand(1, s), new Vector3(-0.4f, 0f, 0.2f * Mathf.Sin(ph)));
                    Dedos(1, s, 0.15f);
                }
                // Mira a la pizarra y a la clase; las mandíbulas (o la probóscide) hablan.
                Put("cabeza", new Vector3(-0.1f, 0.1f + 0.35f * Mathf.Sin(TAU * 0.12f * t), 0f));
                Talk(m, Always, 0.2f, 0.15f, habla, 0.15f);
                Antenas(-0.3f, 0.15f * Mathf.Sin(TAU * 0.5f * t));
                break;
            }
            // ── La jornada (T11): comer sentado a la mesa, descansar en una rama, volar. ──
            case "sentado-comer":
            case "descansar":
            {
                bool come = id == "sentado-comer";
                foreach (int s in lados)
                {
                    Put(Hip(s), new Vector3(-Mathf.PI / 2f, 0f, 0.06f));
                    Put(Knee(s), new Vector3(come ? Mathf.PI / 2f : 1.05f, 0f, 0f));
                }
                // El abdomen y las alas, atrás: cuelgan por detrás del asiento.
                Abdomen(0.45f, 0.05f);
                Wings(0.6f);
                if (come)
                {
                    // Los de arriba, los antebrazos sobre la mesa; los de abajo llevan la comida a la boca, uno y luego el otro.
                    float u = (t % 4f) / 4f;
                    foreach (int s in lados)
                    {
                        Put(Shoulder(0, s), new Vector3(-0.75f, 0f, 0.12f));
                        Put(Elbow(0, s), new Vector3(-1.0f, 0f, 0f));
                        float sube = Mathf.Max(0f, Mathf.Sin(TAU * u + (s < 0 ? Mathf.PI : 0f)));
                        Put(Shoulder(1, s), new Vector3(-0.5f - 0.6f * sube, -0.25f, 0.1f));
                        Put(Elbow(1, s), new Vector3(-1.0f - 1.2f * sube, 0f, 0f));
                        Dedos(0, s, -0.2f);
                        Dedos(1, s, -0.9f * sube - 0.2f, -0.9f * sube - 0.2f, -0.6f * sube);
                    }
                    Put("cabeza", new Vector3(0.15f, 0f, 0f));
                    Talk(m, Always, 0.15f, 0.15f, Mathf.Sin(TAU * 1.5f * t), 0f);
                    Antenas(0.1f, 0.1f * Mathf.Sin(TAU * 0.3f * t));
                }
                else
                {
                    // Las manos sobre los muslos, la cabeza algo baja, las antenas caídas.
                    foreach (int s in lados)
                    {
                        Put(Shoulder(0, s), new Vector3(-0.35f, 0f, 0.1f));
                        Put(Elbow(0, s), new Vector3(-0.6f, 0f, 0f));
                        Put(Shoulder(1, s), new Vector3(-0.55f, 0f, 0.05f));
                        Put(Elbow(1, s), new Vector3(-0.5f, 0f, 0f));
                        Dedos(0, s, -0.3f);
                        Dedos(1, s, -0.3f);
                    }
                    Put("cabeza", new Vector3(0.3f, 0f, 0f));
                    Antenas(0.45f, 0f);
                }
                Respira(come ? 0.6f : 0.8f);
                break;
            }
            case "volar":
            {
                // El tronco algo adelante; las alas abiertas a los lados batiendo, los élitros levantados; las piernas
                // colgando atrás y los brazos recogidos ante el pecho.
                float hz = Mathf.Min(3f, MorphGestures.VisibleHz(m.move.wingHz.has ? m.move.wingHz.value : 100f) * 0.25f);
                float amp = Mathf.Min(0.8f, m.move.wingAmp.has ? m.move.wingAmp.value : 0.8f);
                float phi = TAU * hz * t;
                Put("mesotorax", new Vector3(0.45f, 0f, 0f));
                Put("cabeza", new Vector3(-0.4f, 0f, 0f));
                foreach (var h in m.skeleton)
                {
                    if (IsWing(h.role))
                    {
                        // (Del lado derecho: Pon refleja el izquierdo.)
                        float ry = Mathf.Abs(h.rest.y);
                        float des = h.role == "ala-posterior" ? m.move.wingPhase : 0f;
                        Always(h.id, new Vector3(-h.rest.x, -ry + 0.15f, amp * Mathf.Sin(phi + des)));
                    }
                    if (h.role == "elitro") Always(h.id, new Vector3(0f, -0.45f, 0.9f));
                    if (h.role == "halterio") Always(h.id, new Vector3(0f, 0f, -0.9f * Mathf.Sin(phi)));
                }
                foreach (int s in lados)
                {
                    Put(Hip(s), new Vector3(0.25f + 0.08f * Mathf.Sin(phi * 0.25f + (s < 0 ? 1f : 0f)), 0f, 0.05f));
                    Put(Knee(s), new Vector3(0.5f, 0f, 0f));
                    Put(Foot(s), new Vector3(0.5f, 0f, 0f));
                    Put(Shoulder(0, s), new Vector3(-0.6f, 0f, 0.15f));
                    Put(Elbow(0, s), new Vector3(-1.4f, 0f, 0f));
                    Put(Shoulder(1, s), new Vector3(-0.3f, 0f, 0.1f));
                    Put(Elbow(1, s), new Vector3(-1.6f, 0f, 0f));
                    Dedos(0, s, -0.6f);
                    Dedos(1, s, -0.6f);
                }
                Antenas(-0.4f, 0f);
                break;
            }
        }

        // La postura según cuánto se ha tomado, más lo de siempre; dentro de los rangos.
        var giro = new Dictionary<string, Vector3>();
        foreach (var kv in meta) giro[kv.Key] = kv.Value * w;
        foreach (var kv in fijo) { giro.TryGetValue(kv.Key, out Vector3 c); giro[kv.Key] = c + kv.Value; }
        ClampAll(m, giro);

        float cuPitch = metaPitch * w, cuRoll = metaRoll * w;
        List<MorphKinematics.WorldBlock> Mide() => MorphKinematics.WorldBlocks(m.skeleton, MorphKinematics.Frames(m.skeleton, giro, 0f, cuPitch, cuRoll), escala);
        float LegLength() { float a = 0f; foreach (string r in new[] { "coxa", "trocanter", "femur", "tibia" }) { var b = m.Bone($"pata-2-der-{r}"); if (b != null) a += b.size.y; } return a; }
        float largo = LegLength();
        void Mueve(string bid, Vector3 d) { giro.TryGetValue(bid, out Vector3 c); giro[bid] = c + d; ClampOne(m, giro, bid); }

        // Los dos pies a la misma altura: la cadera de atrás se abre lo justo (bisección), con el pie plano.
        if (igualaCadera != null && w > 0f)
        {
            string pie = igualaCadera.Substring(0, igualaCadera.Length - "coxa".Length) + "tarso";
            giro.TryGetValue(igualaCadera, out Vector3 g0);
            float Prueba(float v)
            {
                giro.TryGetValue(igualaCadera, out Vector3 c); giro[igualaCadera] = new Vector3(v, c.y, c.z);
                giro.TryGetValue(pie, out Vector3 p); giro[pie] = new Vector3(-v, p.y, p.z);
                var bs = Mide();
                return MorphKinematics.Lowest(bs, x => x == Foot(-1)) - MorphKinematics.Lowest(bs, x => x == Foot(1));
            }
            // Más abierta, el pie de atrás sube.
            float lo = Mathf.Min(g0.x, igualaMin * w), hi = Mathf.Max(igualaMin * w, igualaMax * w);
            if (Prueba(lo) < 0f && Prueba(hi) > 0f)
                for (int i = 0; i < 24; i++) { float mid = (lo + hi) / 2f; if (Prueba(mid) < 0f) lo = mid; else hi = mid; }
            Prueba((lo + hi) / 2f);
        }

        // El equilibrio sobre los pies: las caderas llevan los pies bajo el centro de masa; los tobillos dejan el pie plano.
        int[] sobre = tarea.support == "dos" || tarea.support == "sentado" ? lados : tarea.support == "izq" ? new[] { -1 } : tarea.support == "der" ? new[] { 1 } : new int[0];
        if (propio || tarea.support == "sentado") FeetFlat(m, giro, sobre, w, cuPitch, cuRoll);
        else if (sobre.Length > 0 && igualaCadera == null && largo > 0f)
            for (int i = 0; i < 8; i++)
            {
                var bs = Mide();
                Vector3 cm = MorphKinematics.CenterOfMass(bs);
                float pz = 0f, px = 0f;
                foreach (int s in sobre) { var b = Block(bs, Foot(s)); pz += b.center.z; px += b.center.x; }
                pz /= sobre.Length; px /= sobre.Length;
                float dx = Mathf.Asin(Mathf.Clamp((pz - cm.z) / largo, -0.4f, 0.4f)) * 0.8f;
                float dz = tarea.support == "dos" ? 0f : -Mathf.Asin(Mathf.Clamp((px - cm.x) / largo, -0.4f, 0.4f)) * 0.8f;
                if (Mathf.Abs(dx) < 1e-4f && Mathf.Abs(dz) < 1e-4f) break;
                foreach (int s in sobre) Mueve(Hip(s), new Vector3(dx, 0f, dz));
                FeetFlat(m, giro, sobre, w, cuPitch, cuRoll);
            }
        else FeetFlat(m, giro, sobre, w, cuPitch, cuRoll);

        // De pie, solo los pies tocan el suelo: el abdomen y las alas se echan atrás si bajan hasta él.
        if (sobre.Length > 0 && tarea.support != "sentado")
            for (int i = 0; i < 10; i++)
            {
                var bs = Mide();
                float planta = float.PositiveInfinity;
                foreach (int s in sobre) planta = Mathf.Min(planta, MorphKinematics.Lowest(bs, x => x == Foot(s)));
                bool cola = MorphKinematics.Lowest(bs, x => x.StartsWith("abdomen-") || x.StartsWith("cerco") || x.StartsWith("aguijon")) < planta + Clearance;
                bool alas = MorphKinematics.Lowest(bs, x => x.StartsWith("ala-") || x.StartsWith("elitro")) < planta + Clearance;
                if (!cola && !alas) break;
                foreach (var h in m.skeleton)
                {
                    if (cola && h.role == "abdomen") Mueve(h.id, new Vector3(h.index > 0 ? 0.04f : 0.1f, 0f, 0f));
                    if (alas && (IsWing(h.role) || h.role == "elitro")) Mueve(h.id, new Vector3(0.15f, 0f, 0f));
                }
            }

        // Balasana: los brazos de arriba bajan o suben lo justo para que las manos lleguen al suelo con las rodillas.
        if (alcanza && w > 0f)
        {
            bool Mano(string x) => x.StartsWith("pata-0-");
            bool Rodilla(string x) => x.StartsWith("pata-2-") && (x.EndsWith("-tibia") || x.EndsWith("-tarso") || x.EndsWith("-unas"));
            float Prueba(float x)
            {
                foreach (int s in lados) { string sid = Shoulder(0, s); giro.TryGetValue(sid, out Vector3 c); giro[sid] = new Vector3(x, c.y, c.z); ClampOne(m, giro, sid); }
                var bs = Mide();
                return MorphKinematics.Lowest(bs, Mano) - MorphKinematics.Lowest(bs, Rodilla);
            }
            float lo = alcanzaMin, hi = alcanzaMax;
            giro.TryGetValue(Shoulder(0, 1), out Vector3 s0);
            float x0 = s0.x;
            if (Prueba(lo) <= 0f) hi = lo;
            else if (Prueba(hi) >= 0f) lo = hi;
            else for (int i = 0; i < 20; i++) { float mid = (lo + hi) / 2f; if (Prueba(mid) > 0f) lo = mid; else hi = mid; }
            // Mezclado con la postura según cuánto se ha tomado.
            Prueba(x0 + ((lo + hi) / 2f - x0) * w);
        }

        // En el suelo: lo más bajo (los pies, o las rodillas y la frente en Balasana) a ras.
        var pose = new MorphPose { y = -MorphKinematics.Ground(Mide()), pitch = cuPitch, roll = cuRoll };
        foreach (var kv in giro) pose.rot[kv.Key] = kv.Value;
        foreach (var kv in escala) pose.scale[kv.Key] = kv.Value;
        return pose;
    }

    // ── En las escenas: la pose en caché (W5: nada de recalcular el equilibrio de cada figura en cada fotograma) ──
    /// <summary>Fotogramas por segundo de la caché de <see cref="CachedPose"/>.</summary>
    public const float CacheFps = 20f;
    static readonly Dictionary<(MorphLibrary.Species, string, int), MorphPose> _cache = new Dictionary<(MorphLibrary.Species, string, int), MorphPose>();

    /// <summary>El periodo (s) tras el que la tarea se repite igual (para la caché).</summary>
    public static float Period(MorphLibrary.Species m, string id)
    {
        switch (id)
        {
            case "tadasana": case "vrksasana": case "virabhadrasana-1": case "balasana": return AsanaCycle;
            case "andar-erguido": return 1f / (m.move.stepHz.has && m.move.stepHz.value > 0f ? m.move.stepHz.value : 0.9f);
            case "coger": return 5f;
            case "senalar": return 50f;          // 0,1 · 0,12 · 0,2 · 0,5 · 0,6 · 3 Hz
            case "sentado-comer": return 20f;    // 4 s por bocado, antenas a 0,3 Hz
            case "dormir": return 4f * Breath;
            case "volar":
            {
                float hz = Mathf.Min(3f, MorphGestures.VisibleHz(m.move.wingHz.has ? m.move.wingHz.value : 100f) * 0.25f);
                return hz > 0f ? 4f / hz : 1f;
            }
            default: return 2f * Breath;         // cuello, hombros, descansar: una respiración
        }
    }

    /// <summary>
    /// La pose de <see cref="Pose"/> redondeada a 1/<see cref="CacheFps"/> s y guardada (por especie, tarea y fotograma
    /// dentro de su periodo): muchas figuras de la misma especie haciendo lo mismo la calculan una vez. No modificar la pose devuelta.
    /// </summary>
    public static MorphPose CachedPose(MorphLibrary.Species m, string id, float t)
    {
        float period = Period(m, id);
        int n = Mathf.Max(1, Mathf.RoundToInt(period * CacheFps));
        int k = Mathf.RoundToInt(Mod(t, period) / period * n) % n;
        var key = (m, id, k);   // sin componer cadenas en cada fotograma
        if (_cache.TryGetValue(key, out var p)) return p;
        return _cache[key] = Pose(m, id, k * period / n);
    }

    /// <summary>Las mandíbulas (o la probóscide y los palpos) hablan o mastican.</summary>
    static void Talk(MorphLibrary.Species m, System.Action<string, Vector3> always, float jaw0, float jawK, float wave, float palp)
    {
        foreach (var h in m.skeleton) if (h.role == "mandibula-insecto") always(h.id, new Vector3(0f, jaw0 + jawK * wave, 0f));
        always("proboscide", new Vector3(0.1f * wave, 0f, 0f));
        if (palp != 0f) foreach (var h in m.skeleton) if (h.role == "palpo") always(h.id, new Vector3(palp * wave, 0f, 0f));
    }

    static MorphKinematics.WorldBlock Block(List<MorphKinematics.WorldBlock> bs, string id) { foreach (var b in bs) if (b.id == id) return b; return default; }

    /// <summary>
    /// Los pies de apoyo, planos en el suelo (`piesPlanos`): el tobillo gira lo justo para que la planta quede horizontal sin
    /// cambiar hacia dónde apunta el pie, dentro de su rango; <paramref name="w"/> es cuánto de la postura hay.
    /// </summary>
    static void FeetFlat(MorphLibrary.Species m, Dictionary<string, Vector3> giro, int[] sobre, float w, float pitch, float roll)
    {
        if (sobre.Length == 0) return;
        var mk = MorphKinematics.Frames(m.skeleton, giro, 0f, pitch, roll);
        foreach (int s in sobre)
        {
            string id = Foot(s);
            var h = m.Bone(id);
            if (h == null || h.parent == null || !mk.TryGetValue(h.parent, out var padre) || !mk.TryGetValue(id, out var pie)) continue;
            // Hacia dónde apunta el pie (su −y local), en horizontal.
            float psi = Mathf.Atan2(-pie.r.m1, -pie.r.m7);
            var deseo = MorphKinematics.R3.TMul(padre.r, MorphKinematics.R3.Euler(0f, psi, 0f) * MorphKinematics.R3.Euler(-Mathf.PI / 2f, 0f, 0f));
            Vector3 e = deseo.ToEuler();
            giro.TryGetValue(id, out Vector3 c);
            Vector3 plano = e - h.rest;
            giro[id] = c + (plano - c) * w;
            ClampOne(m, giro, id);
        }
    }

    static void ClampOne(MorphLibrary.Species m, Dictionary<string, Vector3> giro, string id)
    {
        if (!giro.TryGetValue(id, out Vector3 d)) return;
        var b = m.Bone(id);
        if (b == null || !b.hasRange) { giro.Remove(id); return; }
        giro[id] = new Vector3(Mathf.Clamp(d.x, b.rangeMin.x, b.rangeMax.x), Mathf.Clamp(d.y, b.rangeMin.y, b.rangeMax.y), Mathf.Clamp(d.z, b.rangeMin.z, b.rangeMax.z));
    }
    static void ClampAll(MorphLibrary.Species m, Dictionary<string, Vector3> giro) { foreach (string id in new List<string>(giro.Keys)) ClampOne(m, giro, id); }

    // ── Para las escenas (T11): andar avanzando de verdad, sentarse a su altura, el equilibrio ─────
    static readonly Dictionary<string, float> _speed = new Dictionary<string, float>();
    static readonly Dictionary<string, Vector2> _seat = new Dictionary<string, Vector2>();

    /// <summary>
    /// La velocidad de su marcha (L/s) para que el pie que pisa no resbale (`velocidadAndar`): la media, a lo largo de una
    /// zancada, de lo que va hacia atrás el pie más bajo respecto al cuerpo. El cuerpo avanza eso mismo (0,6–0,9 estaturas/s).
    /// </summary>
    public static float WalkSpeed(MorphLibrary.Species m)
    {
        if (_speed.TryGetValue(m.id, out float hit)) return hit;
        float hz = m.move.stepHz.has ? m.move.stepHz.value : 0.9f;
        const int N = 48;
        float dt = 1f / hz / N;
        Vector2[] Pies(float t)
        {
            var p = Pose(m, "andar-erguido", t);
            var bs = Blocks(m, p);
            var r = new Vector2[2];
            for (int k = 0; k < 2; k++) { var b = Block(bs, Foot(k == 0 ? -1 : 1)); float y = float.PositiveInfinity; foreach (var e in b.corners) y = Mathf.Min(y, e.y); r[k] = new Vector2(y, b.center.z); }
            return r;
        }
        float suma = 0f;
        var prev = Pies(0f);
        for (int i = 1; i <= N; i++)
        {
            var now = Pies(i * dt);
            int k = prev[0].x < prev[1].x ? 0 : 1;
            suma += Mathf.Max(0f, prev[k].y - now[k].y);
            prev = now;
        }
        return _speed[m.id] = suma * hz;
    }

    /// <summary>
    /// El asiento (L) en una postura sentada (`asiento`): x = su altura (lo más bajo de los muslos: el taburete o la rama van
    /// debajo), y = lo que queda delante del cuerpo (el medio de los muslos).
    /// </summary>
    public static Vector2 Seat(MorphLibrary.Species m, string task = "sentado-comer")
    {
        string key = m.id + "|" + task;
        if (_seat.TryGetValue(key, out var hit)) return hit;
        var bs = Blocks(m, Pose(m, task, 0f));
        float y = MorphKinematics.Lowest(bs, x => x.StartsWith("pata-2-") && x.EndsWith("-femur"));
        float z = 0f; int n = 0;
        foreach (var b in bs) if (b.id.StartsWith("pata-2-") && b.id.EndsWith("-femur")) { z += b.center.z; n++; }
        return _seat[key] = new Vector2(y, n > 0 ? z / n : 0f);
    }

    /// <summary>Los bloques de una pose en el mundo (L).</summary>
    public static List<MorphKinematics.WorldBlock> Blocks(MorphLibrary.Species m, MorphPose p)
        => MorphKinematics.WorldBlocks(m.skeleton, MorphKinematics.Frames(m.skeleton, p.rot, p.y, p.pitch, p.roll), p.scale);

    /// <summary>Lo que se apoya (`apoyo`): los ids de los bloques con alguna esquina a menos de <paramref name="tol"/> del suelo y su caja en x y z.</summary>
    public static (HashSet<string> ids, Vector2 x, Vector2 z) Support(List<MorphKinematics.WorldBlock> bs, float tol = 0.02f)
    {
        float y0 = MorphKinematics.Ground(bs);
        var ids = new HashSet<string>();
        Vector2 x = new Vector2(float.PositiveInfinity, float.NegativeInfinity), z = x;
        foreach (var b in bs)
            foreach (var e in b.corners)
                if (e.y < y0 + tol)
                {
                    ids.Add(b.id);
                    x = new Vector2(Mathf.Min(x.x, e.x), Mathf.Max(x.y, e.x));
                    z = new Vector2(Mathf.Min(z.x, e.z), Mathf.Max(z.y, e.z));
                }
        return (ids, x, z);
    }

    /// <summary>La estatura (L): de la planta a lo más alto, sin antenas (`estatura`).</summary>
    public static float Stature(MorphLibrary.Species m)
    {
        var bs = MorphKinematics.WorldBlocks(m.skeleton, MorphKinematics.Frames(m.skeleton));
        float top = float.NegativeInfinity, bottom = float.PositiveInfinity;
        foreach (var b in bs) { if (b.id.StartsWith("antena")) continue; foreach (var e in b.corners) { top = Mathf.Max(top, e.y); bottom = Mathf.Min(bottom, e.y); } }
        return top - bottom;
    }
}
