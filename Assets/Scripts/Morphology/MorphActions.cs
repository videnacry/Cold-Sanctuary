using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;

/// <summary>
/// LAS POSES DE LAS CONDUCTAS (lote M7; CodeShip `morfologia/conductas-poses.ts`, T18): lo que hacen los actores además
/// de los gestos de la librería. Cada acción parte de un gesto (MorphGestures) y gira algunas articulaciones más, siempre
/// dentro de su rango; lo que el esqueleto no puede (tumbarse de lado, erguirse, saltar fuera del agua) lo hace el cuerpo
/// entero (pitch, roll), y la escena lo asienta en el suelo. Los nombres de las acciones están en MorphBehaviours.ActionName.
/// </summary>
public static class MorphActions
{
    const float TAU = Mathf.PI * 2f;

    /// <summary>El gesto del que parte cada acción extra.</summary>
    static readonly Dictionary<string, string> Base = new Dictionary<string, string>
    {
        { "dormir", "calma" }, { "tumbado", "calma" }, { "mamar", "comer" }, { "excavar", "comer" }, { "morder", "comer" },
        { "erguido", "alerta" }, { "luchar", "alerta" }, { "saltar", "nadar" }, { "coletazo", "nadar" }, { "danzar", "andar" },
        { "vibrar", "alerta" }, { "poner", "calma" }, { "acicalar", "calma" }, { "incubar", "calma" }, { "escupir", "alerta" },
        { "amenaza", "alerta" }, { "quieto", "calma" }, { "embestir", "alerta" }, { "abalanzarse", "alerta" },
    };

    public static bool IsGesture(string a) => a != null && MorphBehaviours.GestureNames.ContainsKey(a);
    public static bool IsExtra(string a) => a != null && Base.ContainsKey(a);

    static readonly string[] Sides = { "izq", "der" };
    static float S(float x) => Mathf.Sin(x);

