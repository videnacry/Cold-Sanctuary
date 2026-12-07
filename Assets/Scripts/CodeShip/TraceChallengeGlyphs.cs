using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Un glifo que dibujar: sus trazos en orden, cada uno una polilínea en su sentido de dibujo (em, y hacia abajo).</summary>
public class TraceGlyph
{
    public readonly char ch;
    /// <summary>Ancho de avance (em).</summary>
    public readonly float width;
    public readonly List<Vector2>[] strokes;
    public TraceGlyph(char ch, float width, List<Vector2>[] strokes) { this.ch = ch; this.width = width; this.strokes = strokes; }
}

/// <summary>
/// LOS GLIFOS DE LAS FÓRMULAS (CodeShip `trazos/data/glyphs.ts`, retos-trazos.md §Glifos): las mayúsculas de los símbolos químicos
/// (A–Z salvo J y Q, con las que no empieza ningún elemento), las minúsculas que son segunda letra de algún símbolo (a–z salvo j, q, w,
/// x; la «n» también es el subíndice del polímero), los dígitos 0–9 (los subíndices, en grande de uno en uno), «+», «−» y paréntesis.
/// Cada uno, sus trazos en el orden y sentido de la caligrafía escolar (de arriba abajo y de izquierda a derecha; las redondas en sentido
/// antihorario desde arriba o desde la derecha), en em con y hacia abajo: 0 arriba de la mayúscula, 1 la línea base, 0,42 la altura de la
/// minúscula, 1,32 el pie de una descendente. Dibujo propio (licencia), sobre los modelos de letra habituales de primaria.
/// </summary>
public static class TraceGlyphs
{
    const float X = 0.42f; // altura de la minúscula
    const float B = 1f;    // línea base

    static Vector2 P(float x, float y) => new Vector2(x, y);
    static List<Vector2> A(float cx, float cy, float rx, float ry, float from, float to) => TraceShape.Arc(cx, cy, rx, ry, from, to);
    static List<Vector2> Tail(List<Vector2> l) { l.RemoveAt(0); return l; }
    /// <summary>Una polilínea de pares x, y.</summary>
    static List<Vector2> L(params float[] xy)
    {
        var o = new List<Vector2>(xy.Length / 2);
        for (int i = 0; i + 1 < xy.Length; i += 2) o.Add(new Vector2(xy[i], xy[i + 1]));
        return o;
    }
    /// <summary>Un trazo hecho de puntos sueltos y arcos, uno tras otro.</summary>
    static List<Vector2> S(params object[] parts)
    {
        var o = new List<Vector2>();
        foreach (object p in parts)
        {
            if (p is Vector2 v) o.Add(v);
            else if (p is List<Vector2> l) o.AddRange(l);
        }
        return o;
    }
    static TraceGlyph G(char ch, float width, params List<Vector2>[] strokes) => new TraceGlyph(ch, width, strokes);

