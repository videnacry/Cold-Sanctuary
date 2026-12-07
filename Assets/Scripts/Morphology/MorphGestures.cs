using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// LOS GESTOS (lote M7; portado de CodeShip `morfologia/gestos.ts`): movimiento y emoción con los mismos huesos (como
/// CubeGait y CubeFace). Andar, volar, nadar, comer, alerta y calma (y correr, planear, cernirse y trepar, en
/// MorphGestures.More.cs) son funciones puras del tiempo: devuelven el giro de cada hueso desde su reposo (siempre dentro
/// de su rango), la escala de lo que se estira (párpados, la garganta de la ballena, las alas plegadas bajo los élitros)
/// y el balanceo del cuerpo entero (MorphPose).
///
/// Los ritmos salen de la especie (`move`): el trípode alterno de los insectos, el paso lateral de los cuadrúpedos, la
/// cola que ondula con amplitud creciente hacia la aleta caudal. Lo que en la realidad va demasiado rápido para el ojo
/// (250 aleteos por segundo) se ralentiza para verse (VisibleHz), con su amplitud real.
/// Los ids de los gestos son los de CodeShip: andar volar nadar comer alerta calma correr planear cernirse trepar.
/// </summary>
public static partial class MorphGestures
{
    const float TAU = Mathf.PI * 2f;
    static readonly string[] Fallback = { "andar", "nadar", "volar", "calma" };

    /// <summary>El gesto que la especie puede hacer: el pedido, o el más cercano que tenga (`gestoDe`).</summary>
    public static string GestureOf(MorphLibrary.Species m, string g)
    {
        var mv = m.move;
        if (mv.Has(g)) return g;
        // T19b: correr y trepar caen en andar; planear y cernirse, en volar.
        string cerca = Near(g);
        if (cerca != null && mv.Has(cerca)) return cerca;
        foreach (string alt in Fallback) if (mv.Has(alt)) return alt;
        return mv.gestures.Length > 0 ? mv.gestures[0] : "calma";
    }

    /// <summary>Hz que se ven (`ritmoVisible`): lo muy rápido (las alas de una abeja) se dibuja a 12 Hz como mucho.</summary>
    public static float VisibleHz(float hz) => hz > 20f ? 12f : Mathf.Min(hz, 12f) * 0.6f;

    /// <summary>La pose de un gesto en el instante t (s); tempo acelera o frena el ritmo (`pose`).</summary>
    public static MorphPose Pose(MorphLibrary.Species m, string pedido, float t, float tempo = 1f)
    {
        var p = new MorphPose();
        float tt = t * tempo;
        // Los insecto-humanos hacen sus tareas (poseTarea de insecto-humano-tareas.ts): lo porta el lote M8. Mientras,
        // la calma de su rama de insecto (lo que no tenga rango no se mueve).
        if (m.plan == "insecto-humano") { Insect(m, "calma", tt, p); return p.Clamp(m); }
        string g = GestureOf(m, pedido);
        // Las ninfas andan, comen y se alertan como su adulto (con sus patas); larvas y pupas, a su manera (Phases).
        if (m.plan == "insecto" || (m.phase != null && m.phase.stage == "ninfa")) Insect(m, g, tt, p);
        else if (m.plan == "insecto-fase") PhaseGesture(m, g, tt, p);
        else if (m.plan == "cefalopodo")
        {
            // El pulpo (Octopus): sus brazos y su manto, con los mismos giros que el nacimiento y el miembro del santuario.
            var o = OctopusGesture(g, tt);
            foreach (var kv in o.rot) p.rot[kv.Key] = kv.Value;
            foreach (var kv in o.scale) p.scale[kv.Key] = kv.Value;
            p.y = o.y; p.pitch = o.pitch; p.roll = o.roll;
        }
        else More(m, g, tt, p);
        // Nada sale de su rango; lo que no tiene rango no se mueve.
        return p.Clamp(m);
    }

    // ── Ayudas ──────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Suma un giro dado para el lado derecho (el izquierdo se refleja) al hueso id, si existe (`put`).</summary>
    static void P(MorphPose p, MorphLibrary.Species m, string id, float x, float y, float z) => p.Put(m.Bone(id), new Vector3(x, y, z));

    static readonly Dictionary<MorphLibrary.Species, Dictionary<string, MorphLibrary.Bone[]>> _roles = new Dictionary<MorphLibrary.Species, Dictionary<string, MorphLibrary.Bone[]>>();

