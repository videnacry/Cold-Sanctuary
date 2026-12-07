using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// LOS GESTOS DE T19b (portado de CodeShip `morfologia/gestos-mas.ts`): correr (galope o brincos), planear (las alas
/// quietas y extendidas, las primarias abiertas como dedos; la ardilla voladora con el patagio), cernirse (el cernícalo:
/// el cuerpo inclinado, la cabeza quieta, la cola abierta y el aleteo rápido en el sitio) y trepar (el treparriscos por la
/// pared, abriendo las alas; las cabras, ladera arriba). Y lo que añaden a los gestos de siempre: las plumas de vuelo y de
/// la cola se abren al volar y se pliegan al posarse, el patagio se recoge, la marmota se yergue en alerta y el zorro
/// salta sobre el ratón al acecho. Funciones puras del tiempo, como MorphGestures.cs.
/// </summary>
public static partial class MorphGestures
{
    /// <summary>El gesto de siempre más cercano a uno de T19b (`CERCANO`): correr y trepar → andar; planear y cernirse → volar.</summary>
    public static string Near(string g)
    {
        switch (g)
        {
            case "correr": case "trepar": return "andar";
            case "planear": case "cernirse": return "volar";
            default: return null;
        }
    }

    static bool IsNew(string g) => g == "correr" || g == "planear" || g == "cernirse" || g == "trepar";
    static bool IsFlight(string g) => g == "volar" || g == "planear" || g == "cernirse";

    /// <summary>`gestosMas`: los gestos nuevos de cuadrúpedos y aves, o los de siempre (Vertebrate), y sus añadidos.</summary>
    static void More(MorphLibrary.Species m, string g, float t, MorphPose p)
    {
        if (!IsNew(g) || (m.plan != "cuadrupedo" && m.plan != "ave")) Vertebrate(m, g, t, p);
        else
        {
            // Los párpados como en los demás gestos: cuánto tapan y un parpadeo cada 3,7 s.
            foreach (var h in Role(m, "parpado")) p.scale[h.id] = new Vector3(1f, Mod(t, 3.7f) > 3.55f ? 4.4f : Lid(g), 1f);
            if (m.plan == "ave")
            {
                if (g == "correr") RunBird(m, t, p);
                else if (g == "trepar") ClimbBird(m, t, p);
                else if (g == "cernirse") Wings(m, t, p, false);
                else Wings(m, t, p, true);
            }
            else if (g == "correr") Run(m, t, p);
            else if (g == "trepar") Climb(m, t, p);
            else if (g == "planear") GlidePatagium(m, t, p);
        }
        if (g == "alerta" && m.move.upright) Upright(m, t, p);
        if (g == "alerta" && m.move.pounce) Pounce(m, t, p);
        Feathers(m, g, t, p);
        foreach (var h in Role(m, "patagio")) P(p, m, h.id, 0, 0, g == "planear" ? Opens(h, 2) : 0f);
    }

    /// <summary>Lo que se abre una pieza (pluma, patagio) desde su reposo: el extremo de su rango en el eje k (el de más
    /// giro), visto del lado derecho (`abre`).</summary>
    static float Opens(MorphLibrary.Bone h, int k)
    {
        float a = h.hasRange ? h.rangeMin[k] : 0f;
        float b = h.hasRange ? h.rangeMax[k] : 0f;
        float v = Mathf.Abs(a) > Mathf.Abs(b) ? a : b;
        return h.side < 0 ? -v : v;
    }

    /// <summary>Las plumas de vuelo (primarias) y las de la cola (rectrices), una a una: abiertas en el aire, plegadas en tierra.</summary>
    static void Feathers(MorphLibrary.Species m, string g, float t, MorphPose p)
    {
        bool vuela = IsFlight(g);
        // El treparriscos abre las alas a golpes mientras trepa (enseña el carmín).
        float golpe = g == "trepar" ? Mathf.Pow(Pos(Sin(TAU * 0.7f * t)), 2f) : 0f;
        float prim = vuela ? 1f : golpe;
        float cola = g == "planear" || g == "cernirse" ? 1f : g == "volar" ? 0.55f + 0.25f * Sin(TAU * 0.3f * t) : g == "alerta" ? 0.3f : golpe * 0.6f;
        foreach (var h in Role(m, "pluma"))
        {
            float f = h.id.StartsWith("rectriz") ? cola : prim;
            if (f > 0f) P(p, m, h.id, 0, Opens(h, 1) * f, 0);
            // T20: lo que se estrecha plegado (las secundarias) recobra su ancho al abrirse.
            if (h.folded != 0f) p.scale[h.id] = new Vector3(h.folded + (1f - h.folded) * f, 1f, 1f);
        }
        // Las alas en hoz (el vencejo) llevan la mano hacia atrás también al batir.
        float b = m.move.hasGlide ? m.move.glideSweep : 0f;
        if (b != 0f && vuela) for (int i = 0; i < 2; i++) P(p, m, Mano[i], 0, b, 0);
    }

