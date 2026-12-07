using System;
using System.Collections.Generic;

/// <summary>
/// EL DUELO AMISTOSO (docs/sistemas/duelo-amistoso.md; Berón 2026-12-07 16:30; portado de CodeShip
/// <c>src/modules/duelo-amistoso/domain/duelo.ts</c>, 85f426f). Superar a una criatura poderosa es JUGAR con ella como con un gatito:
/// ella ataca con toda su fuerza (golpes y hechizos, con su ritmo) y el jugador bloquea, esquiva o RECIBE A PROPÓSITO algún ataque para que
/// pueda atinar y no se frustre; entre ataques le responde con cariño (caricia, juego, broma, alabarla, premios comestibles).
/// Como en docs/sistemas/world-topology-and-planes.md §4.1 («Combate como juego»): no hay vida que quitar, sino TENSIÓN que descargar; con más
/// EXCITACIÓN descarga antes pero pierde el control de su fuerza y golpea más fuerte. Se gana cuando descarga toda su tensión satisfecha y
/// VINCULADA; se pierde si agota al jugador o si se FRUSTRA y se va; si descarga sin vincularse, queda CANSADA (se repite otro día).
/// Lógica pura y determinista (sin Unity): la usan los santuarios (el 1 con sus poderosas, <see cref="FriendlyDuelCreatures"/>).
/// Los números de <see cref="Rules"/> son licencia de juego, los mismos que CodeShip.
/// </summary>
public class FriendlyDuel
{
    public enum Side { Left, Right, Front }
    public enum Kind { Strike, Spell }
    public enum Action { Block, DodgeLeft, DodgeRight, Take, Pet, Play, Joke, Praise, Treat }
    /// <summary>Cómo acabó un ataque, o qué hizo una respuesta (las amistosas, con su propio nombre).</summary>
    public enum How { Blocked, Dodged, Taken, Hit, Unanswered, Pet, Play, Joke, Praise, Treat, NoTreats, NoAttack, NotNow }
    public enum Outcome { None, Bonded, Tired, Exhausted, Frustrated }

    /// <summary>Un ataque: un GOLPE (se bloquea o se esquiva) o un HECHIZO (solo se esquiva).</summary>
    public class Attack
    {
        public string id, name;
        public Kind kind;
        /// <summary>La energía que quita si entra (de 1), sin la excitación.</summary>
        public float strength;
        /// <summary>Segundos desde que se le ve cargarlo hasta que golpea: el tiempo para responder.</summary>
        public float warning;
        /// <summary>Por dónde viene: se esquiva hacia el otro lado (de frente, a cualquiera).</summary>
        public Side side;
        /// <summary>Lo que se ve al cargarlo (la animación de la criatura) y su fuente real.</summary>
        public string gesture;
    }

    public class Creature
    {
        public string id, name;
        /// <summary>La tensión que tiene que descargar (1 = un duelo corriente; las poderosas, más).</summary>
        public float tension;
        /// <summary>Segundos de calma entre un ataque y el aviso del siguiente (sin excitación).</summary>
        public float rhythm;
        /// <summary>Cuánto aguanta sin atinar antes de frustrarse (1 = un gatito).</summary>
        public float patience;
        public Attack[] attacks;
    }

    public struct Resolution { public How how; public Attack attack; public float damage; }

    public struct State { public float energy, tension, excitement, frustration, satisfaction; public int treats; }

