using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// EL CUERPO DEL PULPO GIGANTE (PB-171 lote M2, docs/fauna/pulpo-gigante.md). Una sola versión del pulpo en todo el juego: la de la LIBRERÍA DE
/// MORFOLOGÍA (lote M7): su esqueleto de bloques (<see cref="MorphFigure"/>, especie «pulpo») con las proporciones de SU EDAD
/// (<see cref="GiantOctopus.SkeletonAt"/>: nace con los brazos de un tercio del manto y 3 ventosas; nada encoge nunca) y sus posturas
/// (<see cref="MorphGestures.OctopusPose"/>, el <c>posePulpo</c> de CodeShip): <see cref="Pose.Jet"/> a chorro (manto delante, brazos juntos
/// detrás), <see cref="Pose.Hover"/> flota con los brazos abiertos como un PARAGUAS y las puntas hacia arriba (nunca caídos), <see cref="Pose.Sleep"/>
/// ENROSCADO, <see cref="Pose.Climb"/> AGARRADO a un tronco, <see cref="Pose.Folded"/> plegado en el huevo. Este componente solo elige la postura,
/// la MEZCLA sin saltos (cada giro se acerca al nuevo) y responde mientras aprende (<see cref="GiantOctopusLessons.Show"/>): sus colores, su
/// tinta, un brazo trabajando, su camuflaje. Sin colisionadores y sin búsquedas por frame.
/// </summary>
public class GiantOctopusBody : MonoBehaviour
{
    public enum Pose { Folded, Jet, Hover, Sleep, Climb }

    public Pose pose = Pose.Hover;
    /// <summary>Lo que muestra mientras aprende (null: nada).</summary>
    public GiantOctopusLessons.Show? showing;
    /// <summary>Se enrosca (0 … 1), para darse la vuelta en el huevo.</summary>
    public float curl;

    static readonly Color Sand = new Color(0.86f, 0.78f, 0.6f), Rock = new Color(0.42f, 0.34f, 0.28f), Algae = new Color(0.25f, 0.33f, 0.18f),
        InkC = new Color(0.06f, 0.05f, 0.08f);

    MorphFigure _fig;
    int _builtDay = int.MinValue;
    Material _skin, _web;
    Color _skinC, _webC;
    readonly List<Renderer> _skinR = new List<Renderer>(), _webR = new List<Renderer>();
    readonly MorphPose _now = new MorphPose();
    readonly List<(Transform t, float born)> _ink = new List<(Transform, float)>();
    float _lastInk = -99f;

    /// <summary>Le da la forma de <paramref name="days"/> (desde la eclosión) y su tamaño: el largo del manto en metros. Rehace la figura solo al cambiar
    /// de día de edad (la forma cambia despacio).</summary>
    public void Shape(float days, float mantleMeters)
    {
        int d = Mathf.FloorToInt(days);
        if (_fig == null || d != _builtDay)
        {
            MorphLibrary.Species s = GiantOctopus.SkeletonAt(days);
            if (s == null) return;
            if (_fig != null) Destroy(_fig.gameObject);
            _fig = MorphFigure.Create(s, transform, 1f);
            _fig.animate = false;
            _builtDay = d;
            Paint(s);
        }
        _fig.transform.localScale = Vector3.one * Mathf.Max(0.01f, mantleMeters);
    }

    // La piel y la membrana, con un material propio (cambian de color); lo demás (ojos, ventosas, pico) con los de la librería.
    void Paint(MorphLibrary.Species s)
    {
        _skinR.Clear(); _webR.Clear();
        if (_skin == null)
        {
            _skinC = s.palette.TryGetValue("piel", out var c) ? c : new Color(0.37f, 0.76f, 0.72f);
            _webC = s.palette.TryGetValue("membrana", out var w) ? w : _skinC * 0.8f;
            _skin = new Material(CubeCreature.Mat(_skinC)) { name = "Pulpo_piel" };
            _web = new Material(CubeCreature.Mat(_webC)) { name = "Pulpo_membrana" };
        }
        foreach (MorphLibrary.Bone b in s.skeleton)
        {
            Transform n = _fig.Node(b.id);
            Renderer r = n != null && n.childCount > 0 ? n.GetChild(0).GetComponent<Renderer>() : null;   // el bloque es el primer hijo de su hueso
            if (r == null || r.name != "bloque") continue;
            if (b.color == "piel") { r.sharedMaterial = _skin; _skinR.Add(r); }
            else if (b.color == "membrana") { r.sharedMaterial = _web; _webR.Add(r); }
        }
    }

