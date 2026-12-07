using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// LOS GESTOS DE LARVAS Y PUPAS (portado de CodeShip `morfologia/insecto-fases.ts`, `gestoFase`). Larvas: reptan por
/// ONDAS que van de la cola a la cabeza (los segmentos se encogen y se alargan; las falsas patas se levantan al pasar la
/// onda), comen moviendo la cabeza y las mandíbulas o los ganchos, se alertan alzando la parte de delante (la oruga del
/// Apolo saca el osmeterio) y en calma respiran. Pupas: quietas; alertas, retuercen el abdomen. Las ninfas usan los
/// gestos de insecto (MorphGestures.cs).
/// </summary>
public static partial class MorphGestures
{
    static readonly Dictionary<MorphLibrary.Species, MorphLibrary.Bone[]> _axes = new Dictionary<MorphLibrary.Species, MorphLibrary.Bone[]>();

    /// <summary>El eje del cuerpo: protórax, mesotórax, metatórax y abdomen, en ese orden.</summary>
    static MorphLibrary.Bone[] Axis(MorphLibrary.Species m)
    {
        if (_axes.TryGetValue(m, out var r)) return r;
        var l = new List<MorphLibrary.Bone>();
        l.AddRange(Role(m, "protorax")); l.AddRange(Role(m, "mesotorax")); l.AddRange(Role(m, "metatorax")); l.AddRange(Role(m, "abdomen"));
        r = l.ToArray(); _axes[m] = r;
        return r;
    }

    static void PhaseGesture(MorphLibrary.Species m, string g, float t, MorphPose p)
    {
        var ejes = Axis(m);
        float f = Hz(m.move.stepHz, 1f);
        foreach (var h in Role(m, "osmeterio")) p.scale[h.id] = g == "alerta" ? Vector3.one : new Vector3(0.05f, 0.05f, 0.05f);
        var abd = Role(m, "abdomen");
        if (m.phase != null && m.phase.stage == "pupa")
        {
            if (g == "alerta") for (int i = 0; i < abd.Length; i++) P(p, m, abd[i].id, 0.05f * Sin(TAU * 2.2f * t), 0.22f * Sin(TAU * 1.6f * t - i * 0.35f), 0);
            else foreach (var h in abd) p.scale[h.id] = new Vector3(1f, 1f + 0.01f * Sin(TAU * 0.2f * t), 1f);
            return;
        }
        var boca = Role(m, "mandibula-insecto");
        switch (g)
        {
            case "andar":
            {
                // La onda: de atrás adelante; cada segmento se alarga y se adelgaza al pasar.
                int n = ejes.Length;
                for (int i = 0; i < n; i++)
                {
                    float ph = TAU * f * t + ((float)i / n) * TAU;
                    P(p, m, ejes[i].id, 0.08f * Sin(ph), 0.04f * Sin(TAU * f * 0.5f * t), 0);
                    float k = 0.12f * Sin(ph);
                    p.scale[ejes[i].id] = new Vector3(1f - k * 0.5f, 1f - k * 0.5f, 1f + k);
                }
                foreach (var h in Role(m, "falsa-pata")) P(p, m, h.id, 0.5f * Pos(Sin(TAU * f * t + ((h.index < 0 ? 0 : h.index) / 10f) * TAU)), 0, 0);
                foreach (var h in Role(m, "coxa"))
                {
                    int par = h.index < 0 ? 0 : h.index;
                    float ph = TAU * f * t + ((par != 1) == (h.side < 0) ? 0f : Mathf.PI);
                    P(p, m, h.id, 0, -0.4f * Sin(ph), 0);
                    P(p, m, FromCoxa(h.id, "-femur"), 0, 0, 0.25f * Pos(Cos(ph)));
                }
                P(p, m, "cabeza", 0.1f * Sin(TAU * f * t), 0.15f * Sin(TAU * 0.4f * t), 0);
                break;
            }
            case "comer":
            {
                // La cabeza baja y barre (la oruga come el borde de la hoja de lado a lado); las mandíbulas o los ganchos muerden.
                P(p, m, "cabeza", 0.25f + 0.15f * Sin(TAU * 1.5f * t), 0.35f * Sin(TAU * 0.5f * t), 0);
                P(p, m, "protorax", 0.1f, 0, 0);
                float muerde = 0.35f + 0.3f * Sin(TAU * 2.5f * t);
                foreach (var h in boca)
                {
                    if (h.id.StartsWith("gancho")) P(p, m, h.id, 0.5f * Sin(TAU * 2f * t), 0, 0);
                    else P(p, m, h.id, 0, muerde, 0);
                }
                foreach (var h in Role(m, "antena")) P(p, m, h.id, 0.2f * Sin(TAU * 2f * t), 0, 0);
                break;
            }
            case "alerta":
            {
                // Alza la parte de delante y mira; la oruga del Apolo saca el osmeterio.
                P(p, m, "protorax", -0.45f, 0, 0);
                P(p, m, "mesotorax", -0.2f, 0, 0);
                P(p, m, "cabeza", -0.3f, 0.4f * Sin(TAU * 0.6f * t), 0);
                foreach (var h in boca) P(p, m, h.id, 0, 0.6f, 0);
                for (int i = 0; i < abd.Length; i++) P(p, m, abd[i].id, 0, 0.06f * Sin(TAU * 1.5f * t - i * 0.4f), 0);
                p.y = 0.01f;
                break;
            }
            default:
            {
                float k = 1f + 0.03f * Sin(TAU * 0.3f * t);
                foreach (var h in ejes) p.scale[h.id] = new Vector3(k, k, 1f);
                P(p, m, "cabeza", 0.1f, 0.08f * Sin(TAU * 0.2f * t), 0);
                break;
            }
        }
    }
}
