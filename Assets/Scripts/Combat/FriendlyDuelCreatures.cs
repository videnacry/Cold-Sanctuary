using System.Collections.Generic;
using System.Linq;

/// <summary>
/// LAS CRIATURAS PODEROSAS DE CADA SANTUARIO PARA EL DUELO AMISTOSO (docs/sistemas/duelo-amistoso.md; Berón 2026-12-07; CodeShip T22).
/// Superarlas a todas jugando (<see cref="FriendlyDuel"/>, resultado «vinculada») abre el santuario siguiente: es la llave que, junto al
/// PODER (<see cref="SanctuaryPower"/>), deja al jugador subir de casa (<see cref="SanctuaryPlacement.PositionOf"/>).
/// Santuario 1 (docs/sistemas/progresion-santuarios.md, s1n1): BALLENA, ORCA, MORSA y OSO POLAR. Su TENSIÓN es su poder
/// (<see cref="SanctuaryPower.OfSpecies"/>; sin arquetipo o fuera de 1–4, el de la tabla del doc: 2,37 · 2,24 · 2,13 · 1,93); los ataques son lo que su
/// especie hace de verdad (fuentes en el doc), su hechizo es un sonido real de la especie (licencia: hace daño). Fuerza, aviso, ritmo y
/// paciencia son licencia de juego, calibrados para que cada duelo dure de medio minuto a un minuto jugando bien y agote en ~20 s sin hacer
/// nada. El santuario 3 (sus 17 insectos) lo añade su lote (M10). Lo vinculado se guarda con <see cref="Progress"/> (misión «duelo:…»).
/// </summary>
public static class FriendlyDuelCreatures
{
    static FriendlyDuel.Attack A(string id, string name, FriendlyDuel.Kind k, float strength, float warning, FriendlyDuel.Side side, string gesture) =>
        new FriendlyDuel.Attack { id = id, name = name, kind = k, strength = strength, warning = warning, side = side, gesture = gesture };

    const FriendlyDuel.Kind Strike = FriendlyDuel.Kind.Strike, Spell = FriendlyDuel.Kind.Spell;
    const FriendlyDuel.Side L = FriendlyDuel.Side.Left, R = FriendlyDuel.Side.Right, F = FriendlyDuel.Side.Front;

    static FriendlyDuel.Creature C(string species, string name, float docPower, float rhythm, float patience, params FriendlyDuel.Attack[] attacks)
    {
        float p = 0f;
        try { p = SanctuaryPower.OfSpecies(species); } catch (System.Exception) { }
        return new FriendlyDuel.Creature { id = species, name = name, tension = p >= 1f && p <= 4f ? p : docPower, rhythm = rhythm, patience = patience, attacks = attacks };
    }

