using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// LA GALERÍA DE CONDUCTAS (lote M7, PB-171; portada de CodeShip `morfologia/conductas*.ts`, T18 y T20). Berón,
/// 2026-12-07: «sería ideal que la galería muestre más comportamientos del animal, como es de madre, cómo se defiende,
/// cómo ataca, cómo interactúa con otros de la misma especie, cómo pone huevos o da a luz, cómo duerme, cómo caza, cómo
/// construye el nido, cómo nace, fases de metamorfosis; se pueden poner filtros… serían animaciones que incorporarían a
/// más individuos».
///
/// Cada conducta es una escena corta que se repite: su REPARTO (la madre y sus crías, la pareja, el grupo, la presa o el
/// depredador de otra especie, el nido o el huevo) y, para cada actor, una SECUENCIA de pasos (qué hace, dónde, hacia
/// dónde mira, de qué tamaño). Las medidas van en largos del protagonista (el adulto = 1): las escalas relativas son las
/// reales. Cada conducta lleva su fuente con etiqueta. 276 conductas de 50 especies, en MorphBehaviours.Data.cs
/// (GENERADO por tools/morfologia/gen.py). Las dibuja MorphBehaviourStage.
/// </summary>
public static partial class MorphBehaviours
{
    public sealed class Category { public string id, name, what; }

    /// <summary>Un paso: desde t hace esto; posición, rumbo, cabeceo, balanceo y tamaño se interpolan hasta el siguiente.</summary>
    public sealed class Step
    {
        public float t;
        public string action;                    // null = sigue con lo que hacía
        public bool hasAt; public Vector3 at;    // largos del protagonista: x derecha, y arriba, z delante
        public bool hasHeading; public float heading;   // rad; 0 = +z, π/2 = +x
        public bool hasPitch; public float pitch;
        public bool hasRoll; public float roll;
        public bool hasScale; public float scale;
        public bool hasVisible; public bool visible;
    }

    public sealed class Actor
    {
        public string id, role, species, shape, label;   // species (de la librería) o shape (forma simple)
        public bool hasSize; public float size;          // largos del protagonista
        public bool hasSizeSource; public MorphLibrary.Source sizeSource;
        public bool hasColor; public Color color;
        public readonly List<Step> steps = new List<Step>();
    }

    public struct Moment { public float t; public string text; }

    public sealed class Behaviour
    {
        public string species, id, category, name, describe, medium, pending;
        public string[] also = new string[0];
        public MorphLibrary.Source source;
        public bool hasSurface; public float surface;
        public float duration;
        public readonly List<Actor> cast = new List<Actor>();
        public readonly List<Moment> moments = new List<Moment>();
        public bool In(string cat) => category == cat || System.Array.IndexOf(also, cat) >= 0;
    }

    /// <summary>El estado de un actor en un instante.</summary>
    public struct ActorState
    {
        public string action; public float since;   // segundos desde que empezó a hacerlo
        public Vector3 at; public float heading, pitch, roll, scale; public bool visible;
    }

    /// <summary>Los papeles que son de la especie del protagonista.</summary>
    public static readonly HashSet<string> SpeciesRoles = new HashSet<string> { "adulto", "madre", "padre", "cria", "pareja", "grupo", "rival" };

    // ── Acceso ──────────────────────────────────────────────────────────────────────────────────
    static List<Behaviour> _all; static List<Category> _cats; static Dictionary<string, string> _actionNames;
    static Dictionary<string, List<Behaviour>> _bySpecies;

    public static IReadOnlyList<Behaviour> All { get { Load(); return _all; } }
    public static IReadOnlyList<Category> Categories { get { Load(); return _cats; } }
    public static IReadOnlyList<Behaviour> Of(string species) { Load(); return species != null && _bySpecies.TryGetValue(species, out var l) ? l : (IReadOnlyList<Behaviour>)new Behaviour[0]; }
    public static Behaviour Get(string species, string id) { foreach (var b in Of(species)) if (b.id == id) return b; return null; }
    public static Category CategoryOf(string id) { foreach (var c in Categories) if (c.id == id) return c; return null; }

    /// <summary>El nombre de una acción («Duerme», «Tumbada»…); los gestos con su nombre de la librería.</summary>
    public static string ActionName(string a)
    {
        Load();
        if (a == null) return "";
        if (_actionNames.TryGetValue(a, out var s)) return s;
        return GestureNames.TryGetValue(a, out s) ? s : a;
    }
    public static readonly Dictionary<string, string> GestureNames = new Dictionary<string, string>
    {
        { "andar", "Andar" }, { "volar", "Volar" }, { "nadar", "Nadar" }, { "comer", "Comer" }, { "alerta", "Alerta" }, { "calma", "Calma" },
        { "correr", "Correr" }, { "planear", "Planear" }, { "cernirse", "Cernirse" }, { "trepar", "Trepar" },
    };

    // ── El tiempo de la escena ──────────────────────────────────────────────────────────────────
    static float Smooth(float k) => k * k * (3f - 2f * k);
    static float LerpAng(float a, float b, float k)
    {
        float d = (b - a) % (Mathf.PI * 2f);
        if (d > Mathf.PI) d -= Mathf.PI * 2f;
        if (d < -Mathf.PI) d += Mathf.PI * 2f;
        return a + d * k;
    }
    static float Wrap(float t, float dur) => dur > 0f ? ((t % dur) + dur) % dur : t;