    /// <summary>LAS REGLAS (nuestras; las de CodeShip).</summary>
    public static class Rules
    {
        public const float DischargeBase = 0.07f;
        public static readonly Dictionary<How, float> Discharge = new Dictionary<How, float>
            { { How.Blocked, 0.8f }, { How.Dodged, 1.2f }, { How.Taken, 1f }, { How.Hit, 0.7f }, { How.Unanswered, 0.5f }, { How.Play, 0.5f } };
        /// <summary>Daño por la fuerza: bloqueado lo amortigua, recibido a propósito a medias, sin respuesta sin control.</summary>
        public static readonly Dictionary<How, float> Damage = new Dictionary<How, float>
            { { How.Blocked, 0.1f }, { How.Dodged, 0f }, { How.Taken, 0.5f }, { How.Hit, 1f }, { How.Unanswered, 1.3f } };
        public const float DodgeEffort = 0.01f;
        public const float FrustMiss = 0.14f, FrustLands = -0.15f, FrustTaken = -0.3f, FrustPraise = -0.15f, FrustTreat = -0.15f, FrustJoke = -0.08f,
                           FrustPet = -0.05f, FrustPetFed = 0.05f, FedUpAt = 0.6f;
        public static readonly Dictionary<How, float> Satisfies = new Dictionary<How, float>
            { { How.Pet, 0.12f }, { How.Play, 0.06f }, { How.Joke, 0.08f }, { How.Praise, 0.08f }, { How.Treat, 0.14f } };
        public const float SatTaken = 0.05f, SatLands = 0.03f, SatPlays = 0.02f;
        public const float ExciteAttack = 0.04f, ExcitePlay = 0.15f, ExcitePet = -0.05f;
        /// <summary>El ritmo se acelera con la excitación (hasta un 40 %).</summary>
        public const float Haste = 0.4f;
        public const float BondThreshold = 0.8f;
        public const int Treats = 3;
    }

    public static bool IsDefense(Action a) => a <= Action.Take;

    public readonly Creature creature;
    public Outcome outcome { get; private set; }
    public Resolution? last { get; private set; }
    /// <summary>Cuántos ataques se han resuelto (para saber si un <see cref="Tick"/> resolvió uno sin respuesta).</summary>
    public int Resolved { get; private set; }

    float _energy, _tension, _excitement, _frustration, _satisfaction;
    int _treats, _i, _repeat;
    readonly int _seed;
    float _clock;            // s hasta el siguiente aviso (sin ataque) o hasta que golpea (con ataque)
    Attack _current;
    How? _lastFriendly;

    public FriendlyDuel(Creature c, float energy = 1f, int treats = Rules.Treats, int seed = 1)
    {
        if (c == null || c.attacks == null || c.attacks.Length == 0) throw new ArgumentException($"{c?.id}: sin ataques");
        creature = c; _seed = seed;
        _tension = c.tension; _energy = energy; _treats = treats;
        _clock = c.rhythm * 0.6f;
    }

    public State state => new State { energy = _energy, tension = _tension, excitement = _excitement, frustration = _frustration, satisfaction = _satisfaction, treats = _treats };
    public bool Over => outcome != Outcome.None;
    /// <summary>El ataque que está cargando (null entre ataques) y cuánto le queda para golpear.</summary>
    public Attack Charging => _current;
    public float TimeLeft => _current != null ? _clock : 0f;

    static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

    /// <summary>Pasa el tiempo: avisa el siguiente ataque y golpea el que no se respondió. Devuelve los avisos que hubo (para la animación).</summary>
    public List<Attack> Tick(float dt)
    {
        var warned = new List<Attack>();
        float t = dt;
        while (t > 1e-9f && !Over)
        {
            float step = Math.Min(t, _clock);
            _clock -= step; t -= step;
            if (_clock > 1e-6f) break;
            if (_current == null)
            {
                int n = creature.attacks.Length;
                _current = creature.attacks[((_i + _seed - 1) % n + n) % n];
                _i++;
                _clock = _current.warning;
                warned.Add(_current);
            }
            else Resolve(How.Unanswered);
        }
        return warned;
    }

    /// <summary>Lo que hace el jugador: defensa con un ataque en el aire; cariño entre ataques.</summary>
    public Resolution Act(Action a)
    {
        if (Over) return new Resolution { how = How.NotNow };
        if (IsDefense(a))
        {
            Attack at = _current;
            if (at == null) return new Resolution { how = How.NoAttack };
            How how = a == Action.Take ? How.Taken
                    : a == Action.Block ? (at.kind == Kind.Strike ? How.Blocked : How.Hit)
                    : at.side == Side.Front || (a == Action.DodgeRight) == (at.side == Side.Left) ? How.Dodged : How.Hit;
            return Resolve(how);
        }
        if (_current != null) return new Resolution { how = How.NotNow };
        return Friendly(a);
    }