    /// <summary>La pose de la acción en t (segundos desde que empezó).</summary>
    public static MorphPose PoseAction(MorphLibrary.Species m, string a, float t)
    {
        if (IsGesture(a)) return MorphGestures.Pose(m, a, t);
        if (!IsExtra(a)) return MorphGestures.Pose(m, "calma", t);
        if (m.plan == "cefalopodo") return Octopus(a, t).Clamp(m);

        // Se parte de la pose del gesto (una pose nueva en cada llamada) y se modifica.
        var p = MorphGestures.Pose(m, MorphGestures.GestureOf(m, Base[a]), t);
        bool ins = m.plan == "insecto" || m.plan == "insecto-humano";

        // Pone el giro (para el lado derecho; el izquierdo se refleja). sum: lo añade al del gesto.
        void put(string id, float x, float y, float z, bool sum = false)
        {
            var h = m.Bone(id);
            if (h == null) return;
            if (!sum) p.rot.Remove(id);
            p.Put(h, new Vector3(x, y, z));
        }
        void putB(MorphLibrary.Bone h, float x, float y, float z, bool sum = false) => put(h.id, x, y, z, sum);
        void eyes(float close, bool leftOnly = false)
        {
            foreach (var h in m.WithRole("parpado")) if (!leftOnly || h.side < 0) p.scale[h.id] = new Vector3(1f, close, 1f);
        }
        void zeroAll() { foreach (var id in new List<string>(p.rot.Keys)) p.rot[id] = Vector3.zero; }

        switch (a)
        {
            case "quieto":
                zeroAll();
                p.y = 0f;
                break;
            case "dormir":
                if (ins)
                {
                    // Duermen con las antenas caídas y el cuerpo bajado (abejas: Kaiser 1988).
                    put("antena-izq", 0.5f, 0, 0);
                    put("antena-der", 0.5f, 0, 0);
                    put("cabeza", 0.25f, 0, 0);
                    foreach (var h in m.WithRole("femur")) putB(h, 0, 0, 0.2f, true);
                    p.y = -0.01f;
                }
                else
                {
                    eyes(4.4f, m.plan == "cetaceo");
                    if (m.plan == "cetaceo")
                    {
                        // Los cetáceos duermen con medio cerebro: un ojo cerrado, flotando quietos (logging).
                        zeroAll();
                        put("aleta-caudal", 0.06f * S(TAU * 0.1f * t), 0, 0);
                        p.y = 0f;
                    }
                    else if (m.plan == "ave")
                    {
                        // Sentado sobre las patas, la cabeza vuelta sobre la espalda.
                        put("cuello", 0.4f, 0.6f, 0);
                        put("cuello-1", 0.2f, 0.6f, 0);
                        foreach (var l in Sides) { put("femur-v-" + l, -0.6f, 0, 0); put("tibia-v-" + l, 0.9f, 0, 0); }
                    }
                    else
                    {
                        // Echado: la cabeza sobre las patas, respira despacio.
                        put("cuello", 0.6f, 0, 0);
                        put("craneo", 0.3f, 0, 0);
                        foreach (var h in m.WithRole("oreja")) putB(h, 0.5f, 0, 0);
                        if (m.plan == "cuadrupedo")
                        {
                            p.roll = 0.35f;
                            foreach (var l in Sides)
                            {
                                put("escapula-" + l, -0.8f, 0, 0);
                                put("radio-cubito-" + l, 0.9f, 0, 0);
                                put("femur-v-" + l, 0.8f, 0, 0);
                                put("tibia-v-" + l, 0.9f, 0, 0);
                            }
                        }
                        float k = 1f + 0.04f * S(TAU * 0.2f * t);
                        p.scale["columna-0"] = new Vector3(k, k, 1f);
                    }
                }
                break;
            case "tumbado":
                // De lado (la madre que amamanta): el cuerpo entero gira; las patas se relajan.
                eyes(2f);
                put("cuello", 0.1f, 0.3f, 0);
                foreach (var h in m.WithRole("oreja")) putB(h, 0.3f, 0, 0);
                if (m.plan == "cuadrupedo" || m.plan == "pinnipedo") p.roll = 1.35f;
                else if (m.plan == "cetaceo") p.roll = 0.6f;
                break;
            case "mamar":
                // La cría busca la mama: el cuello estirado, la cabeza arriba, la boca que chupa.
                put("cuello", -0.2f, 0, 0);
                put("craneo", -0.3f, 0, 0);
                put("mandibula", 0.12f + 0.1f * S(TAU * 2f * t), 0, 0);
                eyes(2.2f);
                break;
            case "excavar":
                if (ins)
                {
                    // Las patas delanteras rascan y echan la tierra atrás.
                    foreach (var l in Sides)
                    {
                        float ph = TAU * 2f * t + (l == "izq" ? 0f : Mathf.PI);
                        put("pata-0-" + l + "-coxa", 0, -0.5f * S(ph), 0);
                        put("pata-0-" + l + "-femur", 0, 0, 0.3f * Mathf.Max(0f, S(ph)));
                    }
                    put("cabeza", 0.3f, 0, 0);
                    p.pitch = 0.15f;
                }
                else if (m.plan == "pinnipedo")
                {
                    // La foca de Weddell raspa el hielo con caninos e incisivos, girando la cabeza de lado a lado.
                    put("cuello", -0.5f, 0.35f * S(TAU * 0.8f * t), 0);
                    put("craneo", -0.2f, 0, 0.3f * S(TAU * 0.8f * t));
                    put("mandibula", 0.5f, 0, 0);
                    p.pitch = -0.7f;
                }
                else
                {
                    // Cava con las delanteras alternas, la cabeza baja.
                    foreach (var l in Sides)
                    {
                        float ph = TAU * 1.3f * t + (l == "izq" ? 0f : Mathf.PI);
                        put("escapula-" + l, -0.7f * S(ph), 0, 0);
                        put("radio-cubito-" + l, 0.6f * Mathf.Max(0f, S(ph)), 0, 0);
                    }
                    put("cuello", 0.6f, 0, 0);
                    p.pitch = 0.12f;
                }
                break;
            case "morder":
                if (ins)
                {
                    foreach (var h in m.WithRole("mandibula-insecto")) putB(h, 0, 0.4f + 0.4f * S(TAU * 4f * t), 0);
                    put("cabeza", 0.2f, 0.2f * S(TAU * 2f * t), 0);
                }
                else
                {
                    put("mandibula", 0.5f + 0.45f * S(TAU * 2f * t), 0, 0);
                    put("craneo", 0.1f, 0.3f * S(TAU * t), 0);
                    put("cuello", -0.1f + 0.2f * S(TAU * 2f * t), 0, 0);
                }
                break;
            case "erguido":
            case "luchar":
            {
                bool fight = a == "luchar";
                if (m.plan == "cuadrupedo")
                {
                    // De pie sobre las patas traseras: el cuerpo entero se alza; las delanteras delante.
                    p.pitch = -1.15f;
                    put("cuello", 0.6f, 0, 0);
                    foreach (var l in Sides)
                    {
                        float ph = fight ? TAU * 1.1f * t + (l == "izq" ? 0f : Mathf.PI) : 0f;
                        put("escapula-" + l, -0.9f + (fight ? 0.6f * S(ph) : 0f), 0, 0);
                        put("radio-cubito-" + l, 0.5f, 0, 0);
                        put("femur-v-" + l, -0.6f, 0, 0);
                        put("tibia-v-" + l, 0.4f, 0, 0);
                    }
                    if (fight) put("mandibula", 0.5f + 0.3f * S(TAU * 2f * t), 0, 0);
                }
                else if (ins)
                {
                    put("cabeza", -0.3f, 0, 0);
                    p.pitch = -0.5f;
                    if (fight) foreach (var h in m.WithRole("mandibula-insecto")) putB(h, 0, 0.5f + 0.4f * S(TAU * 3f * t), 0);
                }
                else
                {
                    p.pitch = -0.4f;
                    if (fight) put("mandibula", 0.5f + 0.3f * S(TAU * 2f * t), 0, 0);
                }
                break;
            }
            case "saltar":
            {
                // Fuera del agua (breaching): sube de cabeza, gira en el aire y cae de lado (3 s).
                float k = Mathf.Min(1f, t / 3f);
                p.pitch = -1.3f + 1.6f * k;
                p.roll = 1.2f * k;
                p.y = 1.4f * 4f * k * (1f - k);
                foreach (var h in m.WithRole("humero")) putB(h, 0, 0, 0.4f, true);
                break;
            }
            case "coletazo":
            {
                // Cabeza abajo, la cola fuera golpea el agua (lobtailing) o barre la ola.
                float ph = TAU * 0.6f * t;
                p.pitch = m.plan == "cetaceo" ? 0.9f : 0.3f;
                foreach (var h in m.WithRole("cola")) putB(h, 0.4f * S(ph - (h.index < 0 ? 0 : h.index) * 0.5f), 0, 0);
                put("aleta-caudal", 0.7f * S(ph - 1.5f), 0, 0);
                break;
            }
            case "danzar":
            {
                // La danza del contoneo: el abdomen va de lado a lado (13–15 Hz, aquí a 6) y las alas zumban.
                float ph = TAU * 6f * t;
                foreach (var h in m.WithRole("abdomen")) putB(h, 0, 0.25f * S(ph), 0, true);
                p.roll = 0.12f * S(ph);
                foreach (var h in m.WithRole("ala-anterior")) putB(h, 0, 0, 0.12f * S(ph * 2f), true);
                foreach (var h in m.WithRole("ala-posterior")) putB(h, 0, 0, 0.12f * S(ph * 2f), true);
                break;
            }
            case "vibrar":
            {
                // Un ala abierta que vibra (el canto de cortejo de la mosca) o el abdomen que tiembla.
                float ph = TAU * 10f * t;
                MorphLibrary.Bone der = null;
                foreach (var h in m.WithRole("ala-anterior")) if (h.side > 0) { der = h; break; }
                if (der != null) putB(der, 0, -Mathf.Abs(der.rest.y) + 0.1f, 1.1f + 0.15f * S(ph));
                foreach (var h in m.WithRole("abdomen")) putB(h, 0.08f * S(ph), 0, 0, true);
                foreach (var h in m.WithRole("halterio")) putB(h, 0, 0, 0.5f * S(ph));
                break;
            }
            case "poner":
                if (ins)
                {
                    // El abdomen se dobla hacia abajo hasta el sustrato y late con cada huevo.
                    int i = 0;
                    foreach (var h in m.WithRole("abdomen")) { putB(h, 0.25f + (i == 0 ? 0.1f : 0f) + 0.08f * S(TAU * 0.7f * t - i), 0, 0); i++; }
                    put("aguijon", 0.4f, 0, 0);
                    p.pitch = -0.08f;
                }
                else
                {
                    put("cuello", 0.3f, 0, 0);
                    eyes(2f);
                    foreach (var h in m.WithRole("cola")) putB(h, -0.4f, 0, 0);
                }
                break;
            case "acicalar":
                if (ins)
                {
                    // Se frota las antenas y los ojos con las patas delanteras.
                    float ph = TAU * 2.2f * t;
                    foreach (var l in Sides)
                    {
                        put("pata-0-" + l + "-coxa", 0, -0.7f, 0);
                        put("pata-0-" + l + "-femur", 0, 0, 0.6f + 0.3f * S(ph + (l == "izq" ? 0f : Mathf.PI)));
                        put("pata-0-" + l + "-tibia", 0, 0, 0.5f);
                    }
                    put("cabeza", 0.3f, 0, 0);
                    put("antena-izq", 0.4f, 0, 0);
                    put("antena-der", 0.4f, 0, 0);
                }
                else
                {
                    // El ave se peina las plumas con el pico (o la pareja se acicala).
                    put("cuello", 0.6f, 0.55f * S(TAU * 0.4f * t), 0);
                    put("cuello-1", 0.3f, 0.5f, 0);
                    put("mandibula", 0.15f + 0.1f * S(TAU * 3f * t), 0, 0);
                }
                break;
            case "incubar":
                if (ins)
                {
                    // La reina de abejorro calienta la cría con el cuerpo: el abdomen pegado, bombea.
                    foreach (var h in m.WithRole("abdomen")) putB(h, 0.15f + 0.06f * S(TAU * 1.5f * t), 0, 0);
                    p.y = -0.015f;
                }
                else
                {
                    // Echada sobre el huevo, los ojos abiertos, la cabeza alta.
                    foreach (var l in Sides) { put("femur-v-" + l, -0.6f, 0, 0); put("tibia-v-" + l, 0.9f, 0, 0); }
                    put("cuello", -0.1f, 0.25f * S(TAU * 0.2f * t), 0);
                }
                break;
            case "escupir":
            {
                // El petrel lanza el aceite del estómago: el cuello adelante, el pico abierto, a golpes.
                float g = Mathf.Max(0f, S(TAU * 0.8f * t));
                put("cuello", -0.4f - 0.3f * g, 0, 0);
                put("mandibula", 0.2f + 0.4f * g, 0, 0);
                p.pitch = 0.15f * g;
                break;
            }
            case "amenaza":
                if (ins)
                {
                    // Se alza y abre las alas para parecer grande: la mariposa las abre planas (enseña las manchas);
                    // la mantis las levanta en abanico.
                    bool flat = m.Bone("proboscide-3") != null;
                    foreach (var role in new[] { "ala-anterior", "ala-posterior" })
                        foreach (var h in m.WithRole(role))
                        {
                            float rz = h.rest.z * (h.side < 0 ? -1f : 1f);
                            putB(h, 0, -Mathf.Abs(h.rest.y) + 0.1f, flat ? -rz + 0.2f : 0.7f);
                        }
                    foreach (var h in m.WithRole("elitro")) putB(h, 0, -0.45f, 0.9f);
                    foreach (var role in new[] { "ala-anterior", "ala-posterior" })
                        foreach (var h in m.WithRole(role)) if (h.folded != 0f) p.scale[h.id] = Vector3.one;
                    put("abdomen-0", -0.2f, 0, 0);
                    p.pitch = -0.25f;
                }
                else
                {
                    // La cabeza baja, las orejas atrás y la boca abierta (el oso que embiste); el ave abre el pico.
                    put("cuello", 0.3f, 0, 0);
                    put("craneo", -0.3f, 0.15f * S(TAU * 0.7f * t), 0);
                    put("mandibula", 0.7f, 0, 0);
                    foreach (var h in m.WithRole("oreja")) putB(h, 0.6f, 0, 0);
                    eyes(0.5f);
                }
                break;
            case "embestir":
            {
                // T20: la cabeza baja y adelantada, los cuernos por delante (cabras, buey almizclero, reno): el cuerpo se
                // lanza y retrocede cada 1,6 s; las delanteras se estiran al chocar.
                float g = Mathf.Max(0f, S(TAU * 0.6f * t));
                put("cuello", 0.65f + 0.15f * g, 0, 0);
                put("craneo", 0.35f, 0, 0);
                foreach (var h in m.WithRole("oreja")) putB(h, 0.5f, 0, 0);
                if (m.plan == "cuadrupedo")
                    foreach (var l in Sides)
                    {
                        put("escapula-" + l, -0.35f - 0.25f * g, 0, 0);
                        put("femur-v-" + l, 0.35f + 0.2f * g, 0, 0);
                    }
                p.pitch = 0.1f + 0.08f * g;
                break;
            }
            case "abalanzarse":
            {
                // T20: el salto en arco del zorro sobre la presa bajo la nieve (1,2 s): sube con el hocico arriba, cae de
                // cabeza con las delanteras juntas por delante y se queda clavado en la nieve.
                float k = Mathf.Min(1f, t / 1.2f);
                p.y = 0.7f * 4f * k * (1f - k) - 0.12f * Mathf.Max(0f, k - 0.8f) * 5f;
                p.pitch = -0.6f + 1.9f * k;
                put("cuello", -0.2f + 0.5f * k, 0, 0);
                foreach (var l in Sides)
                {
                    put("escapula-" + l, -0.9f, 0, 0);
                    put("radio-cubito-" + l, -0.2f, 0, 0);
                    put("femur-v-" + l, 0.7f * (1f - k) + 0.2f, 0, 0);
                }
                foreach (var h in m.WithRole("cola")) putB(h, -0.2f * k, 0, 0);
                break;
            }
        }
        return p.Clamp(m);
    }