    /// <summary>Las alas extendidas: quietas y con su diedro (planear) o batiendo rápido con el cuerpo inclinado (cernirse).</summary>
    static void Wings(MorphLibrary.Species m, float t, MorphPose p, bool planear)
    {
        var mv = m.move;
        float diedro = mv.hasGlide ? mv.glideDihedral : 0.06f;
        float hz = VisibleHz(Hz(mv.wingHz, 4f));
        float phi = TAU * hz * t;
        float amp = !planear ? Mathf.Min(1f, Hz(mv.wingAmp, 0.6f) * 1.4f) : 0f;
        foreach (int s in Lados)
        {
            int i = Si(s);
            P(p, m, Humero[i], 0, -RestY(m, Humero[i]) * s + 0.1f, planear ? diedro + 0.03f * Sin(TAU * 0.2f * t) : amp * Sin(phi));
            P(p, m, RadioCubito[i], 0, -RestY(m, RadioCubito[i]) * s, planear ? 0f : 0.2f * Sin(phi - 0.6f));
            P(p, m, Mano[i], 0, -RestY(m, Mano[i]) * s, planear ? -diedro * 0.5f : 0.35f * Sin(phi - 1f));
            // Las patas recogidas al planear; colgando un poco al cernirse, listas para caer sobre el topillo.
            P(p, m, FemurV[i], planear ? 0.6f : 0.3f, 0, 0);
            P(p, m, TibiaV[i], planear ? 0.8f : 0.4f, 0, 0);
        }
        if (planear)
        {
            // Gobierna con la cola y se ladea despacio en los giros.
            P(p, m, "cola", -0.05f, 0.12f * Sin(TAU * 0.13f * t), 0);
            P(p, m, "cuello", -0.15f, 0, 0);
            P(p, m, "craneo", 0.1f, 0.25f * Sin(TAU * 0.09f * t), 0);
            p.y = 1.2f;
            p.roll = 0.14f * Sin(TAU * 0.07f * t);
        }
        else
        {
            // El cernícalo: el cuerpo inclinado, la cola abierta y baja, y la cabeza quieta mirando al suelo.
            p.pitch = -0.55f;
            p.y = 1.2f + 0.01f * Sin(phi);
            P(p, m, "cola", -0.25f, 0, 0);
            P(p, m, "cuello", 0.35f, 0, 0);
            P(p, m, "craneo", 0.45f, 0, 0);
        }
    }

    static void RunBird(MorphLibrary.Species m, float t, MorphPose p)
    {
        // La perdiz nival sube corriendo la ladera: zancadas rápidas, el cuello adelante, las alas algo sueltas.
        float f = Mathf.Min(3f, Hz(m.move.stepHz, 2f) * 2f);
        float phi = TAU * f * t;
        for (int i = 0; i < 2; i++)
        {
            float ps = phi + (i == 0 ? 0f : Mathf.PI);
            float sube = Pos(Cos(ps));
            P(p, m, FemurV[i], -0.55f * Sin(ps), 0, 0);
            P(p, m, TibiaV[i], 0.6f * sube, 0, 0);
            P(p, m, Pie[i], -0.45f * sube, 0, 0);
            P(p, m, Humero[i], 0, 0, -0.15f);
        }
        P(p, m, "cuello", -0.3f, 0, 0);
        P(p, m, "cola", 0.15f, 0, 0);
        p.pitch = 0.12f;
        p.y = 0.02f * Mathf.Abs(Sin(phi));
    }