    /// <summary>Los huesos de un rol, en el orden del esqueleto (`rol`; cacheado por especie).</summary>
    static MorphLibrary.Bone[] Role(MorphLibrary.Species m, string role)
    {
        if (!_roles.TryGetValue(m, out var d)) { d = new Dictionary<string, MorphLibrary.Bone[]>(); _roles[m] = d; }
        if (!d.TryGetValue(role, out var r))
        {
            var l = new List<MorphLibrary.Bone>();
            foreach (var b in m.skeleton) if (b.role == role) l.Add(b);
            r = l.ToArray(); d[role] = r;
        }
        return r;
    }

    static readonly Dictionary<string, string> _ids = new Dictionary<string, string>();
    /// <summary>`id.replace(/-coxa$/, "") + suf`, cacheado (p. ej. «pata-1-izq-coxa» → «pata-1-izq-femur»).</summary>
    static string FromCoxa(string coxa, string suf)
    {
        string k = coxa + "|" + suf;
        if (_ids.TryGetValue(k, out var r)) return r;
        string b = coxa.EndsWith("-coxa") ? coxa.Substring(0, coxa.Length - 5) : coxa;
        r = b + suf; _ids[k] = r;
        return r;
    }

    /// <summary>Los nombres izquierdo y derecho de una pieza par: [0] «-izq», [1] «-der».</summary>
    static string[] Pair(string prefix) => new[] { prefix + "-izq", prefix + "-der" };
    static readonly string[] FemurV = Pair("femur-v"), TibiaV = Pair("tibia-v"), Pie = Pair("pie"), Escapula = Pair("escapula"),
        RadioCubito = Pair("radio-cubito"), Humero = Pair("humero"), Mano = Pair("mano"), Antena = Pair("antena");
    /// <summary>Lado → índice de los pares: −1 (izq) → 0, 1 (der) → 1.</summary>
    static int Si(int s) => s < 0 ? 0 : 1;
    static readonly int[] Lados = { -1, 1 };
    static readonly string[] WingRoles = { "ala-anterior", "ala-posterior" };

    /// <summary>El giro de reposo en y de un hueso (0 si no está; en CodeShip fallaría).</summary>
    static float RestY(MorphLibrary.Species m, string id) { var b = m.Bone(id); return b != null ? b.rest.y : 0f; }
    static float Sin(float x) => Mathf.Sin(x);
    static float Cos(float x) => Mathf.Cos(x);
    static float Pos(float x) => Mathf.Max(0f, x);
    /// <summary>El resto de JS (`%`): conserva el signo del dividendo.</summary>
    static float Mod(float a, float b) => a % b;
    static float Hz(MorphLibrary.Datum d, float def) => d.has ? d.value : def;

    // ── Insectos ────────────────────────────────────────────────────────────────────────────────────

