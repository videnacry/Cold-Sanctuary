using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// EL CUERPO DE CUBOS DEL PULPO GIGANTE (PB-171 lote M2, docs/fauna/pulpo-gigante.md; el esqueleto y las posturas de CodeShip
/// <c>fauna/data/morfologia/pulpo.ts</c>, 85f426f, en cubos estilo Minecraft como todo ser de Cold Sanctuary). Un solo modelo de por vida:
/// la cabeza con dos ojos y el sifón, el manto (un saco) y ocho brazos de ocho segmentos, con las proporciones REALES de su edad
/// (<see cref="GiantOctopus.ProportionsAt"/>): nace con los brazos de un tercio del manto, que crecen hasta tres veces el manto.
/// Ejes: la boca en el origen; +y hacia el manto, +z hacia delante (el sifón). La unidad es el largo del manto (ML): la escala del objeto.
/// POSTURAS (se mezclan sin saltos): <see cref="Pose.Jet"/> nada a chorro (manto delante, brazos juntos detrás), <see cref="Pose.Hover"/>
/// flota con los brazos abiertos como un PARAGUAS y las puntas hacia arriba (nunca caídos), <see cref="Pose.Sleep"/> duerme ENROSCADO,
/// <see cref="Pose.Climb"/> AGARRADO a un tronco con los brazos abiertos casi en horizontal, <see cref="Pose.Folded"/> plegado (en el huevo).
/// Mientras aprende responde a su modo (<see cref="GiantOctopusLessons.Show"/>): sus colores, su tinta, un brazo trabajando, su camuflaje.
/// Sin colisionadores (no es una caja invisible) y sin búsquedas por frame.
/// </summary>
public class GiantOctopusBody : MonoBehaviour
{
    public enum Pose { Folded, Jet, Hover, Sleep, Climb }

    public Pose pose = Pose.Hover;
    /// <summary>Lo que muestra mientras aprende (null: nada).</summary>
    public GiantOctopusLessons.Show? showing;
    /// <summary>Se enrosca (0 … 1), para darse la vuelta en el huevo.</summary>
    public float curl;

    const int Segments = 8;
    const float ArmRest = 0.9f, MantleRest = -0.35f, JetHz = 1.1f;
    static readonly float[] Weight = BuildWeights();
    static float[] BuildWeights() { var w = new float[Segments]; float s = 0; for (int j = 0; j < Segments; j++) s += w[j] = 1.25f - 0.1f * j; for (int j = 0; j < Segments; j++) w[j] /= s; return w; }

    static readonly Color Skin = new Color(0.66f, 0.32f, 0.26f), Sand = new Color(0.86f, 0.78f, 0.6f), Rock = new Color(0.42f, 0.34f, 0.28f),
        Algae = new Color(0.25f, 0.33f, 0.18f), Alarm = new Color(0.95f, 0.95f, 0.92f), InkC = new Color(0.06f, 0.05f, 0.08f), EyeC = new Color(0.08f, 0.07f, 0.07f);

    Transform _mantle, _mantleBox;
    readonly Transform[] _armRoot = new Transform[8];
    readonly Transform[,] _seg = new Transform[8, Segments];
    readonly float[] _azimuth = new float[8];
    Material _skin, _spots;
    readonly List<Renderer> _spotted = new List<Renderer>();
    float _builtDays = float.NaN;
    // Los parámetros de la postura, mezclados hacia los de la postura pedida.
    float _base, _curlSeg, _amp, _mantleTilt;
    readonly List<(Transform t, float born)> _ink = new List<(Transform, float)>();
    float _lastInk = -99f;

    /// <summary>Le da la forma de <paramref name="days"/> (desde la eclosión) y su tamaño: el largo del manto en metros. Rehace los cubos solo si la edad
    /// cambió de forma visible (más de un día).</summary>
    public void Shape(float days, float mantleMeters)
    {
        transform.localScale = Vector3.one * Mathf.Max(0.01f, mantleMeters);
        if (!float.IsNaN(_builtDays) && Mathf.Abs(days - _builtDays) < 1f) return;
        _builtDays = days;
        Build(GiantOctopus.ProportionsAt(days));
    }