    static void ClimbBird(MorphLibrary.Species m, float t, MorphPose p)
    {
        // El treparriscos sube la pared a saltitos, erguido contra la roca, picando en las grietas y abriendo las alas.
        float salto = Pos(Sin(TAU * 1.4f * t));
        float golpe = Mathf.Pow(Pos(Sin(TAU * 0.7f * t)), 2f);
        foreach (int s in Lados)
        {
            int i = Si(s);
            P(p, m, FemurV[i], -0.5f + 0.3f * salto, 0, 0);
            P(p, m, TibiaV[i], 0.5f * salto, 0, 0);
            P(p, m, Humero[i], 0, -RestY(m, Humero[i]) * s * 0.55f * golpe, 0.35f * golpe);
            P(p, m, RadioCubito[i], 0, -RestY(m, RadioCubito[i]) * s * 0.5f * golpe, 0);
            P(p, m, Mano[i], 0, -RestY(m, Mano[i]) * s * 0.5f * golpe, 0);
        }
        P(p, m, "cola", -0.3f, 0, 0);
        P(p, m, "cuello", 0.25f, 0, 0);
        P(p, m, "craneo", 0.35f * Pos(Sin(TAU * 0.9f * t + 1f)), 0.3f * Sin(TAU * 0.4f * t), 0);
        P(p, m, "mandibula", 0.15f * Pos(Sin(TAU * 1.8f * t)), 0, 0);
        p.pitch = -1.05f;
        p.y = 0.28f + 0.08f * salto;
    }

    /// <summary>Las cuatro patas a su fase (0–1 del ciclo), con su amplitud y cuánto suben al avanzar (`pasos`).</summary>
    static void Steps(MorphLibrary.Species m, MorphPose p, (string id, float off)[] fase, float f, float t, float amp, float lift)
    {
        foreach (var (id, off) in fase)
        {
            float phi = TAU * (f * t - off);
            float sube = Pos(Cos(phi));
            int l = id.EndsWith("izq") ? 0 : 1;
            P(p, m, id, -amp * Sin(phi), 0, 0);
            if (id.StartsWith("escapula"))
            {
                P(p, m, RadioCubito[l], lift * 1.3f * sube, 0, 0);
                P(p, m, Mano[l], lift * 0.7f * sube, 0, 0);
            }
            else
            {
                P(p, m, TibiaV[l], lift * sube, 0, 0);
                P(p, m, Pie[l], lift * 0.6f * sube, 0, 0);
            }
        }
    }

    static readonly (string, float)[] Brinco = { ("femur-v-izq", 0f), ("femur-v-der", 0.04f), ("escapula-izq", 0.5f), ("escapula-der", 0.54f) };
    static readonly (string, float)[] Galope = { ("femur-v-izq", 0f), ("femur-v-der", 0.1f), ("escapula-izq", 0.5f), ("escapula-der", 0.6f) };

    static void Run(MorphLibrary.Species m, float t, MorphPose p)
    {
        // Galope rotatorio (las delanteras y las traseras a destiempo) o brincos (las traseras juntas, luego las delanteras):
        // la columna se flexiona y se estira con la zancada, el cuerpo vuela entre apoyos, la cola equilibra.
        bool brinco = m.move.run == "brinco";
        float f = Mathf.Min(3.2f, Hz(m.move.stepHz, 1f) * 2.2f);
        Steps(m, p, brinco ? Brinco : Galope, f, t, 0.7f, 0.55f);
        float phi = TAU * f * t;
        P(p, m, "columna-1", 0.1f * Sin(phi), 0, 0);
        P(p, m, "pelvis", 0.08f * Sin(phi - 0.5f), 0, 0);
        P(p, m, "cuello", -0.25f + 0.1f * Sin(phi + 1f), 0, 0);
        foreach (var h in Role(m, "oreja")) P(p, m, h.id, 0.35f, 0, 0);
        var cola = Role(m, "cola");
        for (int i = 0; i < cola.Length; i++) P(p, m, cola[i].id, i == 0 ? -0.2f : 0.05f * Sin(phi - i), 0.1f * Sin(phi - i * 0.6f), 0);
        p.y = (brinco ? 0.06f : 0.035f) * Pos(Sin(phi));
        p.pitch = (brinco ? 0.12f : 0.05f) * Sin(phi + 0.5f);
    }

    static void Climb(MorphLibrary.Species m, float t, MorphPose p)
    {
        // Las cabras ladera arriba: paso lento, la pata sube mucho, el cuerpo inclinado hacia arriba, el cuello estirado.
        float f = Hz(m.move.stepHz, 1f) * 0.8f;
        Steps(m, p, PasoLateral, f, t, 0.4f, 0.8f);
        P(p, m, "cuello", -0.15f, 0, 0);
        P(p, m, "craneo", 0.15f, 0.2f * Sin(TAU * 0.3f * t), 0);
        p.pitch = -0.22f;
        p.y = 0.1f;
    }