    public static readonly TraceGlyph[] All =
    {
        // Capitals.
        G('A', 0.8f, L(0.4f, 0f, 0f, B), L(0.4f, 0f, 0.8f, B), L(0.16f, 0.62f, 0.64f, 0.62f)),
        G('B', 0.66f, L(0f, 0f, 0f, B), S(P(0f, 0f), P(0.38f, 0f), A(0.38f, 0.24f, 0.22f, 0.24f, -90f, 90f), P(0f, 0.48f)), S(P(0f, 0.48f), P(0.4f, 0.48f), A(0.4f, 0.74f, 0.26f, 0.26f, -90f, 90f), P(0f, B))),
        G('C', 0.78f, A(0.42f, 0.5f, 0.4f, 0.5f, -40f, -320f)),
        G('D', 0.72f, L(0f, 0f, 0f, B), S(P(0f, 0f), P(0.3f, 0f), A(0.3f, 0.5f, 0.42f, 0.5f, -90f, 90f), P(0f, B))),
        G('E', 0.6f, L(0f, 0f, 0f, B), L(0f, 0f, 0.6f, 0f), L(0f, 0.5f, 0.5f, 0.5f), L(0f, B, 0.6f, B)),
        G('F', 0.6f, L(0f, 0f, 0f, B), L(0f, 0f, 0.6f, 0f), L(0f, 0.5f, 0.5f, 0.5f)),
        G('G', 0.84f, S(A(0.42f, 0.5f, 0.42f, 0.5f, -40f, -360f), P(0.52f, 0.5f))),
        G('H', 0.7f, L(0f, 0f, 0f, B), L(0.7f, 0f, 0.7f, B), L(0f, 0.5f, 0.7f, 0.5f)),
        G('I', 0.34f, L(0.17f, 0f, 0.17f, B), L(0f, 0f, 0.34f, 0f), L(0f, B, 0.34f, B)),
        G('K', 0.66f, L(0f, 0f, 0f, B), L(0.66f, 0f, 0f, 0.56f), L(0.2f, 0.42f, 0.66f, B)),
        G('L', 0.56f, L(0f, 0f, 0f, B, 0.56f, B)),
        G('M', 0.86f, L(0f, B, 0f, 0f, 0.43f, 0.66f, 0.86f, 0f, 0.86f, B)),
        G('N', 0.72f, L(0f, B, 0f, 0f, 0.72f, B, 0.72f, 0f)),
        G('O', 0.86f, A(0.43f, 0.5f, 0.43f, 0.5f, -90f, -450f)),
        G('P', 0.62f, L(0f, 0f, 0f, B), S(P(0f, 0f), P(0.34f, 0f), A(0.34f, 0.25f, 0.28f, 0.25f, -90f, 90f), P(0f, 0.5f))),
        G('R', 0.66f, L(0f, 0f, 0f, B), S(P(0f, 0f), P(0.34f, 0f), A(0.34f, 0.25f, 0.28f, 0.25f, -90f, 90f), P(0f, 0.5f)), L(0.3f, 0.5f, 0.66f, B)),
        G('S', 0.62f, S(A(0.31f, 0.25f, 0.29f, 0.25f, -30f, -270f), Tail(A(0.31f, 0.75f, 0.31f, 0.25f, -90f, 150f)))),
        G('T', 0.72f, L(0f, 0f, 0.72f, 0f), L(0.36f, 0f, 0.36f, B)),
        G('U', 0.72f, S(P(0f, 0f), A(0.36f, 0.64f, 0.36f, 0.36f, 180f, 0f), P(0.72f, 0f))),
        G('V', 0.76f, L(0f, 0f, 0.38f, B, 0.76f, 0f)),
        G('W', 1f, L(0f, 0f, 0.25f, B, 0.5f, 0.3f, 0.75f, B, 1f, 0f)),
        G('X', 0.7f, L(0f, 0f, 0.7f, B), L(0.7f, 0f, 0f, B)),
        G('Y', 0.72f, L(0f, 0f, 0.36f, 0.5f), L(0.72f, 0f, 0.36f, 0.5f), L(0.36f, 0.5f, 0.36f, B)),
        G('Z', 0.66f, L(0f, 0f, 0.66f, 0f, 0f, B, 0.66f, B)),
        // Lowercase (an element symbol's second letter; «n» also the polymer's subscript).
        G('a', 0.52f, A(0.25f, 0.71f, 0.25f, 0.29f, -20f, -380f), L(0.52f, X, 0.52f, B)),
        G('b', 0.54f, L(0f, 0f, 0f, B), A(0.27f, 0.71f, 0.27f, 0.29f, 180f, 540f)),
        G('c', 0.5f, A(0.26f, 0.71f, 0.26f, 0.29f, -40f, -320f)),
        G('d', 0.54f, A(0.27f, 0.71f, 0.27f, 0.29f, 0f, -360f), L(0.54f, 0f, 0.54f, B)),
        G('e', 0.52f, S(P(0.01f, 0.72f), P(0.51f, 0.72f), A(0.26f, 0.71f, 0.25f, 0.29f, 0f, -320f))),
        G('f', 0.46f, S(A(0.32f, 0.16f, 0.14f, 0.14f, -20f, -180f), P(0.18f, B)), L(0.02f, 0.45f, 0.4f, 0.45f)),
        G('g', 0.52f, A(0.25f, 0.66f, 0.25f, 0.24f, -20f, -380f), S(P(0.5f, X), P(0.5f, 1.1f), A(0.28f, 1.1f, 0.22f, 0.2f, 0f, 160f))),
        G('h', 0.52f, L(0f, 0f, 0f, B), S(P(0f, 0.64f), A(0.26f, 0.64f, 0.26f, 0.2f, 180f, 360f), P(0.52f, B))),
        G('i', 0.16f, L(0.08f, X, 0.08f, B), L(0.08f, 0.16f, 0.08f, 0.22f)),
        G('k', 0.5f, L(0f, 0f, 0f, B), L(0.46f, X, 0f, 0.76f), L(0.15f, 0.66f, 0.5f, B)),
        G('l', 0.16f, L(0.08f, 0f, 0.08f, B)),
        G('m', 0.82f, L(0f, X, 0f, B), S(P(0f, 0.6f), A(0.205f, 0.6f, 0.205f, 0.18f, 180f, 360f), P(0.41f, B)), S(P(0.41f, 0.6f), A(0.615f, 0.6f, 0.205f, 0.18f, 180f, 360f), P(0.82f, B))),
        G('n', 0.52f, L(0f, X, 0f, B), S(P(0f, 0.64f), A(0.26f, 0.64f, 0.26f, 0.2f, 180f, 360f), P(0.52f, B))),
        G('o', 0.54f, A(0.27f, 0.71f, 0.27f, 0.29f, -90f, -450f)),
        G('p', 0.54f, L(0f, X, 0f, 1.32f), A(0.27f, 0.71f, 0.27f, 0.29f, 180f, 540f)),
        G('r', 0.4f, L(0f, X, 0f, B), S(P(0f, 0.68f), A(0.22f, 0.66f, 0.22f, 0.22f, 180f, 310f))),
        G('s', 0.46f, S(A(0.23f, 0.565f, 0.21f, 0.145f, -30f, -270f), Tail(A(0.23f, 0.855f, 0.23f, 0.145f, -90f, 150f)))),
        G('t', 0.38f, L(0.15f, 0.12f, 0.15f, 0.88f, 0.2f, 0.98f, 0.36f, B), L(0f, X, 0.36f, X)),
        G('u', 0.52f, S(P(0f, X), A(0.26f, 0.76f, 0.26f, 0.24f, 180f, 0f), P(0.52f, X)), L(0.52f, X, 0.52f, B)),
        G('v', 0.52f, L(0f, X, 0.26f, B, 0.52f, X)),
        G('y', 0.52f, L(0f, X, 0.26f, B), L(0.52f, X, 0.12f, 1.32f)),
        G('z', 0.46f, L(0f, X, 0.46f, X, 0f, B, 0.46f, B)),
        // Digits (the subscripts, drawn big one at a time).
        G('0', 0.56f, A(0.28f, 0.5f, 0.28f, 0.5f, -90f, -450f)),
        G('1', 0.36f, L(0.06f, 0.22f, 0.3f, 0f, 0.3f, B)),
        G('2', 0.58f, S(A(0.28f, 0.28f, 0.27f, 0.27f, -160f, 40f), P(0f, B), P(0.58f, B))),
        G('3', 0.56f, S(A(0.26f, 0.25f, 0.25f, 0.25f, -150f, 90f), Tail(A(0.26f, 0.75f, 0.29f, 0.25f, -90f, 150f)))),
        G('4', 0.6f, L(0.42f, 0f, 0f, 0.68f, 0.6f, 0.68f), L(0.44f, 0.3f, 0.44f, B)),
        G('5', 0.56f, S(P(0.08f, 0f), P(0.05f, 0.44f), A(0.27f, 0.68f, 0.28f, 0.32f, -125f, 150f)), L(0.08f, 0f, 0.54f, 0f)),
        G('6', 0.58f, S(A(0.52f, 0.62f, 0.5f, 0.62f, -105f, -180f), A(0.29f, 0.72f, 0.28f, 0.28f, 180f, -180f))),
        G('7', 0.56f, L(0f, 0f, 0.56f, 0f, 0.2f, B)),
        G('8', 0.56f, A(0.28f, 0.24f, 0.22f, 0.24f, -90f, -450f), A(0.28f, 0.74f, 0.28f, 0.26f, -90f, 270f)),
        G('9', 0.56f, A(0.28f, 0.3f, 0.27f, 0.3f, 0f, -360f), L(0.55f, 0.3f, 0.46f, B)),
        // Signs and brackets.
        G('+', 0.62f, L(0f, 0.5f, 0.62f, 0.5f), L(0.31f, 0.19f, 0.31f, 0.81f)),
        G('−', 0.62f, L(0f, 0.5f, 0.62f, 0.5f)),
        G('(', 0.32f, A(0.48f, 0.5f, 0.44f, 0.56f, -115f, -245f)),
        G(')', 0.32f, A(-0.16f, 0.5f, 0.44f, 0.56f, -65f, 65f)),    };

    static Dictionary<char, TraceGlyph> _by;
    static Dictionary<char, TraceGlyph> By
    {
        get
        {
            if (_by != null) return _by;
            _by = new Dictionary<char, TraceGlyph>();
            foreach (var g in All) _by[g.ch] = g;
            return _by;
        }
    }

    /// <summary>El glifo de un carácter (lanza si no lo hemos dibujado).</summary>
    public static TraceGlyph Of(char ch)
    {
        if (By.TryGetValue(ch == '-' ? '−' : ch, out TraceGlyph g)) return g;
        throw new ArgumentException($"Sin glifo para «{ch}»");
    }
    public static bool Has(char ch) => By.ContainsKey(ch == '-' ? '−' : ch);
}