    void Build(GiantOctopus.Proportions p)
    {
        for (int i = transform.childCount - 1; i >= 0; i--) Destroy(transform.GetChild(i).gameObject);
        _spotted.Clear(); _ink.Clear();
        if (_skin == null) { _skin = NewMat(Skin); _spots = NewMat(Rock); }
        Material eye = CheapMaterials.Opaque(EyeC, "Pulpo");

        float h = GiantOctopus.HeadHeight;
        Cube("Cabeza", transform, new Vector3(0, h * 0.5f, 0), new Vector3(p.head, h, p.head * 0.9f), _skin);
        foreach (int s in new[] { -1, 1 })
            Cube("Ojo", transform, new Vector3(s * p.head * 0.5f, h * 0.62f, p.head * 0.12f), Vector3.one * p.eye, eye);
        Cube("Sifon", transform, new Vector3(0, h * 0.35f, p.head * 0.45f), new Vector3(0.12f, 0.12f, 0.18f), _skin);

        _mantle = new GameObject("Manto").transform;
        _mantle.SetParent(transform, false);
        _mantle.localPosition = new Vector3(0, GiantOctopus.MantleAt, -0.04f);
        _mantleBox = Cube("Saco", _mantle, new Vector3(0, 0.5f, 0), new Vector3(p.mantle, 1f, p.mantle), _skin);

        for (int a = 0; a < 8; a++)
        {
            int n = a / 2 + 1, side = a % 2 == 0 ? 1 : -1;
            _azimuth[a] = side * (n - 0.5f) * 180f / 4f;   // R1–R4 a la derecha, L1–L4 a la izquierda, repartidos por igual (supuesto)
            Transform joint = new GameObject($"Brazo_{(side > 0 ? "der" : "izq")}_{n}").transform;
            joint.SetParent(transform, false);
            _armRoot[a] = joint;
            float thick = p.thick;
            for (int j = 0; j < Segments; j++)
            {
                float len = p.arm * Weight[j];
                Transform seg = new GameObject($"S{j}").transform;
                seg.SetParent(joint, false);
                if (j > 0) seg.localPosition = new Vector3(0, 0, p.arm * Weight[j - 1]);
                float w = Mathf.Max(0.02f, thick * (1f - 0.09f * j));
                Renderer r = Cube("Trozo", seg, new Vector3(0, 0, len * 0.5f), new Vector3(w, w, len * 1.05f), _skin).GetComponent<Renderer>();
                if (j % 2 == 1) _spotted.Add(r);
                if (j < p.suckers) Cube("Ventosa", seg, new Vector3(0, -w * 0.5f, len * 0.5f), new Vector3(w * 0.6f, w * 0.15f, w * 0.6f), _spots);
                _seg[a, j] = seg;
                joint = seg;
            }
        }
        _base = TargetBase(pose); _curlSeg = TargetCurl(pose); _amp = TargetAmp(pose); _mantleTilt = TargetMantle(pose);
    }

    static Material NewMat(Color c)
    {
        var m = new Material(CheapMaterials.Opaque(c, "Pulpo")) { name = "Pulpo_piel" };
        return m;
    }

