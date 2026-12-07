using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

/// <summary>
/// LIBRERÍA DE MORFOLOGÍA POR ESPECIE (lote M7, PB-171; portada de CodeShip `fauna/data/morfologia/*`, doc
/// docs/sistemas/morfologia-especies.md). Berón, 2026-12-07: «deberíamos tener una librería realista de la morfología de
/// cada especie para recrear sus huesos… los animales de sanctuary1 son creados con bloques para realizar movimientos
/// naturales y expresar emociones».
///
/// Cada especie es un ESQUELETO de bloques articulados: cada hueso (o segmento, en los insectos) cuelga de su articulación
/// en el marco de su padre, girado en su reposo, con su bloque alrededor y su rango de movimiento. Las medidas van en
/// fracciones del largo del cuerpo L; el dibujo (MorphFigure) multiplica por el largo real. Ejes: x a la derecha del
/// animal, y arriba, z delante; giros de Euler en radianes en el orden XYZ de three.js (Rx·Ry·Rz, MorphLibrary.Rot).
///
/// Los datos (83 especies: s1 con morsa, lobo, zorro, liebre, reno, buey almizclero y pingüinos; s3: 17 insectos de la
/// nave, 18 de fuera y 30 fases) están en MorphLibrary.Data.cs, GENERADO por tools/morfologia/gen.py; cada medida lleva su
/// fuente con etiqueta real/supuesto. Este archivo los lee una vez (perezoso) y los sirve por id.
/// Los insecto-humanos (lote M8) se leen de MorphLibrary.Humanoid.Data.cs (<see cref="Humanoids"/>); sus tareas, MorphHumanoid.
/// </summary>
public static partial class MorphLibrary
{
    public enum Tag { Real, Assumed }

    /// <summary>Una fuente: real (medida y citada) o supuesta (anatomía general o nuestra, a afinar en la fase 2).</summary>
    public struct Source
    {
        public Tag tag; public string text;
        public bool IsReal => tag == Tag.Real;
        public override string ToString() => (IsReal ? "[real] " : "[supuesto] ") + text;
    }

    /// <summary>Un número (o texto) con su fuente.</summary>
    public struct Datum { public float value; public string text; public Source source; public bool has; }

    public sealed class Bone
    {
        public string id, parent, role, color;
        public int side;              // −1 izquierda, 1 derecha, 0 en el eje
        public int index = -1;        // par de patas o segmento (−1: sin índice)
        public Vector3 at;            // la articulación, en el marco del padre (L)
        public Vector3 rest;          // giro de reposo (rad, Euler XYZ)
        public Vector3 center, size;  // el bloque: centro desde la articulación y tamaño (L)
        public bool hasRange; public Vector3 rangeMin, rangeMax;   // lo que puede girar desde el reposo (rad)
        public float folded;          // ala plegada bajo los élitros: ancho en reposo (0 = no se pliega)
        public bool translucent, soft;
        public Bone parentBone;
        public int order;             // posición en el esqueleto (los padres antes que los hijos)
    }

    public sealed class Movement
    {
        public string[] gestures = new string[0];
        public Datum stepHz, wingHz, wingAmp, gait, eats;
        public float wingPhase;            // desfase de las alas traseras (rad)
        public string run = "";            // «galope» | «brinco» | ""
        public bool upright, pounce;       // se yergue en alerta; salta al acecho
        public bool hasGlide; public float glideDihedral, glideSweep;
        public string walkStyle = "", alertStyle = "";   // «salto» | «bamboleo» | «cuatro-aletas»; «erguirse» | «cornear» | «colmillos»
        public bool Has(string g) => Array.IndexOf(gestures, g) >= 0;
    }

    public sealed class Phase { public string of, stage, development, type; }   // larva|pupa|ninfa; completo|incompleto

    public struct Measure { public string what; public Source source; }

    public sealed class Species
    {
        public string id, name, latin, where, plan;
        public int sanctuary;
        public Datum length;               // L (m)
        public Bone[] skeleton;
        public readonly Dictionary<string, Color> palette = new Dictionary<string, Color>();
        public Movement move = new Movement();
        public readonly List<Measure> measures = new List<Measure>();
        public Phase phase;                // solo plan «insecto-fase»
        public readonly Dictionary<string, Bone> byId = new Dictionary<string, Bone>();
        public Bone Bone(string boneId) => boneId != null && byId.TryGetValue(boneId, out var b) ? b : null;
        public IEnumerable<Bone> WithRole(string role) { foreach (var b in skeleton) if (b.role == role) yield return b; }
        public Color ColorOf(Bone b) => palette.TryGetValue(b.color, out var c) ? c : Color.magenta;
        public float Length => length.value;
    }

    // ── Acceso ──────────────────────────────────────────────────────────────────────────────────
    static List<Species> _all, _humanoids;
    static Dictionary<string, Species> _byId;

    /// <summary>Todas las especies, en el orden de CodeShip (nave, s1, pulpo, s1 más, fases, mamíferos y aves del s3).</summary>
    public static IReadOnlyList<Species> All { get { Load(); return _all; } }
    public static Species Get(string id) { Load(); return id != null && _byId.TryGetValue(id, out var s) ? s : null; }

    /// <summary>
    /// Los 17 INSECTO-HUMANOS (lote M8, plan «insecto-humano»): el esqueleto erguido de cada insecto adulto, ya resuelto en
    /// CodeShip (`insectoHumano`) y generado en MorphLibrary.Humanoid.Data.cs. No están en <see cref="All"/> (no son especies:
    /// son la forma erguida de una); <see cref="Get"/> los encuentra por «&lt;id&gt;-humano».
    /// </summary>
    public static IReadOnlyList<Species> Humanoids { get { Load(); return _humanoids; } }
    /// <summary>El insecto-humano de un insecto (abeja → abeja-humano), o null si no lo tiene.</summary>
    public static Species HumanoidOf(string insectId) => Get(insectId + "-humano");

