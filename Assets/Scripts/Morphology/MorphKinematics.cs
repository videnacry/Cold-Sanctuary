using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// CINEMÁTICA DIRECTA de la librería de morfología (portada de CodeShip `morfologia/insecto-humano.ts`: `euler`, `marcos`,
/// `bloquesMundo`, `suelo`): la misma composición que la figura (nodo en `at`, girado en reposo + giro; bloque en
/// `center`), con Euler XYZ de three.js (R = Rx·Ry·Rz). Matemática pura (sin Transform), para calcular dónde queda el
/// suelo de una pose (la marmota erguida) y el apoyo y el equilibrio de los insecto-humanos (lote M8, MorphHumanoid).
/// </summary>
public static class MorphKinematics
{
    /// <summary>Matriz de giro 3×3 por filas (`R3`).</summary>
    public struct R3
    {
        public float m0, m1, m2, m3, m4, m5, m6, m7, m8;
        public static R3 Euler(float x, float y, float z)
        {
            float a = Mathf.Cos(x), b = Mathf.Sin(x), c = Mathf.Cos(y), d = Mathf.Sin(y), e = Mathf.Cos(z), f = Mathf.Sin(z);
            return new R3 { m0 = c * e, m1 = -c * f, m2 = d, m3 = a * f + b * e * d, m4 = a * e - b * f * d, m5 = -b * c, m6 = b * f - a * e * d, m7 = b * e + a * f * d, m8 = a * c };
        }
        public static R3 operator *(R3 A, R3 B) => new R3
        {
            m0 = A.m0 * B.m0 + A.m1 * B.m3 + A.m2 * B.m6, m1 = A.m0 * B.m1 + A.m1 * B.m4 + A.m2 * B.m7, m2 = A.m0 * B.m2 + A.m1 * B.m5 + A.m2 * B.m8,
            m3 = A.m3 * B.m0 + A.m4 * B.m3 + A.m5 * B.m6, m4 = A.m3 * B.m1 + A.m4 * B.m4 + A.m5 * B.m7, m5 = A.m3 * B.m2 + A.m4 * B.m5 + A.m5 * B.m8,
            m6 = A.m6 * B.m0 + A.m7 * B.m3 + A.m8 * B.m6, m7 = A.m6 * B.m1 + A.m7 * B.m4 + A.m8 * B.m7, m8 = A.m6 * B.m2 + A.m7 * B.m5 + A.m8 * B.m8,
        };
        /// <summary>Aᵀ·B (`mulT` de insecto-humano-tareas.ts).</summary>
        public static R3 TMul(R3 A, R3 B) => new R3
        {
            m0 = A.m0 * B.m0 + A.m3 * B.m3 + A.m6 * B.m6, m1 = A.m0 * B.m1 + A.m3 * B.m4 + A.m6 * B.m7, m2 = A.m0 * B.m2 + A.m3 * B.m5 + A.m6 * B.m8,
            m3 = A.m1 * B.m0 + A.m4 * B.m3 + A.m7 * B.m6, m4 = A.m1 * B.m1 + A.m4 * B.m4 + A.m7 * B.m7, m5 = A.m1 * B.m2 + A.m4 * B.m5 + A.m7 * B.m8,
            m6 = A.m2 * B.m0 + A.m5 * B.m3 + A.m8 * B.m6, m7 = A.m2 * B.m1 + A.m5 * B.m4 + A.m8 * B.m7, m8 = A.m2 * B.m2 + A.m5 * B.m5 + A.m8 * B.m8,
        };
        /// <summary>Euler XYZ de la matriz (como `Euler.setFromRotationMatrix` de three.js; `aEuler`).</summary>
        public Vector3 ToEuler()
        {
            float y = Mathf.Asin(Mathf.Clamp(m2, -1f, 1f));
            if (Mathf.Abs(m2) < 0.9999999f) return new Vector3(Mathf.Atan2(-m5, m8), y, Mathf.Atan2(-m1, m0));
            return new Vector3(Mathf.Atan2(m7, m4), y, 0f);
        }
        /// <summary>R·v (`aplica`).</summary>
        public Vector3 Apply(Vector3 v) => new Vector3(m0 * v.x + m1 * v.y + m2 * v.z, m3 * v.x + m4 * v.y + m5 * v.z, m6 * v.x + m7 * v.y + m8 * v.z);
    }

