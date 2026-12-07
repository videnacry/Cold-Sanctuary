using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// EL PULPO (portado de CodeShip `morfologia/pulpo.ts`: `posePulpo`, `gestoPulpo`, `mezclar`; solo la pose: el esqueleto
/// ya viene de los datos). Los ocho brazos de 8 segmentos y el manto: la misma pose sirve al nacimiento, al miembro del
/// santuario 1, a los gestos de la librería y a las acciones de sus conductas (MorphActions).
/// </summary>
/// <summary>
/// El estado del pulpo (`EstadoPulpo` de CodeShip; nombres: brazos→arms, curva→curl, respira→breathe, chorro→jet,
/// trabaja→works, onda→wave). arms: MorphGestures.OctopusArms (plegados|chorro|flotar|dormir|trepar|gatear); t (s: ondas,
/// respiración); curl (0…1, se enrosca: el manto se dobla sobre la cabeza y los brazos se recogen, para darse la vuelta en
/// el huevo); breathe (0 quieto…1: el manto se hincha y se encoge, late desde el estadio XVII); jet (0…1: el manto se
/// contrae y expulsa el agua por el sifón, CHORRO_HZ golpes por segundo); works (un brazo, R1, se estira y enrosca la
/// punta); wave (las ondas de los brazos, 0…1; sin dar (null) vale 1, como en CodeShip). Lo demás, sin dar, vale 0.
/// </summary>
public struct OctopusState
{
    public string arms;
    public float t, curl, breathe, jet;
    public bool works;
    public float? wave;
}

public static partial class MorphGestures
{
    /// <summary>Cómo están los brazos (y el cuerpo) en cada momento de su vida (`Brazos`): valores de OctopusState.arms.</summary>
    public static class OctopusArms
    {
        public const string Plegados = "plegados", Chorro = "chorro", Flotar = "flotar", Dormir = "dormir", Trepar = "trepar", Gatear = "gatear";
    }

    /// <summary>Un brazo: id, lado (−1 izq, 1 der), número (1–4) y acimut (rad, desde +z).</summary>
    public struct OctopusArm { public string id; public int side, n; public float a; }

    /// <summary>Inclinación de reposo del manto hacia atrás (rad).</summary>
    const float MANTO_REPOSO = -0.35f;
    /// <summary>Los brazos bajo la horizontal en reposo (rad).</summary>
    public const float BRAZO_REPOSO = 0.9f;
    public const int SEGMENTOS = 8;
    /// <summary>Golpes de chorro por segundo de una paralarva (supuesto, ~1 Hz para verse; real: varios por segundo).</summary>
    public const float CHORRO_HZ = 1.1f;

    /// <summary>Los ocho brazos: R1–R4 a la derecha y L1–L4 a la izquierda (supuesto: repartidos por igual), en el orden de CodeShip.</summary>
    public static readonly OctopusArm[] BRAZOS = MakeArms();
    static string[][] _armSeg;

    static OctopusArm[] MakeArms()
    {
        var r = new List<OctopusArm>();
        _armSeg = new string[8][];
        for (int n = 1; n <= 4; n++)
            foreach (int lado in new[] { 1, -1 })
            {
                var b = new OctopusArm { id = "brazo-" + (lado > 0 ? "der" : "izq") + "-" + n, side = lado, n = n, a = lado * ((n - 0.5f) * Mathf.PI) / 4f };
                var segs = new string[SEGMENTOS];
                for (int j = 0; j < SEGMENTOS; j++) segs[j] = b.id + "-" + j;
                _armSeg[r.Count] = segs;
                r.Add(b);
            }
        return r.ToArray();
    }

