using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// PRUEBA DEL DUELO AMISTOSO (grupo 156; docs/sistemas/duelo-amistoso.md; Berón 2026-12-07; la de CodeShip, duelo.test.ts). Lógica pura, sin escena:
///  1. Avisa su ataque y, sin respuesta, golpea sin control; bloquear y esquivar al otro lado lo paran; un hechizo no se bloquea.
///  2. Si nunca atina se frustra; recibir a propósito se lo baja. Cariño entre ataques; premios contados; repetir aburre; la excitación pega más.
///  3. Se gana vinculada; agotada, frustrada y cansada; determinista.
///  4. Santuario 1: ballena, orca, morsa y oso polar se vinculan jugando bien (en menos de 2 min), agotan sin hacer nada y se frustran solo esquivando.
///  5. La llave: sin superarlas el jugador no sube de santuario aunque tenga el poder; superadas, sube.
/// </summary>
public class FriendlyDuelTest : MonoBehaviour, ITestUnit
{
    public int Group => 156;
    public bool ParallelSafe => true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Register()
    {
        ColdSanctuary.TestRunner tr = FindAnyObjectByType<ColdSanctuary.TestRunner>();
        if (tr != null && tr.GetComponentInChildren<FriendlyDuelTest>() == null) tr.gameObject.AddComponent<FriendlyDuelTest>();
    }

    static FriendlyDuel.Creature Kitten(float patience = 1f) => new FriendlyDuel.Creature
    {
        id = "gatito", name = "el gatito", tension = 1f, rhythm = 3f, patience = patience,
        attacks = new[]
        {
            new FriendlyDuel.Attack { id = "zarpazo", name = "Zarpazo", kind = FriendlyDuel.Kind.Strike, strength = 0.1f, warning = 1f, side = FriendlyDuel.Side.Left },
            new FriendlyDuel.Attack { id = "chispa", name = "Chispa", kind = FriendlyDuel.Kind.Spell, strength = 0.12f, warning = 1.2f, side = FriendlyDuel.Side.Right },
        },
    };

    static float UntilWarning(FriendlyDuel d) { float t = 0f; for (int i = 0; i < 400 && d.Charging == null && !d.Over; i++) { d.Tick(0.05f); t += 0.05f; } return t; }
    static FriendlyDuel.Action DodgeAway(FriendlyDuel d) => d.Charging.side == FriendlyDuel.Side.Left ? FriendlyDuel.Action.DodgeRight : FriendlyDuel.Action.DodgeLeft;

    static readonly FriendlyDuel.Action[] Friendly = { FriendlyDuel.Action.Pet, FriendlyDuel.Action.Praise, FriendlyDuel.Action.Joke, FriendlyDuel.Action.Play, FriendlyDuel.Action.Treat };

    /// <summary>Jugar bien: una respuesta amistosa distinta entre ataques, dejarse atinar si se frustra, y si no bloquear o esquivar. Devuelve los segundos.</summary>
    static float PlayWell(FriendlyDuel d)
    {
        float t = 0f;
        for (int k = 0; k < 400 && !d.Over; k++)
        {
            d.Act(Friendly[k % Friendly.Length]);
            t += UntilWarning(d);
            if (d.Charging == null) break;
            d.Tick(0.3f); t += 0.3f;   // el tiempo de reaccionar
            if (d.Charging == null) continue;
            if (d.state.frustration > 0.45f) d.Act(FriendlyDuel.Action.Take);
            else if (d.Charging.kind == FriendlyDuel.Kind.Strike && k % 2 == 1) d.Act(FriendlyDuel.Action.Block);
            else d.Act(DodgeAway(d));
        }
        return t;
    }