    void Update()
    {
        if (_fig == null) return;
        float t = Time.time, k = 1f - Mathf.Exp(-3f * Time.deltaTime);
        string arms = pose == Pose.Folded ? MorphGestures.OctopusArms.Plegados : pose == Pose.Jet ? MorphGestures.OctopusArms.Chorro
            : pose == Pose.Sleep ? MorphGestures.OctopusArms.Dormir : pose == Pose.Climb ? MorphGestures.OctopusArms.Trepar : MorphGestures.OctopusArms.Flotar;
        MorphPose want = MorphGestures.OctopusPose(new OctopusState
        {
            arms = arms, t = t, curl = curl, breathe = pose == Pose.Sleep ? 0.5f : 1f, jet = pose == Pose.Jet ? 1f : 0f,
            works = showing == GiantOctopusLessons.Show.Arm, wave = pose == Pose.Sleep ? 0.2f : (float?)null,
        });
        // La mezcla: cada giro y cada escala se acercan a los de la postura pedida (sin saltos al cambiar de una a otra).
        foreach (var kv in want.rot) _now.rot[kv.Key] = _now.rot.TryGetValue(kv.Key, out Vector3 c) ? Vector3.Lerp(c, kv.Value, k) : kv.Value;
        foreach (var kv in want.scale) _now.scale[kv.Key] = _now.scale.TryGetValue(kv.Key, out Vector3 c) ? Vector3.Lerp(c, kv.Value, k) : kv.Value;
        _fig.Apply(_now);
        Colors(t);
        Ink(t);
    }

    // Sus colores: los suyos; mientras habla, cambian por turnos; con el camuflaje, arena, rocas y algas; fuera del agua, algo más oscuro.
    void Colors(float t)
    {
        Color c = _skinC, w = _webC;
        switch (showing)
        {
            case GiantOctopusLessons.Show.Colors: c = Color.HSVToRGB(Mathf.Repeat(t * 0.12f, 1f), 0.55f, 0.85f); w = c * 0.75f; break;
            case GiantOctopusLessons.Show.Camouflage:
                int phase = (int)(t / 3f) % 3;
                c = phase == 0 ? Sand : phase == 1 ? Rock : Algae; w = phase == 0 ? Sand * 0.9f : phase == 1 ? Sand * 0.7f : InkC; break;
            case GiantOctopusLessons.Show.OutOfWater: c = _skinC * 0.8f; w = _webC * 0.8f; break;
        }
        if (pose == Pose.Sleep) { c = Color.Lerp(c, Color.white, 0.25f); w = Color.Lerp(w, Color.white, 0.25f); }   // duerme pálido
        SetColor(_skin, c); SetColor(_web, w);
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
            Transform from = _fig.Node("sifon");
            GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(g.GetComponent<Collider>());
            g.name = "Tinta";
            g.GetComponent<Renderer>().sharedMaterial = CubeCreature.Mat(InkC);
            g.transform.SetParent(transform, false);
            g.transform.position = from != null ? from.position : transform.position;
            _ink.Add((g.transform, t));
        }
        float ml = _fig.transform.localScale.x;
        for (int i = _ink.Count - 1; i >= 0; i--)
        {
            (Transform p, float born) = _ink[i];
            float age = t - born;
            if (p == null || age > 3f) { if (p != null) Destroy(p.gameObject); _ink.RemoveAt(i); continue; }
            p.localScale = Vector3.one * ml * (0.3f + age * 0.5f);
            p.position += transform.forward * (Time.deltaTime * 0.4f * ml);
        }
    }

    void OnDestroy()
    {
        if (_skin != null) Destroy(_skin);
        if (_web != null) Destroy(_web);
    }
}