    static Transform Cube(string name, Transform parent, Vector3 pos, Vector3 size, Material m)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(g.GetComponent<Collider>());
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g.transform;
    }

    // Lo que cada postura pide sobre el reposo (rad): la base del brazo bajo la horizontal, cuánto se enrosca cada trozo (+ hacia las ventosas) y la onda.
    static float TargetBase(Pose p) => p == Pose.Folded || p == Pose.Jet ? Mathf.PI / 2 - ArmRest + 0.06f : p == Pose.Hover ? -0.35f : p == Pose.Sleep ? 0.35f : -0.75f;
    static float TargetCurl(Pose p) => p == Pose.Folded ? -0.06f : p == Pose.Jet ? -0.05f : p == Pose.Hover ? -0.13f : p == Pose.Sleep ? 0.32f : 0.12f;
    static float TargetAmp(Pose p) => p == Pose.Folded ? 0.03f : p == Pose.Jet ? 0.05f : p == Pose.Hover ? 0.14f : p == Pose.Sleep ? 0.03f : 0.06f;
    static float TargetMantle(Pose p) => p == Pose.Folded || p == Pose.Jet ? 0f : p == Pose.Sleep ? MantleRest + 0.15f : MantleRest;

    void Update()
    {
        if (_mantle == null) return;
        float dt = Time.deltaTime, t = Time.time, k = 1f - Mathf.Exp(-3f * dt);
        _base = Mathf.Lerp(_base, TargetBase(pose), k);
        _curlSeg = Mathf.Lerp(_curlSeg, TargetCurl(pose), k);
        _amp = Mathf.Lerp(_amp, TargetAmp(pose), k);
        _mantleTilt = Mathf.Lerp(_mantleTilt, TargetMantle(pose), k);

        // El manto: inclinado atrás en reposo, recto a chorro, doblado hacia delante al enroscarse; late y se contrae al expulsar el agua.
        float stroke = pose == Pose.Jet ? Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 2f * JetHz)) : 0f;
        float breath = 0.04f * Mathf.Sin(t * Mathf.PI * 2f * 0.45f);
        _mantle.localRotation = Quaternion.Euler(Mathf.Rad2Deg * (_mantleTilt + curl * 2.5f), 0, 2f * Mathf.Sin(t * 0.7f));
        float wide = 1f + breath - 0.2f * stroke;
        _mantle.localScale = new Vector3(wide, (1f - breath * 0.5f + 0.08f * stroke) * (1f - 0.25f * curl), wide);

        bool working = showing == GiantOctopusLessons.Show.Arm;
        for (int a = 0; a < 8; a++)
        {
            if (_armRoot[a] == null) continue;
            float phase = _azimuth[a] * Mathf.Deg2Rad * 1.7f;
            _armRoot[a].localRotation = Quaternion.Euler(0, _azimuth[a] + 4.6f * Mathf.Sin(t * 0.6f + phase), 0);
            bool busy = working && a == 0;   // R1 trabaja: se estira y enrosca la punta
            for (int j = 0; j < Segments; j++)
            {
                float w = _amp * Mathf.Sin(t * 1.3f - j * 0.7f + phase);
                float x = (j == 0 ? ArmRest + _base - 0.08f * stroke + curl * 0.45f : _curlSeg + curl * 0.3f) + w * (0.4f + j * 0.12f)
                          + (busy ? (j == 0 ? -0.9f : j > 5 ? 0.5f : -0.05f) : 0f);
                _seg[a, j].localRotation = Quaternion.Euler(Mathf.Rad2Deg * x, 2.9f * Mathf.Sin(t * 0.9f + j + phase), 0);
            }
        }
        Colors(t);
        Ink(t);
    }

    // Sus colores: los suyos; mientras habla, cambian por turnos; con el camuflaje, arena, rocas (moteado) y algas (rayas); la alarma, blanco.
    void Colors(float t)
    {
        Color c = Skin, spot = Rock;
        switch (showing)
        {
            case GiantOctopusLessons.Show.Colors: c = Color.HSVToRGB(Mathf.Repeat(t * 0.12f, 1f), 0.55f, 0.85f); spot = c * 0.7f; break;
            case GiantOctopusLessons.Show.Camouflage:
                int phase = (int)(t / 3f) % 3;
                c = phase == 0 ? Sand : phase == 1 ? Rock : Algae; spot = phase == 0 ? Sand : phase == 1 ? Sand * 0.8f : InkC; break;
            case GiantOctopusLessons.Show.OutOfWater: c = Skin * 0.85f; break;
        }
        if (pose == Pose.Sleep) c *= 0.8f;
        SetColor(_skin, c); SetColor(_spots, spot);
        Material want = showing == GiantOctopusLessons.Show.Camouflage ? _spots : _skin;
        foreach (Renderer r in _spotted) if (r != null && r.sharedMaterial != want) r.sharedMaterial = want;
    }

    static void SetColor(Material m, Color c)
    {
        if (m == null || m.color == c) return;
        m.color = c;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
    }

    // Su tinta (dibuja con ella o avisa del peligro): una nube oscura que sale del sifón, crece y se va.
    void Ink(float t)
    {
        if (showing == GiantOctopusLessons.Show.Ink && t - _lastInk > 2.5f)
        {
            _lastInk = t;
            Transform puff = Cube("Tinta", transform, new Vector3(0, GiantOctopus.HeadHeight * 0.35f, 0.6f), Vector3.one * 0.3f, CheapMaterials.Opaque(InkC, "Pulpo"));
            _ink.Add((puff, t));
        }
        for (int i = _ink.Count - 1; i >= 0; i--)
        {
            (Transform p, float born) = _ink[i];
            float age = t - born;
            if (p == null || age > 3f) { if (p != null) Destroy(p.gameObject); _ink.RemoveAt(i); continue; }
            p.localScale = Vector3.one * (0.3f + age * 0.5f);
            p.localPosition += new Vector3(0, 0, Time.deltaTime * 0.4f);
        }
    }

    void OnDestroy()
    {
        if (_skin != null) Destroy(_skin);
        if (_spots != null) Destroy(_spots);
    }
}