    /// <summary>La pose de los brazos y el manto desde el reposo del esqueleto (`posePulpo`; cuerpo en 0, sin limitar a rangos).</summary>
    public static MorphPose OctopusPose(OctopusState e)
    {
        var p = new MorphPose();
        float t = e.t;
        float curva = e.curl;
        float onda = e.wave ?? 1f;
        float chorro = e.jet;
        // El manto: inclinado hacia atrás en reposo; recto en el huevo y a chorro; doblado hacia delante al enroscarse.
        float recto = e.arms == OctopusArms.Plegados || e.arms == OctopusArms.Chorro ? -MANTO_REPOSO : e.arms == OctopusArms.Dormir ? 0.15f : 0f;
        p.rot["manto"] = new Vector3(recto + curva * 2.5f, 0f, 0.04f * onda * Mathf.Sin(t * 0.7f));
        // La respiración y el chorro: el manto se encoge de ancho y se alarga un poco al expulsar el agua.
        float golpe = chorro * Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 2f * CHORRO_HZ));
        float resp = e.breathe * 0.06f * Mathf.Sin(t * Mathf.PI * 2f * 0.45f);
        float ancho = 1f + resp - 0.2f * golpe;
        p.scale["manto"] = new Vector3(ancho, (1f - resp * 0.5f + 0.08f * golpe) * (1f - 0.25f * curva), ancho);
        p.rot["sifon"] = new Vector3(e.arms == OctopusArms.Chorro ? -0.5f : 0.1f * Mathf.Sin(t * 0.5f), 0f, 0f);
        for (int k = 0; k < BRAZOS.Length; k++)
        {
            var b = BRAZOS[k];
            float fase = b.a * 1.7f;
            // Base: el ángulo bajo la horizontal (BRAZO_REPOSO en reposo) y cuánto se enrosca cada segmento (+ hacia las ventosas).
            float bas = 0f, enrosca = 0f, amp = 0.12f;
            switch (e.arms)
            {
                case OctopusArms.Plegados:
                    // Juntos hacia abajo, a lo largo del cuerpo (en el huevo).
                    bas = Mathf.PI / 2f - BRAZO_REPOSO + 0.06f; enrosca = -0.06f; amp = 0.03f; break;
                case OctopusArms.Chorro:
                    // A chorro los brazos van detrás, juntos y estirados (el manto delante).
                    bas = Mathf.PI / 2f - BRAZO_REPOSO + 0.06f + 0.06f * chorro - 0.08f * golpe; enrosca = -0.05f; amp = 0.05f; break;
                case OctopusArms.Flotar:
                    // Abiertos como un paraguas, la punta vuelta hacia arriba: nunca caídos.
                    bas = -0.35f; enrosca = -0.13f; amp = 0.14f; break;
                case OctopusArms.Dormir:
                    // Recogidos bajo el cuerpo, enroscados hacia las ventosas.
                    bas = 0.35f; enrosca = 0.32f; amp = 0.03f; break;
                case OctopusArms.Trepar:
                    // Abiertos casi en horizontal, agarrados (la punta enroscada).
                    bas = -0.75f; enrosca = 0.12f; amp = 0.06f; break;
                case OctopusArms.Gatear:
                    bas = -0.5f; enrosca = 0.1f; amp = 0.1f; break;
            }
            // Al enroscarse (el volteo en el huevo) se recogen sobre la boca.
            bas += curva * 0.45f;
            enrosca += curva * 0.3f;
            bool trabaja = e.works && b.id == "brazo-der-1";
            // Gatear: avanzan por parejas alternas (ondas que bajan por el brazo).
            float paso = e.arms == OctopusArms.Gatear ? 0.35f * Mathf.Sin(t * 1.6f + (b.n % 2) * Mathf.PI + (b.side > 0 ? 0f : Mathf.PI / 2f)) : 0f;
            p.rot[b.id] = new Vector3(0f, 0.08f * onda * Mathf.Sin(t * 0.6f + fase), 0f);
            var segs = _armSeg[k];
            for (int j = 0; j < SEGMENTOS; j++)
            {
                float w = amp * onda * Mathf.Sin(t * 1.3f - j * 0.7f + fase);
                float x = (j == 0 ? bas + paso : enrosca) + w * (0.4f + j * 0.12f) + (trabaja ? (j == 0 ? -0.9f : j > 5 ? 0.5f : -0.05f) : 0f);
                p.rot[segs[j]] = new Vector3(x, 0.05f * onda * Mathf.Sin(t * 0.9f + j + fase), 0f);
            }
        }
        return p;
    }

    /// <summary>Mezcla dos poses del pulpo (0 la primera … 1 la segunda), para pasar de una a otra sin saltos (`mezclar`):
    /// como MorphPose.Mix, pero el cuerpo salta (el de a hasta w = 0,5; luego el de b).</summary>
    public static MorphPose OctopusMix(MorphPose a, MorphPose b, float w)
    {
        var r = MorphPose.Mix(a, b, w);
        var c = w < 0.5f ? a : b;
        r.y = c.y; r.pitch = c.pitch; r.roll = c.roll;
        return r;
    }

    /// <summary>Los gestos de la librería con su pose de pulpo (`gestoPulpo`; el cuerpo va en la pose: y, pitch, roll).</summary>
    public static MorphPose OctopusGesture(string g, float t)
    {
        MorphPose p;
        switch (g)
        {
            case "nadar":
                p = OctopusPose(new OctopusState { arms = OctopusArms.Chorro, t = t, jet = 1f, breathe = 1f });
                p.y = 0.6f; p.pitch = Mathf.PI / 2f; return p;
            case "andar":
                p = OctopusPose(new OctopusState { arms = OctopusArms.Gatear, t = t, breathe = 1f });
                p.y = 0.4f; return p;
            case "comer":
                p = OctopusPose(new OctopusState { arms = OctopusArms.Dormir, t = t, breathe = 1f, wave = 0.5f });
                p.rot["pico"] = new Vector3(0.3f * Mathf.Sin(t * Mathf.PI * 2f * 1.2f), 0f, 0f);
                p.y = 0.4f; return p;
            case "alerta":
                p = OctopusPose(new OctopusState { arms = OctopusArms.Trepar, t = t, breathe = 1f, wave = 0.3f });
                p.rot["sifon"] = new Vector3(0f, 0.6f * Mathf.Sin(t), 0f);
                p.y = 0.6f; return p;
            default:
                p = OctopusPose(new OctopusState { arms = OctopusArms.Flotar, t = t, breathe = 1f, wave = 0.6f });
                p.y = 0.8f; return p;
        }
    }
}
