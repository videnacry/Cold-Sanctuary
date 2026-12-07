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

    /// <summary>Mezcla dos poses (w = 0: a; 1: b), hueso a hueso.</summary>
    public static MorphPose Mix(MorphPose a, MorphPose b, float w)
    {
        var r = new MorphPose { y = Mathf.Lerp(a.y, b.y, w), pitch = Mathf.Lerp(a.pitch, b.pitch, w), roll = Mathf.Lerp(a.roll, b.roll, w) };
        foreach (var k in a.rot.Keys) { b.rot.TryGetValue(k, out var bv); r.rot[k] = Vector3.Lerp(a.rot[k], bv, w); }
        foreach (var k in b.rot.Keys) if (!r.rot.ContainsKey(k)) r.rot[k] = b.rot[k] * w;
        foreach (var k in a.scale.Keys) r.scale[k] = b.scale.TryGetValue(k, out var bs) ? Vector3.Lerp(a.scale[k], bs, w) : Vector3.Lerp(a.scale[k], Vector3.one, w);
        foreach (var k in b.scale.Keys) if (!r.scale.ContainsKey(k)) r.scale[k] = Vector3.Lerp(Vector3.one, b.scale[k], w);
        return r;
    }
}
