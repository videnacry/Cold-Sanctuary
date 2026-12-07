using UnityEngine;

/// <summary>
/// UN PISO DEL SANTUARIO 1 NACIDO DEL MURO DE LA NAVE (E2 en el santuario 3; PB-171 lote M9, docs/areas/santuario3.md §Pisos).
/// Lo pone <c>Sanctuary3SceneBuilder</c> al copiar cada piso de los edificios-árbol de la SampleScene; guarda dónde quedó para la
/// prueba 167 (separación, molinete, que toque su muro) y para apartar los registros de los murales que tocaría.
/// </summary>
public class Sanctuary3WallFloor : MonoBehaviour
{
    public string building = "";
    /// <summary>Piso k del edificio (0 el más bajo) y su nivel en el muro (k / 2).</summary>
    public int index, level, column;
    /// <summary>Muro (0 norte, 1 este, 2 sur, 3 oeste), centro a lo largo del muro y medio ancho (m).</summary>
    public int wall;
    public float along, halfAlong;
    /// <summary>Cuánto sale del muro (m) y la altura de su suelo y de lo más alto que lleva (local de la nave).</summary>
    public float depth, y, top;
    /// <summary>Hueco entre el muro y el canto de atrás del piso (m).</summary>
    public float wallGap;

    /// <summary>Lo que ocupa en su muro (along, y): de su suelo a lo más alto, y al menos 8 m encima (keepOut de los murales).</summary>
    public Rect WallRect => new Rect(along - halfAlong, y - 1f, halfAlong * 2f, Mathf.Max(top - y, Sanctuary3Rule.FloorKeepOutAbove) + 1f);
}