    /// <summary>El marco de un hueso en el mundo: giro y posición (L).</summary>
    public struct Frame { public R3 r; public Vector3 p; }

    /// <summary>Un bloque en el mundo: su centro, su volumen (las alas no pesan) y sus ocho esquinas.</summary>
    public struct WorldBlock { public string id; public Vector3 center; public float vol; public Vector3[] corners; }

    /// <summary>El marco de cada hueso en el mundo (en L), con un giro desde el reposo y el cuerpo entero (`marcos`).</summary>
    public static Dictionary<string, Frame> Frames(MorphLibrary.Bone[] skeleton, IReadOnlyDictionary<string, Vector3> giro = null, float y = 0f, float pitch = 0f, float roll = 0f)
    {
        var o = new Dictionary<string, Frame>();
        var b0 = new Frame { r = R3.Euler(pitch, 0f, roll), p = new Vector3(0f, y, 0f) };
        foreach (var h in skeleton)
        {
            var pa = h.parent != null && o.TryGetValue(h.parent, out var f) ? f : b0;
            Vector3 d = Vector3.zero;
            if (giro != null) giro.TryGetValue(h.id, out d);
            var loc = R3.Euler(h.rest.x + d.x, h.rest.y + d.y, h.rest.z + d.z);
            o[h.id] = new Frame { r = pa.r * loc, p = pa.p + pa.r.Apply(h.at) };
        }
        return o;
    }

    /// <summary>Los bloques en el mundo, con la escala de lo que se estira (`bloquesMundo`; sin escala, lo plegado va plegado).</summary>
    public static List<WorldBlock> WorldBlocks(MorphLibrary.Bone[] skeleton, Dictionary<string, Frame> mk, IReadOnlyDictionary<string, Vector3> escala = null)
    {
        var r = new List<WorldBlock>(skeleton.Length);
        foreach (var h in skeleton)
        {
            var fr = mk[h.id];
            Vector3 t;
            if (escala != null && escala.TryGetValue(h.id, out var e)) t = new Vector3(h.size.x * e.x, h.size.y * e.y, h.size.z * e.z);
            else t = new Vector3(h.size.x * (h.folded != 0f ? h.folded : 1f), h.size.y, h.size.z);
            Vector3 c = fr.p + fr.r.Apply(h.center);
            var corners = new Vector3[8];
            int n = 0;
            for (int sx = -1; sx <= 1; sx += 2) for (int sy = -1; sy <= 1; sy += 2) for (int sz = -1; sz <= 1; sz += 2)
                corners[n++] = c + fr.r.Apply(new Vector3(sx * 0.5f * t.x, sy * 0.5f * t.y, sz * 0.5f * t.z));
            // Las alas (membranas o escamas) casi no pesan; los élitros sí.
            bool ala = h.role == "ala-anterior" || h.role == "ala-posterior" || h.translucent;
            r.Add(new WorldBlock { id = h.id, center = c, vol = ala ? 0f : t.x * t.y * t.z, corners = corners });
        }
        return r;
    }

    /// <summary>El centro de masa: todos los bloques con la misma densidad, las alas no pesan (`centroDeMasa`).</summary>
    public static Vector3 CenterOfMass(List<WorldBlock> bs)
    {
        float v = 0f; Vector3 c = Vector3.zero;
        foreach (var b in bs) { v += b.vol; c += b.vol * b.center; }
        return v > 0f ? c / v : c;
    }

    /// <summary>Lo más bajo de los bloques cuyo id cumple <paramref name="match"/> (+∞ si no hay ninguno).</summary>
    public static float Lowest(List<WorldBlock> bs, System.Func<string, bool> match)
    {
        float y = float.PositiveInfinity;
        foreach (var b in bs) if (match(b.id)) foreach (var e in b.corners) if (e.y < y) y = e.y;
        return y;
    }

    /// <summary>Lo más bajo del cuerpo, y (`suelo`).</summary>
    public static float Ground(List<WorldBlock> bs)
    {
        float y = float.PositiveInfinity;
        foreach (var b in bs) foreach (var e in b.corners) if (e.y < y) y = e.y;
        return y;
    }
}