    // ── El pulpo ────────────────────────────────────────────────────────────────────────────────

    /// <summary>El pulpo, con sus posturas de MorphGestures.OctopusPose (pulpo.ts).</summary>
    static MorphPose Octopus(string a, float t)
    {
        MorphPose body(MorphPose p, float y, float pitch = 0f) { p.y = y; p.pitch = pitch; p.roll = 0f; return p; }
        switch (a)
        {
            case "dormir":
                return body(Curled(MorphGestures.OctopusPose(new OctopusState { arms = "dormir", t = t, breathe = 0.5f, wave = 0.2f }), t), 0.15f);
            case "incubar":
            case "acicalar":
            {
                // La madre limpia los huevos con las puntas de los brazos y les sopla agua con el sifón.
                var p = MorphGestures.OctopusPose(new OctopusState { arms = "trepar", t = t, breathe = 1f, wave = 0.8f, works = true });
                p.rot["sifon"] = new Vector3(0f, 0.7f * Mathf.Sin(t * 1.5f), 0f);
                return body(p, 0.5f);
            }
            case "amenaza":
            case "escupir":
                return body(MorphGestures.OctopusPose(new OctopusState { arms = "chorro", t = t, jet = 1f, breathe = 1f }), 0.6f, Mathf.PI / 2f);
            case "morder":
            case "excavar":
                return body(MorphGestures.OctopusPose(new OctopusState { arms = "gatear", t = t, breathe = 1f, works = true }), 0.4f);
            case "quieto":
                return body(Curled(MorphGestures.OctopusPose(new OctopusState { arms = "dormir", t = 0f, wave = 0f }), 0f), 0.15f);
            default:
                return body(MorphGestures.OctopusPose(new OctopusState { arms = "flotar", t = t, breathe = 1f, wave = 0.6f }), 0.6f);
        }
    }

    static readonly Regex ArmSegment = new Regex(@"^brazo-(izq|der)-(\d)-(\d)$", RegexOptions.Compiled);

    /// <summary>
    /// T20: el pulpo dormido recoge del todo los brazos: salen casi en horizontal y se enroscan bajo el cuerpo (cada
    /// tramo, 0,42 rad hacia las ventosas), así que queda bajo y compacto, más pequeño que su cueva.
    /// </summary>
    static MorphPose Curled(MorphPose p, float t)
    {
        foreach (var id in new List<string>(p.rot.Keys))
        {
            var mm = ArmSegment.Match(id);
            if (!mm.Success) continue;
            int j = mm.Groups[3].Value[0] - '0';
            Vector3 g = p.rot[id];
            // El reposo del primer tramo baja 0,9 rad; el de los demás, 0,06: se dan en giro desde el reposo.
            p.rot[id] = j == 0 ? new Vector3(0.25f - 0.9f, g.y, g.z) : new Vector3(0.42f + 0.02f * Mathf.Sin(t * 0.8f + j), g.y, g.z);
        }
        return p;
    }
}