    /// <summary>La fase (larva, pupa, ninfa) de un insecto de la nave, si la tiene.</summary>
    public static Species PhaseOf(string adult, string stage)
    {
        foreach (var s in All) if (s.phase != null && s.phase.of == adult && s.phase.stage == stage) return s;
        return null;
    }

    /// <summary>El ciclo de un insecto: sus fases en orden (larva, pupa o ninfa), sin el adulto.</summary>
    public static List<Species> CycleOf(string adult)
    {
        var r = new List<Species>();
        foreach (var st in new[] { "larva", "ninfa", "pupa" }) { var f = PhaseOf(adult, st); if (f != null) r.Add(f); }
        return r;
    }

    /// <summary>Euler XYZ de three.js (Rx·Ry·Rz, rad) como cuaternión de Unity (mismos números de matriz).</summary>
    public static Quaternion Rot(Vector3 e) =>
        Quaternion.AngleAxis(e.x * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(e.y * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(e.z * Mathf.Rad2Deg, Vector3.forward);

    // ── Lectura de los datos generados ──────────────────────────────────────────────────────────
    static void Load()
    {
        if (_all != null) return;
        _all = new List<Species>(); _humanoids = new List<Species>(); _byId = new Dictionary<string, Species>();
        Parse(Data, _all);
        Parse(HumanoidData, _humanoids);
    }

    static void Parse(string data, List<Species> into)
    {
        Species cur = null; var bones = new List<Bone>();
        void Close() { if (cur == null) return; cur.skeleton = bones.ToArray(); Link(cur); into.Add(cur); _byId[cur.id] = cur; bones = new List<Bone>(); }
        foreach (string raw in data.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length < 2) continue;
            string[] f = line.Split('|');
            switch (f[0])
            {
                case "S":
                    Close();
                    cur = new Species { id = f[1], name = f[2], latin = f[3], sanctuary = Int(f[4]), where = f[5], plan = f[6], length = Dat(f, 7) };
                    break;
                case "F": cur.phase = new Phase { of = f[1], stage = f[2], development = f[3], type = f[4] }; break;
                case "P":
                    foreach (string kv in f[1].Split(';')) { int i = kv.IndexOf('='); if (i > 0) cur.palette[kv.Substring(0, i)] = Hex(kv.Substring(i + 1)); }
                    break;
                case "M":
                {
                    var m = cur.move;
                    m.gestures = f[1].Split(',');
                    m.stepHz = Dat(f, 2); m.wingHz = Dat(f, 5); m.wingAmp = Dat(f, 8); m.wingPhase = Num(f[11]);
                    m.gait = Dat(f, 12); m.eats = Dat(f, 15);
                    m.run = f[18]; m.upright = f[19] == "1"; m.pounce = f[20] == "1";
                    m.hasGlide = f[21].Length > 0; m.glideDihedral = Num(f[21]); m.glideSweep = Num(f[22]);
                    m.walkStyle = f[23]; m.alertStyle = f[24];
                    break;
                }
                case "D": cur.measures.Add(new Measure { what = f[1], source = Src(f[2], f[3]) }); break;
                case "B":
                {
                    var b = new Bone
                    {
                        id = f[1], parent = f[2].Length > 0 ? f[2] : null, role = f[3], side = Int(f[4]), index = f[5].Length > 0 ? Int(f[5]) : -1,
                        at = V(f[6]), rest = V(f[7]), center = V(f[8]), size = V(f[9]), color = f[10], folded = Num(f[12]),
                        translucent = f[13].Contains("T"), soft = f[13].Contains("B"), order = bones.Count,
                    };
                    if (f[11].Length > 0) { string[] r = f[11].Split(';'); b.hasRange = true; b.rangeMin = V(r[0]); b.rangeMax = V(r[1]); }
                    bones.Add(b);
                    break;
                }
            }
        }
        Close();
    }

    static void Link(Species s)
    {
        foreach (var b in s.skeleton) s.byId[b.id] = b;
        foreach (var b in s.skeleton) b.parentBone = s.Bone(b.parent);
    }

    // Lectores compartidos con MorphBehaviours.
    internal static float Num(string s) => s.Length == 0 ? 0f : float.Parse(s, CultureInfo.InvariantCulture);
    internal static int Int(string s) => int.Parse(s, CultureInfo.InvariantCulture);
    internal static Vector3 V(string s)
    {
        if (s.Length == 0) return Vector3.zero;
        string[] c = s.Split(',');
        return new Vector3(Num(c[0]), Num(c[1]), Num(c[2]));
    }
    internal static Color Hex(string h)
    {
        int x = int.Parse(h, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new Color(((x >> 16) & 255) / 255f, ((x >> 8) & 255) / 255f, (x & 255) / 255f);
    }
    internal static Source Src(string tag, string text) => new Source { tag = tag == "R" ? Tag.Real : Tag.Assumed, text = text };
    static Datum Dat(string[] f, int i)
    {
        if (f.Length <= i || f[i].Length == 0) return default;
        var d = new Datum { has = true, text = f[i], source = Src(f[i + 1], f[i + 2]) };
        float.TryParse(f[i], NumberStyles.Float, CultureInfo.InvariantCulture, out d.value);
        return d;
    }
}