    static void Insect(MorphLibrary.Species m, string g, float t, MorphPose p)
    {
        var mv = m.move;
        float paso = Mathf.Min(Hz(mv.stepHz, 2f), 2.2f);
        bool raptoras = m.Bone("pata-0-der-espina-1") != null;
        void Antenas(float x, float y) { P(p, m, "antena-izq", x, y, 0); P(p, m, "antena-der", x, y, 0); }
        // Las alas plegadas bajo los élitros, recogidas salvo al volar.
        foreach (var h in m.skeleton) if (h.folded != 0f) p.scale[h.id] = g == "volar" ? Vector3.one : new Vector3(h.folded, 1f, 1f);
        void Abdomen(float amp, float hz, float b = 0f)
        {
            var ab = Role(m, "abdomen");
            for (int i = 0; i < ab.Length; i++) P(p, m, ab[i].id, b / (i + 1) + amp * Sin(TAU * hz * t - i * 0.5f), 0, 0);
        }

        switch (g)
        {
            case "andar":
            {
                // Trípode alterno: P1 y P3 de un lado con P2 del otro; luego los otros tres.
                foreach (var c in Role(m, "coxa"))
                {
                    int par = c.index < 0 ? 0 : c.index;
                    bool a = (par != 1) == (c.side < 0);
                    float phi = TAU * paso * t + (a ? 0f : Mathf.PI);
                    float pp = 0.32f * Sin(phi);
                    float sube = Pos(Cos(phi));
                    P(p, m, c.id, 0, -pp, 0);
                    if (raptoras && par == 0) continue;
                    P(p, m, FromCoxa(c.id, "-femur"), 0, 0, 0.3f * sube);
                    P(p, m, FromCoxa(c.id, "-tibia"), 0, 0, -0.15f * sube);
                }
                Antenas(-0.1f, 0.12f * Sin(TAU * 0.9f * t));
                P(p, m, "cabeza", 0, 0.08f * Sin(TAU * 0.5f * t), 0);
                Abdomen(0.03f, paso, 0);
                p.y = 0.012f * Sin(2f * TAU * paso * t);
                break;
            }
            case "volar":
            {
                float hz = VisibleHz(Hz(mv.wingHz, 100f));
                float amp = Hz(mv.wingAmp, 0.8f);
                float phi = TAU * hz * t;
                foreach (string rol in WingRoles)
                    foreach (var h in Role(m, rol))
                    {
                        float ry = Mathf.Abs(h.rest.y);
                        float rz = h.rest.z * (h.side < 0 ? -1f : 1f);
                        float desfase = h.role == "ala-posterior" ? mv.wingPhase : 0f;
                        P(p, m, h.id, 0, -ry + 0.1f, -rz + amp * Sin(phi + desfase));
                    }
                // Los halterios a contratiempo de las alas (dípteros braquíceros).
                foreach (var h in Role(m, "halterio")) P(p, m, h.id, 0, 0, -0.9f * Sin(phi));
                foreach (var h in Role(m, "elitro")) P(p, m, h.id, 0, -0.45f, 0.9f);
                // Las patas recogidas.
                foreach (var c in Role(m, "coxa"))
                {
                    P(p, m, c.id, 0, 0.2f, 0);
                    P(p, m, FromCoxa(c.id, "-femur"), 0, 0, -0.35f);
                    P(p, m, FromCoxa(c.id, "-tibia"), 0, 0, 0.3f);
                }
                Antenas(-0.25f, 0);
                Abdomen(0.06f, 1.2f, -0.05f);
                p.y = 0.7f + 0.04f * Sin(TAU * 1.1f * t);
                p.pitch = -0.12f;
                break;
            }
            case "nadar":
            {
                // La ninfa de libélula nada a chorro: bombea agua por el recto (el abdomen se contrae) con las patas recogidas.
                float bombeo = Pos(Sin(TAU * 1.2f * t));
                var ab = Role(m, "abdomen");
                for (int i = 0; i < ab.Length; i++)
                {
                    P(p, m, ab[i].id, 0.04f * Sin(TAU * 1.2f * t - i * 0.4f), 0, 0);
                    p.scale[ab[i].id] = new Vector3(1f - 0.12f * bombeo, 1f - 0.12f * bombeo, 1f);
                }
                foreach (var c in Role(m, "coxa"))
                {
                    P(p, m, c.id, 0, 0.5f, 0);
                    P(p, m, FromCoxa(c.id, "-femur"), 0, 0, -0.4f);
                    P(p, m, FromCoxa(c.id, "-tibia"), 0, 0, 0.35f);
                }
                Antenas(-0.1f, 0);
                p.y = 0.35f + 0.03f * Sin(TAU * 1.2f * t);
                break;
            }
            case "comer":
            {
                P(p, m, "cabeza", 0.3f, 0, 0);
                // La máscara de la ninfa de libélula (el labio) se dispara adelante y vuelve con la presa.
                if (m.Bone("mascara") != null)
                {
                    float k = Mathf.Pow(Pos(Sin(TAU * 0.6f * t)), 3f);
                    P(p, m, "cabeza", -0.25f * k, 0, 0);
                    P(p, m, "mascara", -2.2f * k, 0, 0);
                    P(p, m, "mascara-1", 2.2f * k, 0, 0);
                    foreach (var h in Role(m, "palpo")) P(p, m, h.id, 0, 0.5f * k, 0);
                }
                float muerde = 0.35f + 0.3f * Sin(TAU * 2.5f * t);
                foreach (var h in Role(m, "mandibula-insecto")) P(p, m, h.id, 0, muerde, 0);
                float lame = Sin(TAU * 1.5f * t);
                if (m.Bone("labelo") != null)
                {
                    P(p, m, "proboscide", -0.5f + 0.25f * lame, 0, 0);
                    P(p, m, "labelo", 0.3f * lame, 0, 0);
                }
                else if (m.Bone("proboscide-3") != null)
                {
                    // La espiritrompa se desenrolla hasta la flor.
                    P(p, m, "proboscide", -0.1f, 0, 0);
                    P(p, m, "proboscide-1", -1.15f + 0.12f * lame, 0, 0);
                    P(p, m, "proboscide-2", -1.15f + 0.12f * lame, 0, 0);
                    P(p, m, "proboscide-3", -1.15f + 0.12f * lame, 0, 0);
                }
                else if (m.Bone("proboscide-1") != null)
                {
                    P(p, m, "proboscide", -1.6f + 0.15f * lame, 0, 0);
                    P(p, m, "proboscide-1", -0.3f + 0.15f * lame, 0, 0);
                }
                else P(p, m, "proboscide", 0.2f + 0.15f * lame, 0, 0);
                foreach (var h in Role(m, "palpo")) P(p, m, h.id, 0.2f * Sin(TAU * 2f * t), 0, 0);
                // Las patas delanteras sostienen la comida.
                P(p, m, "pata-0-izq-coxa", 0, -0.25f, 0);
                P(p, m, "pata-0-der-coxa", 0, -0.25f, 0);
                if (!raptoras)
                {
                    P(p, m, "pata-0-izq-femur", 0, 0, 0.25f);
                    P(p, m, "pata-0-der-femur", 0, 0, 0.25f);
                }
                else
                {
                    P(p, m, "pata-0-izq-tibia", 0, 0, 0.3f + 0.2f * lame);
                    P(p, m, "pata-0-der-tibia", 0, 0, 0.3f + 0.2f * lame);
                }
                Antenas(0.05f, 0.1f * Sin(TAU * 0.7f * t));
                Abdomen(0.03f, 0.5f);
                break;
            }
            case "alerta":
            {
                Antenas(-0.4f + 0.05f * Sin(TAU * 3f * t), 0.2f);
                P(p, m, "cabeza", -0.2f, 0.25f * Sin(TAU * 0.6f * t), 0);
                foreach (var h in Role(m, "femur")) if (!(raptoras && h.index == 0)) P(p, m, h.id, 0, 0, -0.15f);
                P(p, m, "abdomen-0", 0.15f, 0, 0);
                P(p, m, "aguijon", 0.4f, 0, 0);
                foreach (string rol in WingRoles)
                    foreach (var h in Role(m, rol)) P(p, m, h.id, 0, 0, 0.15f + 0.08f * Sin(TAU * 4f * t));
                if (raptoras)
                {
                    // La mantis amenaza: abre las patas raptoras.
                    P(p, m, "pata-0-izq-femur", 0, 0, 0.3f); P(p, m, "pata-0-izq-tibia", 0, 0, 1f);
                    P(p, m, "pata-0-der-femur", 0, 0, 0.3f); P(p, m, "pata-0-der-tibia", 0, 0, 1f);
                }
                p.y = 0.02f;
                break;
            }
            case "calma":
            {
                Antenas(0.2f + 0.05f * Sin(TAU * 0.4f * t), 0.08f * Sin(TAU * 0.25f * t));
                P(p, m, "cabeza", 0.05f, 0.05f * Sin(TAU * 0.3f * t), 0);
                Abdomen(0.025f, 0.35f);
                foreach (var h in Role(m, "cerco")) P(p, m, h.id, 0, 0.1f * Sin(TAU * 0.5f * t), 0);
                break;
            }
        }
    }

