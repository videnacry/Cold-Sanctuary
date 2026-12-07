using System.Collections.Generic;
using System.Globalization;
using System.Linq;

/// <summary>
/// UN ANIMAL GIGANTE COMO MIEMBRO DEL SANTUARIO (PB-171 lote M1, docs/fauna/miembro-animal.md; portado de CodeShip
/// <c>fauna/domain/miembro-animal.ts</c>, commit 85f426f). Berón 2026-11-29 para el pulpo y 2026-12-07 para la abeja: «la
/// abeja gigante debe seguir la lógica del pulpo… que luego sea miembro del santuario, entrenado para realizar tareas
/// adecuadas a su tamaño». Lo común, puro (sin escena):
///  · nace de su globo o su celda un día del santuario (un día del santuario es un día de su vida): tiene EDAD, las
///    ETAPAS de vida de su especie, un TAMAÑO que crece hasta adulto y una VIDA que se acaba;
///  · aprende LECCIONES EN ORDEN, como un bebé humano (hablar, dibujar, su entrenamiento): solo cuenta la siguiente;
///  · mientras aprende vive su DÍA DE CRÍA; cuando sabe todas, tiene SU JORNADA de tareas (la reparte <see cref="WorkRoster"/>);
///  · las horas de un tramo se reparten POR TURNOS entre n sitios (los árboles que revisa el pulpo…).
/// Cada especie trae sus etapas, lecciones y día en un <see cref="Species"/> (el pulpo, lote M2; la abeja, lote M10).
/// Se guarda entre partidas con <see cref="AnimalMemberStore"/>.
/// </summary>
public class AnimalMember
{
    /// <summary>Una etapa de su vida, desde una edad en días.</summary>
    public struct Stage { public float from; public string label; public Stage(float from, string label) { this.from = from; this.label = label; } }

    /// <summary>Un tramo de su día, desde una hora (0–24): qué hace ahí (<c>what</c>, el id de la tarea; <c>label</c>, lo que se lee).</summary>
    public struct Segment
    {
        public float from; public string what, label;
        public Segment(float from, string what, string label) { this.from = from; this.what = what; this.label = label; }
        public override string ToString() => $"{from:00.#}h {label}";
    }

    /// <summary>Lo de cada especie: sus etapas, cuánto vive, cuánto crece, sus lecciones en orden, su día de cría y su jornada.</summary>
    public class Species
    {
        public string id, name;
        public Stage[] stages;
        public float lifeDays, adultDays, grows;    // grows: lo que crece sobre su tamaño al nacer (0,5 = un 50 %; un insecto tras su última muda, 0)
        public string[] lessons;                    // ids, en orden
        public Segment[] babyDay, workday;          // ordenados por hora
    }

    /// <summary>Su especie (<see cref="Species.id"/>).</summary>
    public string species;
    /// <summary>Su número (el primero que nace es el 1).</summary>
    public int n;
    /// <summary>Cuándo nació: día del santuario + hora / 24.</summary>
    public float born;
    /// <summary>Las lecciones que ha aprendido (ids, en orden).</summary>
    public readonly List<string> lessons = new List<string>();

    public AnimalMember(string species, int n, float born, IEnumerable<string> lessons = null)
    {
        this.species = species; this.n = n; this.born = born;
        if (lessons != null) this.lessons.AddRange(lessons);
    }

    /// <summary>El instante del santuario: día + hora / 24.</summary>
    public static float Now(int day, float hour) => day + hour / 24f;

    public float Age(float now) => System.Math.Max(0f, now - born);
    public Stage StageAt(Species s, float now) => LastFrom(s.stages, x => x.from, Age(now));
    /// <summary>Su tamaño como parte de su tamaño al nacer: crece <c>grows</c> hasta <c>adultDays</c> y luego se queda.</summary>
    public float SizeAt(Species s, float now) => 1f + (s.adultDays > 0f ? System.Math.Min(1f, Age(now) / s.adultDays) : 1f) * s.grows;
    public bool AliveAt(Species s, float now) => Age(now) < s.lifeDays;

    /// <summary>La siguiente lección que enseñarle, en orden (null: las sabe todas).</summary>
    public string NextLesson(Species s) => s.lessons.FirstOrDefault(l => !lessons.Contains(l));
    /// <summary>Aprende una lección: solo cuenta la siguiente. Devuelve si la aprendió.</summary>
    public bool Learn(Species s, string id)
    {
        if (id == null || NextLesson(s) != id) return false;
        lessons.Add(id);
        return true;
    }
    public bool KnowsAll(Species s) => s.lessons.All(lessons.Contains);

    /// <summary>Qué dice un día a una hora (cualquier hora: da la vuelta a las 24).</summary>
    public static Segment SegmentAt(Segment[] day, float hour) => LastFrom(day, x => x.from, ((hour % 24f) + 24f) % 24f);
    /// <summary>Qué hace a una hora: su jornada si sabe todas sus lecciones; si no, su día de cría.</summary>
    public Segment SegmentAt(Species s, float hour) => SegmentAt(KnowsAll(s) ? s.workday : s.babyDay, hour);

    /// <summary>Las horas de <paramref name="from"/> a <paramref name="to"/> repartidas por turnos entre <paramref name="n"/> sitios: a quién le toca a <paramref name="hour"/> (0 … n − 1).</summary>
    public static int TurnAt(float hour, float from, float to, int n)
    {
        if (n <= 1 || to <= from) return 0;
        int k = (int)System.Math.Floor((hour - from) / (to - from) * n);
        return System.Math.Max(0, System.Math.Min(n - 1, k));
    }

    /// <summary>El último elemento cuyo <c>from</c> es ≤ x (el primero, si ninguno; el vacío, si no hay).</summary>
    static T LastFrom<T>(T[] xs, System.Func<T, float> from, float x)
    {
        if (xs == null || xs.Length == 0) return default;
        T e = xs[0];
        foreach (T q in xs) if (from(q) <= x) e = q;
        return e;
    }

    /// <summary>Una línea para guardarlo: «especie|n|nacido|lección,lección…».</summary>
    public string Serialize() => $"{species}|{n}|{born.ToString("R", CultureInfo.InvariantCulture)}|{string.Join(",", lessons)}";
    /// <summary>Lee una línea de <see cref="Serialize"/> (null si no vale).</summary>
    public static AnimalMember Parse(string line)
    {
        if (string.IsNullOrEmpty(line)) return null;
        string[] p = line.Split('|');
        if (p.Length < 4 || p[0].Length == 0 || !int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)
            || !float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float born)) return null;
        return new AnimalMember(p[0], n, born, p[3].Split(new[] { ',' }, System.StringSplitOptions.RemoveEmptyEntries));
    }

    public override string ToString() => $"{species} n.º {n}";
}
