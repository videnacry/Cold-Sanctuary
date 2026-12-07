using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// LOS ANIMALES MIEMBROS DEL SANTUARIO Y SU GUARDADO (PB-171 lote M1, docs/fauna/miembro-animal.md). Cada especie se
/// registra una vez (<see cref="Register"/>: el pulpo en M2, la abeja en M10); cada nacimiento (<see cref="Born"/>) le da el
/// número siguiente de su especie; cada lección aprendida (<see cref="Learn"/>) se guarda. Se guarda entre partidas en
/// PlayerPrefs, una línea por miembro (<see cref="AnimalMember.Serialize"/>), como <see cref="Progress"/>. Mientras corren
/// las pruebas no se lee ni se escribe nada (las pruebas trabajan en memoria). La jornada de los que saben todo la reparte
/// <see cref="WorkRoster.AnimalDay"/>.
/// </summary>
public static class AnimalMemberStore
{
    const string Key = "cs_miembros_animales";
    static readonly Dictionary<string, AnimalMember.Species> _species = new Dictionary<string, AnimalMember.Species>();
    static readonly List<AnimalMember> _members = new List<AnimalMember>();
    static bool _loaded;
    static bool Off => ColdSanctuary.TestRunner.Running;

    public static void Register(AnimalMember.Species s) { if (s != null && !string.IsNullOrEmpty(s.id)) _species[s.id] = s; }
    public static AnimalMember.Species SpeciesOf(string id) => id != null && _species.TryGetValue(id, out var s) ? s : null;
    public static AnimalMember.Species SpeciesOf(AnimalMember m) => SpeciesOf(m?.species);

    /// <summary>Todos los miembros (vivos o no), en orden de nacimiento.</summary>
    public static IReadOnlyList<AnimalMember> All { get { Load(); return _members; } }
    /// <summary>Los de una especie que siguen vivos en <paramref name="now"/> (día + hora / 24).</summary>
    public static IEnumerable<AnimalMember> Alive(string species, float now)
    {
        Load();
        var s = SpeciesOf(species);
        return _members.Where(m => m.species == species && (s == null || m.AliveAt(s, now)));
    }

    /// <summary>Nace uno de <paramref name="species"/> en <paramref name="now"/>: el número siguiente de su especie.</summary>
    public static AnimalMember Born(string species, float now)
    {
        Load();
        int n = _members.Where(m => m.species == species).Select(m => m.n).DefaultIfEmpty(0).Max() + 1;
        var a = new AnimalMember(species, n, now);
        _members.Add(a);
        Save();
        Debug.Log($"[Miembro] Ha nacido {a} (día {now:0.##}).");
        return a;
    }

    /// <summary>Le enseña la lección <paramref name="id"/> (solo cuenta la siguiente) y lo guarda.</summary>
    public static bool Learn(AnimalMember m, string id)
    {
        var s = SpeciesOf(m);
        if (s == null || !m.Learn(s, id)) return false;
        Save();
        Debug.Log(m.KnowsAll(s) ? $"[Miembro] {m} ya sabe todo: desde hoy tiene su propia jornada." : $"[Miembro] {m} aprende «{id}».");
        return true;
    }

    /// <summary>Lo borra todo (para empezar de cero o en las pruebas).</summary>
    public static void Reset() { _loaded = true; _members.Clear(); Save(); }

    static void Load()
    {
        if (_loaded) return;
        _loaded = true;
        if (Off) return;
        foreach (string line in PlayerPrefs.GetString(Key, "").Split('\n'))
        {
            var m = AnimalMember.Parse(line);
            if (m != null) _members.Add(m);
        }
    }

    static void Save()
    {
        if (Off) return;
        PlayerPrefs.SetString(Key, string.Join("\n", _members.Select(m => m.Serialize())));
        PlayerPrefs.Save();
    }
}
