using UnityEngine;

/// <summary>
/// LA RAÍZ DE LA ESCENA DEL SANTUARIO 3 (montaña hueca; PB-171 lote M9, docs/areas/santuario3.md). La pone
/// <c>Sanctuary3SceneBuilder</c>; cada parte (montaña, islas, nave, cielo, árboles, pisos) es un hijo que se rehace solo.
/// Guarda lo que la prueba 167 no puede leer de la geometría: qué escenas lleva cada registro de los murales y cuáles quedan
/// (un registro que toca un piso del muro se quita y sus escenas pasan a otro de su cultura, como en CodeShip <c>wallArt(keepOut)</c>).
/// </summary>
public class Sanctuary3Site : MonoBehaviour
{
    public static Sanctuary3Site Instance { get; private set; }

    /// <summary>Texto de cada registro (índice <see cref="Sanctuary3Rule.RegisterIndex"/>): sus escenas, separadas por « · ».</summary>
    public string[] registerScenes = new string[0];
    /// <summary>¿Queda el registro (no toca ningún piso del muro)?</summary>
    public bool[] registerKept = new bool[0];

    void OnEnable() { Instance = this; }
    void OnDisable() { if (Instance == this) Instance = null; }

    /// <summary>La parte <paramref name="name"/> (<see cref="Sanctuary3Rule.Parts"/>), o null si no está construida.</summary>
    public Transform Part(string name) => transform.Find(name);
}