    static void GlidePatagium(MorphLibrary.Species m, float t, MorphPose p)
    {
        // La ardilla voladora: las cuatro patas abiertas a los lados tensan el patagio; la cola larga hace de timón.
        for (int i = 0; i < 2; i++)
        {
            P(p, m, Escapula[i], 0.45f, 0, 1.3f);
            P(p, m, Humero[i], -0.5f, 0, 0);
            P(p, m, RadioCubito[i], 0.05f, 0, 0);
            P(p, m, FemurV[i], 0.35f, 0, 1.25f);
            P(p, m, TibiaV[i], -0.3f, 0, 0);
        }
        var cola = Role(m, "cola");
        for (int i = 0; i < cola.Length; i++) P(p, m, cola[i].id, i == 0 ? -0.35f : 0.04f * Sin(TAU * 0.4f * t - i), 0.08f * Sin(TAU * 0.25f * t - i * 0.5f), 0);
        P(p, m, "cuello", -0.1f, 0, 0);
        p.y = 1.0f;
        p.roll = 0.1f * Sin(TAU * 0.15f * t);
    }

    static readonly Dictionary<string, float> _upright = new Dictionary<string, float>();

    /// <summary>La marmota vigila erguida sobre las patas traseras, las manos junto al pecho, y silba (`erguirse`).</summary>
    static void Upright(MorphLibrary.Species m, float t, MorphPose p)
    {
        p.pitch = -1.2f;
        for (int i = 0; i < 2; i++)
        {
            P(p, m, Escapula[i], 0.75f, 0, 0);
            P(p, m, RadioCubito[i], -0.8f, 0, 0);
            P(p, m, FemurV[i], 0.15f, 0, 0);
            P(p, m, TibiaV[i], 0.85f, 0, 0);
            P(p, m, Pie[i], -0.9f, 0, 0);
        }
        P(p, m, "cuello", 0.85f, 0, 0);
        P(p, m, "craneo", 0.55f, 0, 0);
        P(p, m, "mandibula", Mathf.Pow(Pos(Sin(TAU * 0.5f * t)), 8f) * 0.35f, 0, 0);
        foreach (var h in Role(m, "cola")) P(p, m, h.id, -0.3f, 0, 0);
        // De pie sobre los pies: lo más bajo del cuerpo, a ras del suelo (una vez por especie, con la pose quieta).
        if (!_upright.TryGetValue(m.id, out float y))
        {
            var giro = new Dictionary<string, Vector3>();
            for (int i = 0; i < 2; i++)
            {
                giro[Escapula[i]] = new Vector3(0.75f, 0, 0);
                giro[RadioCubito[i]] = new Vector3(-0.8f, 0, 0);
                giro[FemurV[i]] = new Vector3(0.15f, 0, 0);
                giro[TibiaV[i]] = new Vector3(0.85f, 0, 0);
                giro[Pie[i]] = new Vector3(-0.9f, 0, 0);
            }
            y = -MorphKinematics.Ground(MorphKinematics.WorldBlocks(m.skeleton, MorphKinematics.Frames(m.skeleton, giro, 0f, -1.2f, 0f)));
            _upright[m.id] = y;
        }
        p.y = y;
    }

    /// <summary>El zorro al acecho: escucha, se agacha y salta en arco sobre el ratón, cayendo de morro con las patas
    /// delante (`abalanzarse`; ciclo de 4,5 s).</summary>
    public static void Pounce(MorphLibrary.Species m, float t, MorphPose p)
    {
        float u = Mod(t, 4.5f) / 4.5f;
        if (u < 0.5f) return;
        if (u < 0.7f)
        {
            float k0 = (u - 0.5f) / 0.2f;
            p.y = -0.04f * k0;
            for (int i = 0; i < 2; i++) P(p, m, TibiaV[i], 0.4f * k0, 0, 0);
            return;
        }
        float k = (u - 0.7f) / 0.3f;
        p.y = 0.9f * Sin(Mathf.PI * k);
        p.pitch = -0.6f + 1.5f * k;
        for (int i = 0; i < 2; i++)
        {
            P(p, m, Escapula[i], -0.7f, 0, 0);
            P(p, m, FemurV[i], 0.6f, 0, 0);
        }
        foreach (var h in Role(m, "cola")) P(p, m, h.id, 0.2f * (1f - k), 0, 0);
    }
}
