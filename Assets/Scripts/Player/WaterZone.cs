using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// LOS DOS MARES (Berón 2026-11-05: separar el santuario en dos; docs/areas/sitio-nuclear.md §20). El santuario 1 es la plataforma somera: 16 m de agua y placas finas. Lo hondo está en el
/// Santuario Marino (otra escena): 500 m, la media real del mar de Ross, y solo se llega por la línea. A nado no se pasa del fondo somero.
/// </summary>
public static class SeaRule
{
    /// <summary>El mar del santuario 1.</summary>
    public const float Surface = -0.25f, Depth = 16f;
    public const float FloorY = Surface - Depth;
    /// <summary>Las placas de hielo del santuario 1. Con 25 cm fuera del agua, esto es hielo marino: unos 2 m, no una plataforma.</summary>
    public const float PlateThickness = 1.5f;
    /// <summary>El mar del Santuario Marino.</summary>
    public const float MarineDepth = 500f, MarineFloorY = Surface - MarineDepth;
}


/// <summary>
/// VOLUMEN DE AGUA NADABLE: un Collider (trigger) que abarca el agua bajo su superficie (el mar bajo la banquisa, la
/// columna de agua de la raíz del árbol…). La SUPERFICIE es lo más alto del volumen. Quien nada (<see cref="SwimBody"/>,
/// el jugador, los que andan con <see cref="PathMover"/>) pregunta por la posición —<see cref="SurfaceAt"/>— en vez de
/// fiarse del borde del trigger: así un teletransporte o una puerta que lo saque del agua no lo deja «nadando fantasma»,
/// y cualquiera (no solo el jugador) sabe si está en el agua, a qué altura queda la superficie y cuánto cubre.
/// El tinte bajo el agua lo pone <see cref="SwimBody"/> según la altura de la CÁMARA (no al tocar el trigger).
/// </summary>
[RequireComponent(typeof(Collider))]
public class WaterZone : MonoBehaviour
{
    public Color underwaterFogColor = new Color(0.05f, 0.2f, 0.35f);

    static readonly List<WaterZone> _all = new List<WaterZone>();
    /// <summary>Los volúmenes de agua activos.</summary>
    public static IReadOnlyList<WaterZone> All => _all;

    Collider _col;
    public Collider Volume => _col != null ? _col : (_col = GetComponent<Collider>());
    /// <summary>Altura de la superficie del agua (lo más alto del volumen).</summary>
    public float Surface => Volume.bounds.max.y;

    /// <summary>El volumen que sigue justo encima (las capas del globo de agua, <see cref="WaterGlobe"/>): si el punto queda bajo él, la superficie
    /// es la de la columna entera y no la de esta capa (CodeShip #107: «cada capa frenaba en su superficie»). Null: un volumen suelto.</summary>
    public WaterZone above;

    /// <summary>La superficie del agua sobre <paramref name="p"/>: la de este volumen o, si hay capas encima que cubren esa vertical, la de la más alta.</summary>
    public float ColumnSurface(Vector3 p)
    {
        WaterZone z = this;
        for (int n = 0; n < 128 && z.above != null; n++)
        {
            WaterZone a = z.above;
            if (!a.isActiveAndEnabled || !a.Contains(new Vector3(p.x, a.Volume.bounds.min.y + 0.05f, p.z))) break;
            z = a;
        }
        return z.Surface;
    }

    /// <summary>El globo al que pertenece esta capa (null: un volumen suelto). Su trigger es un prisma algo más ancho que la piel pixelada:
    /// dentro de él, solo es agua lo que la piel dibuja (<see cref="WaterGlobe.Contains"/>, por celdas; revisión del PR #353).</summary>
    WaterGlobe _globe;

    void OnEnable() { if (!_all.Contains(this)) _all.Add(this); _globe = GetComponentInParent<WaterGlobe>(); }
    void OnDisable() => _all.Remove(this);

    /// <summary>¿El punto está dentro del volumen? (sirve para cajas giradas y columnas; ClosestPoint da el propio punto si está dentro)</summary>
    public bool Contains(Vector3 p)
    {
        Collider c = Volume;
        if (c == null || !c.enabled || !c.bounds.Contains(p)) return false;
        if (_globe != null) return _globe.Contains(p);   // capa del globo: las celdas de su piel, no el prisma
        if (c is BoxCollider || c is SphereCollider || c is CapsuleCollider || (c is MeshCollider mc && mc.convex))
            return (c.ClosestPoint(p) - p).sqrMagnitude < 1e-6f;
        return true;   // malla cóncava: basta la caja que la envuelve
    }

    /// <summary>El agua que hay en la vertical de <paramref name="p"/>: la zona cuyo volumen contiene ese punto (o, si el punto
    /// queda por ENCIMA de la superficie, el de la superficie justo debajo). Devuelve null si ahí no hay agua.</summary>
    public static WaterZone At(Vector3 p)
    {
        WaterZone best = null; float bestSurface = float.NegativeInfinity;
        for (int i = 0; i < _all.Count; i++)
        {
            WaterZone z = _all[i];
            if (z == null || !z.isActiveAndEnabled) continue;
            Bounds b = z.Volume.bounds;
            if (p.y < b.min.y) continue;
            Vector3 q = p; if (q.y > b.max.y - 0.01f) q.y = b.max.y - 0.01f;
            if (!z.Contains(q)) continue;
            if (b.max.y > bestSurface) { best = z; bestSurface = b.max.y; }   // volúmenes solapados: el de la superficie más alta
        }
        return best;
    }

    /// <summary>¿Hay agua en la vertical de <paramref name="p"/>? <paramref name="surface"/> = su superficie.</summary>
    public static bool SurfaceAt(Vector3 p, out float surface)
    {
        WaterZone z = At(p);
        surface = z != null ? z.ColumnSurface(p) : float.NegativeInfinity;
        return z != null;
    }

    /// <summary>¿El punto está bajo el agua (dentro de un volumen, por debajo de su superficie)?</summary>
    public static bool Underwater(Vector3 p) => SurfaceAt(p, out float s) && p.y < s;
}
