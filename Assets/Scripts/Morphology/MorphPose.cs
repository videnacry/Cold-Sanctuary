using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Una POSE de la librería de morfología (lote M7; `Pose` de CodeShip `morfologia/gestos.ts`): el giro de cada hueso
/// DESDE SU REPOSO (rad, Euler XYZ, siempre dentro de su rango), la escala de lo que se estira (párpados, la garganta de la
/// ballena, las alas plegadas bajo los élitros: multiplica el tamaño del bloque) y el cuerpo entero (altura en L, cabeceo
/// y balanceo en rad). La calculan MorphGestures (gestos) y MorphActions (acciones de las conductas); la pone MorphFigure.
/// </summary>
public sealed class MorphPose
{
    public readonly Dictionary<string, Vector3> rot = new Dictionary<string, Vector3>();
    public readonly Dictionary<string, Vector3> scale = new Dictionary<string, Vector3>();
    public float y, pitch, roll;

    /// <summary>Suma un giro dado para el lado DERECHO al hueso b (el izquierdo se refleja: y y z cambian de signo).</summary>
    public void Put(MorphLibrary.Bone b, Vector3 d)
    {
        if (b == null) return;
        float s = b.side < 0 ? -1f : 1f;
        rot.TryGetValue(b.id, out Vector3 c);
        rot[b.id] = new Vector3(c.x + d.x, c.y + s * d.y, c.z + s * d.z);
    }
    public void Put(MorphLibrary.Species m, string boneId, Vector3 d) => Put(m.Bone(boneId), d);

    /// <summary>Nada sale de su rango; lo que no tiene rango no se mueve (como al final de `pose` en CodeShip).</summary>
    public MorphPose Clamp(MorphLibrary.Species m)
    {
        var keys = new List<string>(rot.Keys);
        foreach (string id in keys)
        {
            var b = m.Bone(id);
            if (b == null || !b.hasRange) { rot.Remove(id); continue; }
            Vector3 d = rot[id];
            rot[id] = new Vector3(Mathf.Clamp(d.x, b.rangeMin.x, b.rangeMax.x), Mathf.Clamp(d.y, b.rangeMin.y, b.rangeMax.y), Mathf.Clamp(d.z, b.rangeMin.z, b.rangeMax.z));
        }
        return this;
    }

}