    /// <summary>
    /// El estado del actor en t (s; se repite cada `duration`): la acción y la visibilidad del último paso empezado; la
    /// posición, el rumbo, el cabeceo, el balanceo y el tamaño, interpolados (suave) entre su último dato y el siguiente,
    /// cada campo por su lado (un paso sin posición no detiene el movimiento). Como `estadoActor` de CodeShip.
    /// </summary>
    public static ActorState StateOf(Actor a, float t, float duration)
    {
        float tt = Wrap(t, duration);
        var st = new ActorState { action = "quieto", since = tt, visible = true };
        foreach (var p in a.steps)
        {
            if (p.t > tt) break;
            if (p.action != null) { st.action = p.action; st.since = tt - p.t; }
            if (p.hasVisible) st.visible = p.visible;
        }
        st.at = Field(a, tt, p => p.hasAt, p => p.at, Vector3.zero, (x, y, k) => Vector3.LerpUnclamped(x, y, k));
        st.heading = Field(a, tt, p => p.hasHeading, p => p.heading, 0f, LerpAng);
        st.pitch = Field(a, tt, p => p.hasPitch, p => p.pitch, 0f, Mathf.LerpUnclamped);
        st.roll = Field(a, tt, p => p.hasRoll, p => p.roll, 0f, Mathf.LerpUnclamped);
        st.scale = Field(a, tt, p => p.hasScale, p => p.scale, 1f, Mathf.LerpUnclamped);
        return st;
    }

    static T Field<T>(Actor a, float tt, System.Func<Step, bool> has, System.Func<Step, T> get, T def, System.Func<T, T, float, T> mix)
    {
        Step prev = null, next = null;
        foreach (var p in a.steps)
        {
            if (!has(p)) continue;
            if (p.t <= tt) prev = p; else { next = p; break; }
        }
        if (prev == null) return next != null ? get(next) : def;
        if (next == null) return get(prev);
        return mix(get(prev), get(next), Smooth((tt - prev.t) / (next.t - prev.t)));
    }

    /// <summary>El rótulo del momento en t.</summary>
    public static string MomentAt(Behaviour c, float t)
    {
        float tt = Wrap(t, c.duration);
        string txt = null;
        foreach (var m in c.moments) if (m.t <= tt) txt = m.text;
        return txt;
    }

    /// <summary>Las especies que pasan los filtros (santuario 0 = todos; plan y categoría null = todos).</summary>
    public static List<MorphLibrary.Species> Filter(int sanctuary, string plan, string category)
    {
        var r = new List<MorphLibrary.Species>();
        foreach (var s in MorphLibrary.All)
        {
            if (sanctuary != 0 && s.sanctuary != sanctuary) continue;
            if (!string.IsNullOrEmpty(plan) && s.plan != plan) continue;
            if (!string.IsNullOrEmpty(category))
            {
                bool any = false;
                foreach (var b in Of(s.id)) if (b.In(category)) { any = true; break; }
                if (!any) continue;
            }
            r.Add(s);
        }
        return r;
    }

    // ── Lectura de los datos generados ──────────────────────────────────────────────────────────
    static void Load()
    {
        if (_all != null) return;
        _all = new List<Behaviour>(); _cats = new List<Category>(); _actionNames = new Dictionary<string, string>();
        _bySpecies = new Dictionary<string, List<Behaviour>>();
        Behaviour cur = null; Actor act = null;
        foreach (string raw in Data.Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.Length < 2) continue;
            string[] f = line.Split('|');
            switch (f[0])
            {
                case "K": _cats.Add(new Category { id = f[1], name = f[2], what = f[3] }); break;
                case "N": _actionNames[f[1]] = f[2]; break;
                case "C":
                    cur = new Behaviour
                    {
                        species = f[1], id = f[2], category = f[3], also = f[4].Length > 0 ? f[4].Split(',') : new string[0], name = f[5], describe = f[6],
                        source = MorphLibrary.Src(f[7], f[8]), medium = f[9], hasSurface = f[10].Length > 0, surface = MorphLibrary.Num(f[10]),
                        duration = MorphLibrary.Num(f[11]), pending = f[12].Length > 0 ? f[12] : null,
                    };
                    _all.Add(cur);
                    if (!_bySpecies.TryGetValue(cur.species, out var l)) _bySpecies[cur.species] = l = new List<Behaviour>();
                    l.Add(cur);
                    act = null;
                    break;
                case "T": cur.moments.Add(new Moment { t = MorphLibrary.Num(f[1]), text = f[2] }); break;
                case "A":
                    act = new Actor
                    {
                        id = f[1], role = f[2], species = f[3].Length > 0 ? f[3] : null, shape = f[4].Length > 0 ? f[4] : null,
                        hasSize = f[5].Length > 0, size = MorphLibrary.Num(f[5]), hasSizeSource = f[6].Length > 0, label = f[8].Length > 0 ? f[8] : null,
                        hasColor = f[9].Length > 0,
                    };
                    if (act.hasSizeSource) act.sizeSource = MorphLibrary.Src(f[6], f[7]);
                    if (act.hasColor) act.color = MorphLibrary.Hex(f[9]);
                    cur.cast.Add(act);
                    break;
                case "p":
                    act.steps.Add(new Step
                    {
                        t = MorphLibrary.Num(f[1]), action = f[2].Length > 0 ? f[2] : null,
                        hasAt = f[3].Length > 0, at = MorphLibrary.V(f[3]),
                        hasHeading = f[4].Length > 0, heading = MorphLibrary.Num(f[4]),
                        hasPitch = f[5].Length > 0, pitch = MorphLibrary.Num(f[5]),
                        hasRoll = f[6].Length > 0, roll = MorphLibrary.Num(f[6]),
                        hasScale = f[7].Length > 0, scale = MorphLibrary.Num(f[7]),
                        hasVisible = f[8].Length > 0, visible = f[8] == "1",
                    });
                    break;
            }
        }
    }
}
