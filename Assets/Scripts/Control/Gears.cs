using UnityEngine;

/// <summary>
/// LAS MARCHAS Y «ACELERAR» (PB-171 lote M6, portado de CodeShip <c>aerial-sanctuary/domain/gears.ts</c>, <c>ui/gear-pad.ts</c> y
/// <c>sanctuary-one/domain/effort.ts</c>, commit 85f426f). Lógica pura (sin escena): la usan <see cref="PlayerController"/> (la velocidad)
/// y <see cref="JoyConMap"/> (los nombres de B, L y R).
///  · Una sola escalera de marchas x1, x3, x6, x9 (Berón en CodeShip 2026-11-28: «al volar existen velocidades… x1, x3, x6, x9»; ronda 5:
///    «las velocidades también se deben agregar a correr»). Multiplica la velocidad de lo que hace: x1 es el paso real; x3–x9 son ficción
///    (la gente del santuario es así de rápida). Corriendo y nadando cada medio tiene la suya.
///  · Se cambia CON EL PULGAR DERECHO MIENTRAS SE MUEVE (Berón 2026-12-07 17:53: «debería poder cambiar marchas mientras me muevo, por lo
///    cual imagino que el cambio de marchas debería pasar a los botones de la derecha»): L «Marcha −» y R «Marcha +», teclas [ y ].
///  · B se llama por donde se mueve (Berón 2026-12-07: «al nado le falta su versión de correr… ¿o lo llamamos acelerar?»): «Correr» a pie,
///    «Acelerar» nadando y volando (en natación se dice esprintar).
/// docs/sistemas/grimorio-y-marchas.md.
/// </summary>
public static class Gears
{
    public enum Medium { Ground, Water, Air }

    /// <summary>La escalera de marchas (CodeShip GEARS).</summary>
    public static readonly int[] Ladder = { 1, 3, 6, 9 };
    public const KeyCode DownKey = KeyCode.LeftBracket, UpKey = KeyCode.RightBracket;

    /// <summary>
    /// REAL. Nadar tranquilo: un adulto medio nada 100 m en ~2 min (0,83 m/s; Polar, «What is a good swimming pace?»), ~0,9 m/s; un crol
    /// rápido, ~2 m/s (récords del mundo de 100 m libres: 51,68 s mujeres, 1,93 m/s; 46,40 s hombres, 2,16 m/s, Pan Zhanle 2024;
    /// Wikipedia, «World record progression 100 metres freestyle»).
    /// </summary>
    public const float SwimEasyMs = 0.9f, SwimSprintMs = 2.0f;
    /// <summary>«Acelerar» nadando o volando: el paso × la razón del crol rápido al tranquilo (≈ 2,2). Antes aquí era ×1,5 sin fuente.
    /// Lo REAL es la RAZÓN: el nado de aquí (PlayerController.swimSpeed, 3 m/s) es ya más rápido que el récord, licencia de juego como el
    /// 2,2 m/s del santuario 1 de CodeShip; con su x1 no se cambia aquí el paso de nado del juego entero.</summary>
    public const float AccelerateX = SwimSprintMs / SwimEasyMs;

    /// <summary>Una marcha arriba (+1) o abajo (−1), parando en x1 y x9. Una marcha fuera de la escalera vuelve a x1.</summary>
    public static int Shift(int gear, int dir)
    {
        int i = System.Array.IndexOf(Ladder, gear);
        if (i < 0) return Ladder[0];
        return Ladder[Mathf.Clamp(i + (dir > 0 ? 1 : dir < 0 ? -1 : 0), 0, Ladder.Length - 1)];
    }

    /// <summary>El nombre de B: «Correr» a pie; «Acelerar» en el agua y en el aire.</summary>
    public static string RunWord(Medium m) => m == Medium.Ground ? "Correr" : "Acelerar";

    /// <summary>Qué se mueve con la marcha en cada medio («la marcha de carrera x3»).</summary>
    public static string What(Medium m) => m == Medium.Ground ? "carrera" : m == Medium.Water ? "nado" : "vuelo";
}
