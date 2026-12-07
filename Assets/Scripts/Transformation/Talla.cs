using UnityEngine;

/// <summary>
/// EL HECHIZO DE TALLA, LA REGLA (PB-171 lote M6, portado de CodeShip <c>magia/domain/talla.ts</c>, commit 85f426f; Berón 2026-12-07 17:53:
/// «agrega el hechizo de tamaño para que los insectos puedan entrar en las áreas humanas con un tamaño adecuado»). Quien lo lanza cambia de
/// tamaño: los insectos gigantes encogen al entrar en un área humana (un puesto, una sala) y crecen al salir. Su talla es la humana si cabe y,
/// si no, la mayor que cabe por la puerta y bajo el techo de la sala, con holgura: así nunca choca con muros ni puertas.
/// FICCIÓN el hechizo; REAL la puerta corriente. Lógica pura: la usa <see cref="TallaBody"/> (el cuerpo que crece o encoge) y la prueba
/// <c>JoyConTest</c>. docs/sistemas/grimorio-y-marchas.md §3.
/// </summary>
public static class Talla
{
    /// <summary>Id del hechizo en el lanzador y en el <see cref="Grimoire"/>.</summary>
    public const string Id = "talla";
    /// <summary>FICCIÓN (nuestra, T21): la talla humana a la que encogen, una persona alta (m).</summary>
    public const float TallaHumana = 1.85f;
    /// <summary>REAL: las puertas de paso corrientes miden 2,03 m (80 in, EE. UU.) a 2,10 m (España, UNE 56803) de alto.</summary>
    public const float PuertaAlto = 2.1f;
    /// <summary>Holgura (m) a cada lado de la puerta y sobre la cabeza (nuestra).</summary>
    public const float HolguraLado = 0.15f, HolguraTecho = 0.2f;
    /// <summary>FICCIÓN: la jugadora crece a la talla de los insectos medianos (la hormiga, la abeja del santuario 3), ×2,5, unos 4 m.</summary>
    public const float CrecerX = 2.5f;
    /// <summary>Su animación (s): cuando acaba, acaba el hechizo (docs/sistemas/spells-suprahechizo-and-thoughts.md §1).</summary>
    public const float DuracionS = 1.5f;
    /// <summary>Segundos antes de poder lanzarlo otra vez (CodeShip: 8 s).</summary>
    public const float EnfriamientoS = 8f;

    /// <summary>La mayor talla (alto, m) con que un cuerpo de <paramref name="anchoPorMetro"/> (su ancho por metro de alto, erguido y sin
    /// antenas) pasa la puerta y está en la sala sin tocar nada.</summary>
    public static float QueCabe(float anchoPorMetro, float puertaAncho, float puertaAlto, float salaAlto)
    {
        float porAlto = Mathf.Min(puertaAlto, salaAlto) - HolguraTecho;
        float porAncho = anchoPorMetro > 0f ? (puertaAncho - 2f * HolguraLado) / anchoPorMetro : float.PositiveInfinity;
        return Mathf.Max(0f, Mathf.Min(porAlto, porAncho));
    }

    /// <summary>La talla a la que encoge para entrar: la humana (o la que se pida) si cabe; si no, la que cabe.</summary>
    public static float ParaEntrar(float anchoPorMetro, float puertaAncho, float puertaAlto, float salaAlto, float deseada = TallaHumana)
        => Mathf.Min(deseada, QueCabe(anchoPorMetro, puertaAncho, puertaAlto, salaAlto));

    /// <summary>¿Pasa un cuerpo de alto <paramref name="alto"/> por la puerta y cabe en la sala?</summary>
    public static bool Cabe(float alto, float anchoPorMetro, float puertaAncho, float puertaAlto, float salaAlto)
        => alto <= QueCabe(anchoPorMetro, puertaAncho, puertaAlto, salaAlto) + 1e-4f;
}