    Resolution Friendly(Action a)
    {
        How how = a == Action.Pet ? How.Pet : a == Action.Play ? How.Play : a == Action.Joke ? How.Joke : a == Action.Praise ? How.Praise : How.Treat;
        if (how == How.Treat && _treats <= 0) { var r0 = new Resolution { how = How.NoTreats }; last = r0; return r0; }
        _repeat = _lastFriendly == how ? _repeat + 1 : 0;
        _lastFriendly = how;
        float worth = (float)Math.Pow(0.5, _repeat);
        if (how == How.Treat) _treats--;
        _satisfaction = Clamp01(_satisfaction + Rules.Satisfies[how] * worth);
        switch (how)
        {
            case How.Pet:
                _frustration = Clamp01(_frustration + (_frustration < Rules.FedUpAt ? Rules.FrustPet : Rules.FrustPetFed));
                _excitement = Clamp01(_excitement + Rules.ExcitePet);
                break;
            case How.Play:   // se le alienta a cazar la mano: se excita y descarga algo
                _excitement = Clamp01(_excitement + Rules.ExcitePlay * worth);
                Discharge(Rules.Discharge[How.Play] * worth);
                break;
            case How.Joke: _frustration = Clamp01(_frustration + Rules.FrustJoke); break;
            case How.Praise: _frustration = Clamp01(_frustration + Rules.FrustPraise); break;
            case How.Treat: _frustration = Clamp01(_frustration + Rules.FrustTreat); break;
        }
        var r = new Resolution { how = how };
        last = r;
        Close();
        return r;
    }

    void Discharge(float f) => _tension = Math.Max(0f, _tension - Rules.DischargeBase * f * (1f + _excitement));

    Resolution Resolve(How how)
    {
        Attack at = _current;
        // Excitada pierde el control de su fuerza (world-topology-and-planes.md §4.1).
        float dmg = at.strength * Rules.Damage[how] * (1f + _excitement * (how == How.Taken ? 0.5f : 1f)) + (how == How.Dodged ? Rules.DodgeEffort : 0f);
        _energy = Clamp01(_energy - dmg);
        Discharge(Rules.Discharge[how]);
        bool lands = how == How.Hit || how == How.Unanswered;
        if (how == How.Taken) { _frustration = Clamp01(_frustration + Rules.FrustTaken); _satisfaction = Clamp01(_satisfaction + Rules.SatTaken + Rules.SatLands); }
        else if (lands) { _frustration = Clamp01(_frustration + Rules.FrustLands); _satisfaction = Clamp01(_satisfaction + Rules.SatLands); }
        else { _frustration = Clamp01(_frustration + Rules.FrustMiss / creature.patience); _satisfaction = Clamp01(_satisfaction + Rules.SatPlays); }
        _excitement = Clamp01(_excitement + Rules.ExciteAttack);
        _current = null;
        _clock = creature.rhythm * (1f - Rules.Haste * _excitement);
        var r = new Resolution { how = how, attack = at, damage = dmg };
        last = r; Resolved++;
        Close();
        return r;
    }

    /// <summary>¿Se acabó? Agotada, frustrada, o descargada (vinculada si está satisfecha).</summary>
    void Close()
    {
        if (Over) return;
        if (_energy <= 1e-6f) outcome = Outcome.Exhausted;
        else if (_frustration >= 1f - 1e-6f) outcome = Outcome.Frustrated;
        else if (_tension <= 1e-6f) outcome = _satisfaction >= Rules.BondThreshold - 1e-6f ? Outcome.Bonded : Outcome.Tired;
        if (Over) _current = null;
    }
}