    public IEnumerator Run()
    {
        TestProbe.Begin("Duelo amistoso: jugar con la criatura poderosa hasta vincularla; superar a las del santuario abre el siguiente");

        // ── 1. Avisos, golpes sin control, bloquear y esquivar ──
        var d = new FriendlyDuel(Kitten());
        UntilWarning(d);
        TestProbe.Check("avisa su ataque con tiempo para responder", d.Charging != null && d.Charging.id == "zarpazo" && d.TimeLeft > 0f);
        float e0 = d.state.energy;
        for (int i = 0; i < 40 && d.Charging != null; i++) d.Tick(0.05f);
        TestProbe.Check("sin respuesta golpea sin control (más que su fuerza)", d.last.HasValue && d.last.Value.how == FriendlyDuel.How.Unanswered && e0 - d.state.energy > 0.1f);

        d = new FriendlyDuel(Kitten());
        UntilWarning(d);
        float t0 = d.state.tension;
        TestProbe.Check("bloquear un golpe lo para y descarga tensión", d.Act(FriendlyDuel.Action.Block).how == FriendlyDuel.How.Blocked && d.state.tension < t0);
        UntilWarning(d);
        TestProbe.Check("un hechizo no se bloquea", d.Charging.kind == FriendlyDuel.Kind.Spell && d.Act(FriendlyDuel.Action.Block).how == FriendlyDuel.How.Hit);
        UntilWarning(d);
        TestProbe.Check("esquivar hacia el lado del que viene no vale", d.Act(FriendlyDuel.Action.DodgeLeft).how == FriendlyDuel.How.Hit);
        UntilWarning(d);
        TestProbe.Check("esquivar al otro lado sí", d.Act(FriendlyDuel.Action.DodgeLeft).how == FriendlyDuel.How.Dodged);
        yield return null;

        // ── 2. Frustración, recibir a propósito, cariño, premios, repetir, excitación ──
        d = new FriendlyDuel(Kitten());
        for (int k = 0; k < 4; k++) { UntilWarning(d); d.Act(DodgeAway(d)); }
        float f = d.state.frustration;
        UntilWarning(d);
        e0 = d.state.energy;
        bool took = d.Act(FriendlyDuel.Action.Take).how == FriendlyDuel.How.Taken;
        TestProbe.Check("si nunca atina se frustra; recibir a propósito se lo baja a costa de energía", f > 0.4f && took && d.state.frustration < f - 0.2f && d.state.energy < e0);

        d = new FriendlyDuel(Kitten(), treats: 2);
        float s0 = d.state.satisfaction;
        d.Act(FriendlyDuel.Action.Pet);
        float x0 = d.state.excitement;
        d.Act(FriendlyDuel.Action.Play);
        bool p1 = d.Act(FriendlyDuel.Action.Treat).how == FriendlyDuel.How.Treat, p2 = d.Act(FriendlyDuel.Action.Treat).how == FriendlyDuel.How.Treat;
        TestProbe.Check("cariño entre ataques: la caricia satisface, el juego excita, los premios se cuentan",
            d.state.satisfaction > s0 && d.state.excitement > x0 && p1 && p2 && d.Act(FriendlyDuel.Action.Treat).how == FriendlyDuel.How.NoTreats && d.state.treats == 0);

        d = new FriendlyDuel(Kitten());
        float a = d.state.satisfaction; d.Act(FriendlyDuel.Action.Pet); float b = d.state.satisfaction; d.Act(FriendlyDuel.Action.Pet); float c = d.state.satisfaction;
        TestProbe.Check("repetir la misma respuesta vale menos", c - b < b - a);

        var calm = new FriendlyDuel(Kitten()); var wild = new FriendlyDuel(Kitten());
        for (int i = 0; i < 4; i++) wild.Act(FriendlyDuel.Action.Play);
        UntilWarning(calm); UntilWarning(wild);
        float ce = calm.state.energy, we = wild.state.energy;
        calm.Tick(5f); wild.Tick(5f);
        TestProbe.Check("excitada golpea más fuerte", we - wild.state.energy > ce - calm.state.energy);
        yield return null;

        // ── 3. Resultados y determinismo ──
        d = new FriendlyDuel(Kitten());
        PlayWell(d);
        TestProbe.Check("jugando bien queda vinculada (tensión 0, vínculo ≥ umbral)", d.outcome == FriendlyDuel.Outcome.Bonded && d.state.tension == 0f && d.state.satisfaction >= FriendlyDuel.Rules.BondThreshold, d.outcome.ToString());
        d = new FriendlyDuel(Kitten());
        for (int i = 0; i < 4000 && !d.Over; i++) d.Tick(0.05f);
        TestProbe.Check("sin hacer nada te agota", d.outcome == FriendlyDuel.Outcome.Exhausted, d.outcome.ToString());
        d = new FriendlyDuel(Kitten());
        for (int k = 0; k < 60 && !d.Over; k++) { UntilWarning(d); if (d.Charging != null) d.Act(d.Charging.kind == FriendlyDuel.Kind.Strike ? FriendlyDuel.Action.Block : DodgeAway(d)); }
        TestProbe.Check("si nunca la dejas atinar se frustra", d.outcome == FriendlyDuel.Outcome.Frustrated, d.outcome.ToString());
        d = new FriendlyDuel(Kitten(50f));
        for (int k = 0; k < 200 && !d.Over; k++) { UntilWarning(d); if (d.Charging != null) d.Act(DodgeAway(d)); }
        TestProbe.Check("descarga sin cariño: cansada, sin vínculo", d.outcome == FriendlyDuel.Outcome.Tired, d.outcome.ToString());
        TestProbe.Check("determinista", Same(Run7(), Run7()));
        yield return null;

        // ── 4. Las poderosas del santuario 1 ──
        var land = FriendlyDuelCreatures.Of[SanctuaryPlacement.Land];
        TestProbe.Check("el santuario 1 tiene ballena, orca, morsa y oso polar", land.Length == 4 && FriendlyDuelCreatures.TryGet("Whale", out _, out _) && FriendlyDuelCreatures.TryGet("Orca", out _, out _)
            && FriendlyDuelCreatures.TryGet("Walrus", out _, out _) && FriendlyDuelCreatures.TryGet("Bear", out _, out int bs) && bs == SanctuaryPlacement.Land);
        foreach (var cr in land)
        {
            var w = new FriendlyDuel(cr);
            float secs = PlayWell(w);
            TestProbe.Check($"{cr.name}: jugando bien se vincula en menos de 2 min", w.outcome == FriendlyDuel.Outcome.Bonded && secs < 120f, $"{w.outcome} {secs:0} s, tensión {cr.tension:0.00}");
            var idle = new FriendlyDuel(cr);
            for (int i = 0; i < 4000 && !idle.Over; i++) idle.Tick(0.05f);
            TestProbe.Check($"{cr.name}: sin hacer nada te agota", idle.outcome == FriendlyDuel.Outcome.Exhausted);
            var dodge = new FriendlyDuel(cr);
            for (int k = 0; k < 400 && !dodge.Over; k++) { UntilWarning(dodge); if (dodge.Charging != null) dodge.Act(DodgeAway(dodge)); }
            TestProbe.Check($"{cr.name}: solo esquivando se frustra", dodge.outcome == FriendlyDuel.Outcome.Frustrated, dodge.outcome.ToString());
        }
        yield return null;

        // ── 5. La llave del santuario siguiente ──
        var bosses = new List<(string who, float power)> { ("Whale", 2.37f), ("x", 9f) };
        TestProbe.Check("sin superar las poderosas no sube aunque tenga el poder", SanctuaryPlacement.Next(true, 0, false, 0, 3f, bosses, duelsCleared: false) == 0);
        TestProbe.Check("la llave es del jugador («Player» en la plantilla de la jornada, Kushal en los diálogos), no de los demás",
            FriendlyDuelCreatures.IsPlayer(WorkdayDirector.Staff[0]) && FriendlyDuelCreatures.IsPlayer("Kushal") && !FriendlyDuelCreatures.IsPlayer("Andrea"));
        TestProbe.Check("superadas, sube", SanctuaryPlacement.Next(true, 0, false, 0, 3f, bosses, duelsCleared: true) == 1);
        TestProbe.Check("cuenta las superadas: 3 de 4 no abre, 4 de 4 sí",
            !FriendlyDuelCreatures.Cleared(SanctuaryPlacement.Land, (s, sp) => sp != "Bear") && FriendlyDuelCreatures.Cleared(SanctuaryPlacement.Land, (s, sp) => true)
            && FriendlyDuelCreatures.Count(SanctuaryPlacement.Land, (s, sp) => sp != "Bear").Equals((3, 4)));

        TestProbe.End();
    }

    static FriendlyDuel.State Run7()
    {
        var d = new FriendlyDuel(Kitten(), seed: 7);
        for (int i = 0; i < 300; i++) { d.Tick(0.1f); if (d.Charging != null && i % 3 == 0) d.Act(FriendlyDuel.Action.Block); }
        return d.state;
    }

    static bool Same(FriendlyDuel.State x, FriendlyDuel.State y) =>
        x.energy == y.energy && x.tension == y.tension && x.excitement == y.excitement && x.frustration == y.frustration && x.satisfaction == y.satisfaction && x.treats == y.treats;
}