    // ── Vertebrados ─────────────────────────────────────────────────────────────────────────────────

    /// <summary>Cuánto tapan los párpados el ojo según el gesto (escala y del párpado).</summary>
    static float Lid(string g)
    {
        switch (g)
        {
            case "alerta": return 0.5f; case "andar": return 1.3f; case "nadar": return 1.3f; case "volar": return 1.2f;
            case "comer": return 1.6f; case "calma": return 2.6f; case "correr": return 0.9f; case "planear": return 1.2f;
            case "cernirse": return 0.7f; case "trepar": return 1.1f; default: return 1f;
        }
    }

    static readonly (string id, float off)[] PasoLateral = { ("femur-v-izq", 0f), ("escapula-izq", 0.25f), ("femur-v-der", 0.5f), ("escapula-der", 0.75f) };

    static void Vertebrate(MorphLibrary.Species m, string g, float t, MorphPose p)
    {
        var mv = m.move;
        float f = Hz(mv.stepHz, 1f);
        // Los párpados: cuánto tapan el ojo según el gesto, y un parpadeo cada 3,7 s.
        bool parpadeo = Mod(t, 3.7f) > 3.55f;
        foreach (var h in Role(m, "parpado")) p.scale[h.id] = new Vector3(1f, parpadeo ? 4.4f : Lid(g), 1f);
        void Respira(float hz) { float k = 1f + 0.03f * Sin(TAU * hz * t); p.scale["columna-0"] = new Vector3(k, k, 1f); }
        string andar = mv.walkStyle, alerta = mv.alertStyle;

        switch (g)
        {
            case "andar":
                if (m.plan == "cuadrupedo" && andar == "salto")
                {
                    // La liebre salta: las traseras juntas empujan y estiran, las delanteras juntas alcanzan y recogen.
                    float phi = TAU * f * t;
                    float sube = Pos(Sin(phi));
                    float empuja = Sin(phi);
                    for (int i = 0; i < 2; i++)
                    {
                        P(p, m, FemurV[i], 0.55f * empuja, 0, 0);
                        P(p, m, TibiaV[i], -0.7f * sube, 0, 0);
                        P(p, m, Pie[i], 1.0f * sube, 0, 0);
                        P(p, m, Escapula[i], -0.6f * Sin(phi - 1f), 0, 0);
                        P(p, m, RadioCubito[i], 0.5f * Pos(Cos(phi)), 0, 0);
                    }
                    P(p, m, "columna-1", -0.1f * empuja, 0, 0);
                    P(p, m, "cuello", 0.1f * Sin(phi + 1f), 0, 0);
                    foreach (var h in Role(m, "oreja")) P(p, m, h.id, 0.15f * empuja, 0, 0);
                    p.y = 0.14f * sube;
                    p.pitch = -0.12f * Sin(phi + 0.5f);
                }
                else if (m.plan == "cuadrupedo")
                {
                    // Paso lateral: trasera izquierda, delantera izquierda, trasera derecha, delantera derecha.
                    foreach (var (id, off) in PasoLateral)
                    {
                        float phi = TAU * (f * t - off);
                        float sube = Pos(Cos(phi));
                        int s = id.EndsWith("izq") ? 0 : 1;
                        P(p, m, id, -0.35f * Sin(phi), 0, 0);
                        if (id.StartsWith("escapula"))
                        {
                            P(p, m, RadioCubito[s], 0.6f * sube, 0, 0);
                            P(p, m, Mano[s], 0.3f * sube, 0, 0);
                        }
                        else
                        {
                            P(p, m, TibiaV[s], 0.45f * sube, 0, 0);
                            P(p, m, Pie[s], 0.3f * sube, 0, 0);
                        }
                    }
                    P(p, m, "cuello", 0.06f * Sin(TAU * 2f * f * t), 0, 0);
                    foreach (var h in Role(m, "cola")) P(p, m, h.id, 0, 0.15f * Sin(TAU * f * t), 0);
                    p.y = 0.008f * Sin(TAU * 2f * f * t);
                }
                else if (m.plan == "pinnipedo" && andar == "cuatro-aletas")
                {
                    // La morsa gira las aletas traseras hacia delante, bajo el cuerpo, y anda a cuatro patas (paso lateral).
                    foreach (var (id, off) in PasoLateral)
                    {
                        float phi = TAU * (f * t - off);
                        float sube = Pos(Cos(phi));
                        int s = id.EndsWith("izq") ? 0 : 1;
                        if (id.StartsWith("femur"))
                        {
                            P(p, m, id, -0.7f - 0.2f * Sin(phi), 0, 0);
                            P(p, m, TibiaV[s], -1.1f + 0.2f * sube, 0, 0);
                            P(p, m, Pie[s], -1.15f, 0, 0);
                        }
                        else
                        {
                            P(p, m, id, -0.3f * Sin(phi), 0, 0);
                            P(p, m, Humero[s], -0.35f + 0.25f * sube, 0, 0);
                            P(p, m, RadioCubito[s], -0.3f, 0, 0);
                        }
                    }
                    P(p, m, "cuello", -0.15f + 0.08f * Sin(TAU * 2f * f * t), 0, 0);
                    P(p, m, "columna-1", 0, 0.08f * Sin(TAU * f * t), 0);
                    p.y = 0.025f + 0.01f * Sin(TAU * 2f * f * t);
                }
                else if (m.plan == "pinnipedo")
                {
                    // La foca sobre el hielo: ondula el cuerpo y empuja con las aletas delanteras (galope).
                    float phi = TAU * f * t;
                    P(p, m, "columna-0", -0.1f * Sin(phi), 0, 0);
                    P(p, m, "columna-1", 0.2f * Sin(phi - 0.8f), 0, 0);
                    P(p, m, "pelvis", 0.25f * Sin(phi - 1.6f), 0, 0);
                    P(p, m, "cuello", 0.15f * Sin(phi + 0.8f), 0, 0);
                    for (int i = 0; i < 2; i++) P(p, m, Escapula[i], -0.4f * Sin(phi), 0, 0);
                    p.y = 0.03f * Pos(Sin(phi));
                }
                else if (m.plan == "ave" && andar == "bamboleo")
                {
                    // El pingüino erguido se bambolea: pasos cortos, el cuerpo se inclina sobre el pie que pisa, aletas abiertas.
                    float phi = TAU * f * t;
                    foreach (int s in Lados)
                    {
                        int i = Si(s);
                        float ps = phi + (s < 0 ? 0f : Mathf.PI);
                        P(p, m, FemurV[i], -0.3f * Sin(ps), 0, 0);
                        P(p, m, TibiaV[i], 0.25f * Pos(Cos(ps)), 0, 0);
                        P(p, m, Humero[i], 0.15f * Sin(ps), 0, 0.4f + 0.12f * Sin(phi));
                    }
                    P(p, m, "cuello", 0.05f * Sin(2f * phi), 0.1f * Sin(phi), 0);
                    P(p, m, "cola", 0, 0.2f * Sin(phi), 0);
                    p.roll = 0.14f * Sin(phi);
                    p.y = 0.006f * Mathf.Abs(Cos(phi));
                }
                else if (m.plan == "ave")
                {
                    float phi = TAU * f * t;
                    foreach (int s in Lados)
                    {
                        int i = Si(s);
                        float ps = phi + (s < 0 ? 0f : Mathf.PI);
                        float sube = Pos(Cos(ps));
                        P(p, m, FemurV[i], -0.35f * Sin(ps), 0, 0);
                        P(p, m, TibiaV[i], 0.4f * sube, 0, 0);
                        P(p, m, Pie[i], -0.3f * sube, 0, 0);
                    }
                    P(p, m, "cuello", 0.12f * Sin(2f * phi), 0, 0);
                    p.roll = 0.05f * Sin(phi);
                }
                break;
            case "nadar":
                if (m.plan == "cetaceo")
                {
                    // La cola sube y baja; la onda crece y se retrasa hacia la aleta caudal.
                    float phi = TAU * f * t;
                    var cola = Role(m, "cola");
                    P(p, m, "columna-0", -0.03f * Sin(phi), 0, 0);
                    P(p, m, "columna-1", 0.06f * Sin(phi), 0, 0);
                    for (int i = 0; i < cola.Length; i++) P(p, m, cola[i].id, (0.14f + 0.1f * i) * Sin(phi - (i + 1) * 0.7f), 0, 0);
                    P(p, m, "aleta-caudal", 0.55f * Sin(phi - (cola.Length + 1) * 0.7f), 0, 0);
                    for (int i = 0; i < 2; i++) P(p, m, Humero[i], 0, 0, 0.1f * Sin(phi / 2f));
                    p.y = 0.02f * Sin(phi);
                }
                else if (m.plan == "pinnipedo")
                {
                    // Las focas nadan con las aletas traseras, de lado a lado; las delanteras, pegadas.
                    float phi = TAU * f * t;
                    P(p, m, "columna-1", 0, 0.15f * Sin(phi + 0.6f), 0);
                    P(p, m, "pelvis", 0, 0.3f * Sin(phi), 0);
                    P(p, m, "cola", 0, 0.25f * Sin(phi - 1f), 0);
                    for (int i = 0; i < 2; i++) P(p, m, Humero[i], 0.3f, 0, 0);
                    p.y = 0.25f;
                }
                else if (m.plan == "cuadrupedo")
                {
                    // El oso nada a braza de perro con las delanteras; las traseras, de timón.
                    float phi = TAU * f * t;
                    foreach (int s in Lados)
                    {
                        int i = Si(s);
                        float ps = phi + (s < 0 ? 0f : Mathf.PI);
                        P(p, m, Escapula[i], -0.5f * Sin(ps), 0, 0);
                        P(p, m, RadioCubito[i], 0.4f * Pos(Cos(ps)), 0, 0);
                        P(p, m, FemurV[i], 0.5f, 0, 0);
                    }
                    P(p, m, "cuello", -0.3f, 0, 0);
                    p.y = -0.2f;
                }
                else if (m.plan == "ave")
                {
                    // El pingüino «vuela» bajo el agua: tendido, rema con las aletas extendidas (arriba y abajo), los pies de timón.
                    float phi = TAU * f * t;
                    for (int i = 0; i < 2; i++)
                    {
                        P(p, m, Humero[i], 0, 0.85f * Sin(phi), 1.35f);
                        P(p, m, Mano[i], 0, 0.2f * Sin(phi - 0.8f), 0);
                        P(p, m, FemurV[i], 0.5f, 0, 0);
                        P(p, m, Pie[i], 0.6f, 0, 0);
                    }
                    P(p, m, "cuello", -0.6f, 0, 0);
                    P(p, m, "craneo", -0.55f, 0, 0);
                    P(p, m, "cola", 0.3f, 0.15f * Sin(phi), 0);
                    p.pitch = 1.45f;
                    p.y = 0.35f + 0.03f * Sin(phi);
                }
                break;
            case "volar":
            {
                // El ave extiende el ala (húmero, antebrazo, mano) y bate; el petrel alterna aleteo y planeo.
                float hz = VisibleHz(Hz(mv.wingHz, 4f));
                float amp = Hz(mv.wingAmp, 0.6f);
                float phi = TAU * hz * t;
                float planea = Mod(t, 2.5f) > 1.5f ? 0.15f : 1f;
                foreach (int s in Lados)
                {
                    int i = Si(s);
                    P(p, m, Humero[i], 0, -RestY(m, Humero[i]) * s + 0.1f, amp * planea * Sin(phi));
                    P(p, m, RadioCubito[i], 0, -RestY(m, RadioCubito[i]) * s, 0.15f * planea * Sin(phi - 0.6f));
                    P(p, m, Mano[i], 0, -RestY(m, Mano[i]) * s, 0.3f * planea * Sin(phi - 1f));
                    P(p, m, FemurV[i], 0.6f, 0, 0);
                    P(p, m, TibiaV[i], 0.8f, 0, 0);
                }
                P(p, m, "cola", -0.1f, 0, 0);
                P(p, m, "cuello", -0.2f, 0, 0);
                p.y = 1.2f + 0.05f * Sin(phi);
                break;
            }
            case "comer":
            {
                float abre = Sin(TAU * 1.5f * t);
                if (m.plan == "cetaceo")
                {
                    if (m.Bone("espiraculo-1") != null)
                    {
                        // Ballena (misticeto): abre la boca casi en ángulo recto y la garganta se hincha de agua y kril.
                        float a = 0.45f + 0.4f * Sin(TAU * 0.3f * t);
                        P(p, m, "mandibula", a, 0, 0);
                        p.scale["garganta"] = new Vector3(1f, 1f + 1.2f * a, 1f);
                    }
                    else P(p, m, "mandibula", 0.2f + 0.2f * Sin(TAU * 1.2f * t), 0, 0);
                    P(p, m, "craneo", -0.1f, 0, 0);
                }
                else if (m.plan == "ave")
                {
                    P(p, m, "cuello", 0.6f + 0.2f * abre, 0, 0);
                    P(p, m, "mandibula", 0.2f + 0.15f * abre, 0, 0);
                }
                else if (m.plan == "pinnipedo")
                {
                    P(p, m, "cuello", -0.2f, 0, 0);
                    P(p, m, "craneo", 0, 0.15f * Sin(TAU * 1.5f * t), 0);
                    P(p, m, "mandibula", 0.25f + 0.2f * Sin(TAU * 2f * t), 0, 0);
                }
                else
                {
                    P(p, m, "cuello", 0.7f, 0, 0);
                    P(p, m, "craneo", 0.3f, 0, 0);
                    P(p, m, "mandibula", 0.3f + 0.25f * abre, 0, 0);
                }
                Respira(0.4f);
                break;
            }
            case "alerta":
                if (alerta == "erguirse")
                {
                    // La liebre se yergue sobre las traseras, con las delanteras recogidas, y mira (ADW, Lepus arcticus).
                    const float pit = -0.85f;
                    var c0 = m.Bone("columna-0"); var c1 = m.Bone("columna-1"); var pel = m.Bone("pelvis");
                    float zPie = (c0 != null ? c0.at.z : 0f) - (c0 != null ? c0.size.z : 0f) / 2f - (c1 != null ? c1.size.z : 0f) - (pel != null ? pel.size.z : 0f) * 0.45f;
                    p.pitch = pit;
                    p.y = zPie * Sin(pit) + 0.03f;
                    for (int i = 0; i < 2; i++)
                    {
                        P(p, m, FemurV[i], 0.55f, 0, 0);
                        P(p, m, TibiaV[i], -0.5f, 0, 0);
                        P(p, m, Pie[i], 0.85f, 0, 0);
                        P(p, m, Escapula[i], 0.6f, 0, 0);
                        P(p, m, RadioCubito[i], 0.8f, 0, 0);
                    }
                    P(p, m, "cuello", 0.5f, 0, 0);
                    P(p, m, "craneo", 0.25f, 0.35f * Sin(TAU * 0.4f * t), 0);
                    foreach (var h in Role(m, "oreja")) P(p, m, h.id, -0.4f, 0, 0);
                    Respira(0.9f);
                    break;
                }
                if (alerta == "cornear")
                {
                    // El buey almizclero baja la cabeza y enseña los cuernos (en el anillo de defensa, mirando afuera).
                    P(p, m, "cuello", 0.55f, 0, 0);
                    P(p, m, "craneo", 0.35f, 0.12f * Sin(TAU * 0.5f * t), 0);
                    foreach (int s in Lados) P(p, m, Escapula[Si(s)], 0.12f * Pos(Sin(TAU * 0.5f * t + (s < 0 ? 0f : Mathf.PI))), 0, 0);
                    foreach (var h in Role(m, "cola")) P(p, m, h.id, -0.3f, 0, 0);
                    Respira(0.9f);
                    break;
                }
                if (alerta == "colmillos")
                {
                    // La morsa alza la cabeza y enseña los colmillos.
                    P(p, m, "cuello", -0.6f, 0, 0);
                    P(p, m, "craneo", -0.2f, 0.25f * Sin(TAU * 0.3f * t), 0);
                    for (int i = 0; i < 2; i++) P(p, m, Humero[i], -0.25f, 0, 0);
                    Respira(0.7f);
                    break;
                }
                P(p, m, "cuello", m.plan == "cetaceo" ? -0.08f : -0.3f, 0, 0);
                if (andar == "bamboleo") for (int i = 0; i < 2; i++) P(p, m, Humero[i], 0, 0, 0.45f);
                P(p, m, "craneo", -0.1f, 0.35f * Sin(TAU * 0.4f * t), 0);
                foreach (var h in Role(m, "oreja")) P(p, m, h.id, -0.4f, 0, 0);
                if (m.plan == "cetaceo")
                {
                    // Se asoma vertical a mirar (spyhop).
                    p.pitch = -0.9f;
                    p.y = 0.2f;
                }
                else
                {
                    // x positivo sube la cola (T19b); solo la base, sin enroscar las colas largas.
                    var cola = Role(m, "cola");
                    if (cola.Length > 0) P(p, m, cola[0].id, 0.3f, 0, 0);
                }
                Respira(0.8f);
                break;
            case "calma":
            {
                P(p, m, "cuello", m.plan == "cetaceo" ? 0.05f : 0.15f, 0, 0);
                foreach (var h in Role(m, "oreja")) P(p, m, h.id, 0.4f, 0, 0);
                if (m.plan == "cetaceo") P(p, m, "aleta-caudal", 0.12f * Sin(TAU * 0.15f * t), 0, 0);
                else { var cola = Role(m, "cola"); if (cola.Length > 0) P(p, m, cola[0].id, -0.15f, 0, 0); }
                Respira(0.25f);
                break;
            }
        }
    }
}