    /// <summary>Las poderosas de cada santuario (clave: <see cref="SanctuaryPlacement"/>.Land…), por especie (arquetipo).</summary>
    public static readonly Dictionary<int, FriendlyDuel.Creature[]> Of = new Dictionary<int, FriendlyDuel.Creature[]>
    {
        { SanctuaryPlacement.Land, new[]
            {
                // Ballena: golpes de cola y de aleta pectoral y saltos (conducta de superficie, Dunlop et al. 2008); su canto (Payne y McVay 1971).
                C("Whale", "la ballena", 2.37f, 3.2f, 1.6f,
                    A("cola", "Golpe de cola", Strike, 0.18f, 1.3f, R, "levanta la cola fuera del agua"),
                    A("aleta", "Palmada de aleta", Strike, 0.15f, 1.1f, L, "gira de lado y alza la aleta pectoral"),
                    A("salto", "Salto", Strike, 0.22f, 1.6f, F, "se hunde y toma impulso para saltar"),
                    A("canto", "Canto", Spell, 0.14f, 1.4f, F, "se queda quieta y vibra: el canto llega por el agua")),
                // Orca: coletazo que aturde a los arenques (Domenici et al. 2000), embestida, y la ola que barre el témpano (Pitman y Durban 2012).
                C("Orca", "la orca", 2.24f, 2.4f, 1.2f,
                    A("coletazo", "Coletazo", Strike, 0.17f, 0.9f, L, "arquea el cuerpo y carga la cola"),
                    A("embestida", "Embestida", Strike, 0.20f, 1.0f, F, "se aleja y vuelve de frente"),
                    A("ola", "Ola", Spell, 0.18f, 1.2f, R, "nada en línea con otras y levanta una ola")),
                // Morsa: golpe de colmillos de las peleas de rango, empujón de su masa (Fay 1982), y su canto de golpes y campanas (Stirling et al. 1987).
                C("Walrus", "la morsa", 2.13f, 2.8f, 1.0f,
                    A("colmillos", "Colmillazo", Strike, 0.18f, 1.0f, R, "echa la cabeza atrás y baja los colmillos"),
                    A("empujon", "Empujón", Strike, 0.15f, 1.1f, F, "se alza sobre las aletas delanteras"),
                    A("campana", "Campana", Spell, 0.12f, 1.3f, L, "hincha el cuello: suena como una campana")),
                // Oso polar: el juego de lucha de los machos, de pie, empujándose y mordisqueando (Latour 1981), zarpazo y salto sobre la foca (Stirling 1974).
                C("Bear", "el oso polar", 1.93f, 2.2f, 1.4f,
                    A("zarpazo", "Zarpazo", Strike, 0.14f, 0.8f, L, "levanta la zarpa"),
                    A("abrazo", "Abrazo de lucha", Strike, 0.16f, 1.0f, F, "se pone de pie con las patas abiertas"),
                    A("salto", "Salto", Strike, 0.17f, 1.0f, R, "se agacha como ante el agujero de una foca"),
                    A("resoplido", "Resoplido", Spell, 0.10f, 1.1f, F, "baja la cabeza y resopla")),
            } },
    };

    /// <summary>La criatura de duelo de una especie, si es poderosa en algún santuario.</summary>
    public static bool TryGet(string species, out FriendlyDuel.Creature c, out int sanctuary)
    {
        foreach (var kv in Of) foreach (var x in kv.Value) if (x.id == species) { c = x; sanctuary = kv.Key; return true; }
        c = null; sanctuary = 0; return false;
    }

    /// <summary>¿Es el jugador? En la plantilla de la jornada se llama «Player» (<see cref="WorkdayDirector.Staff"/>); en los diálogos, Kushal.</summary>
    public static bool IsPlayer(string worker) => worker == PlayerWorker || worker == KushalVoice.Name;
    public const string PlayerWorker = "Player";

    public static string MissionId(int sanctuary, string species) => $"duelo:s{sanctuary}:{species}";

    /// <summary>¿Ya está vinculada (superada) esa criatura?</summary>
    public static bool Bonded(int sanctuary, string species) => Progress.MissionDone(MissionId(sanctuary, species));

    /// <summary>Se apunta al ganar (resultado <see cref="FriendlyDuel.Outcome.Bonded"/>). Se guarda entre partidas.</summary>
    public static void MarkBonded(int sanctuary, string species) => Progress.MarkMission(MissionId(sanctuary, species));

    /// <summary>Cuántas lleva superadas y cuántas hay en ese santuario.</summary>
    public static (int done, int total) Count(int sanctuary, System.Func<int, string, bool> bonded = null)
    {
        if (!Of.TryGetValue(sanctuary, out var l)) return (0, 0);
        bonded = bonded ?? Bonded;
        return (l.Count(c => bonded(sanctuary, c.id)), l.Length);
    }

    /// <summary>¿Abre el santuario siguiente? Sí si las superó todas; un santuario sin poderosas definidas aún no cierra el paso.</summary>
    public static bool Cleared(int sanctuary, System.Func<int, string, bool> bonded = null)
    {
        var (done, total) = Count(sanctuary, bonded);
        return done >= total;
    }
}
