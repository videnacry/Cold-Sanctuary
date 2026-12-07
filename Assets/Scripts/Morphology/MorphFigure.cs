using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// DIBUJA CUALQUIER ESPECIE de la librería de morfología (lote M7; `FiguraMorfologica` de CodeShip) con BLOQUES
/// ARTICULADOS: cada hueso es un Transform en su articulación (girado en su reposo, en el marco de su padre) con su cubo
/// colgado alrededor; los gestos y las acciones giran los huesos desde el reposo y estiran lo que se estira (párpados,
/// la garganta de la ballena, las alas que se despliegan bajo los élitros). La raíz mide el largo real (o el pedido).
/// Materiales de CubeCreature.Mat (mates y OPACOS, regla del proyecto; las alas membranosas van en un tono aclarado).
/// Sin colliders ni búsquedas por frame (W5). Uso: MorphFigure.Create(especie, padre, largo) y luego Play/Apply.
/// </summary>
public class MorphFigure : MonoBehaviour
{
    public string speciesId;
    public string gesture = "calma";
    /// <summary>Insecto-humano (lote M8): la tarea que hace (MorphHumanoid.Tasks: yoga, andar-erguido, coger…); vacío = su gesto.</summary>
    public string task = "";
    public float tempo = 1f;
    public bool animate = true;
    public float timeOffset;

    MorphLibrary.Species _m;
    Transform _body;
    readonly Dictionary<string, Transform> _nodes = new Dictionary<string, Transform>();
    readonly Dictionary<string, Transform> _blocks = new Dictionary<string, Transform>();
    readonly List<Renderer> _renderers = new List<Renderer>();
    List<GameObject> _marks;

    public MorphLibrary.Species Species => _m;
    public Transform Node(string boneId) => _nodes.TryGetValue(boneId, out var t) ? t : null;
    public int Pieces => _blocks.Count;
    /// <summary>La escala de la raíz (m por L).</summary>
    public float Scale => transform.localScale.y;

    /// <summary>Crea la figura de la especie, en el suelo mirando a +z, con el largo dado (m; ≤ 0 = su largo real).</summary>
    public static MorphFigure Create(string speciesId, Transform parent, float length = 0f)
    {
        var m = MorphLibrary.Get(speciesId);
        if (m == null) { Debug.LogWarning($"[Morfologia] especie desconocida: {speciesId}"); return null; }
        return Create(m, parent, length);
    }

    /// <summary>Crea la figura de una especie dada (p. ej. el pulpo con las proporciones de su edad, <see cref="GiantOctopus.SkeletonAt"/>).</summary>
    public static MorphFigure Create(MorphLibrary.Species m, Transform parent, float length = 0f)
    {
        if (m == null) return null;
        var go = new GameObject($"Morfologia_{m.id}");
        if (parent) go.transform.SetParent(parent, false);
        var f = go.AddComponent<MorphFigure>();
        f.Build(m, length > 0f ? length : m.Length);
        return f;
    }

    void Build(MorphLibrary.Species m, float length)
    {
        _m = m; speciesId = m.id;
        transform.localScale = Vector3.one * length;
        _body = new GameObject("Cuerpo").transform;
        _body.SetParent(transform, false);
        foreach (var h in m.skeleton)
        {
            var n = new GameObject(h.id).transform;
            n.SetParent(h.parent != null && _nodes.TryGetValue(h.parent, out var p) ? p : _body, false);
            n.localPosition = h.at;
            n.localRotation = MorphLibrary.Rot(h.rest);
            _nodes[h.id] = n;
            // Cuerpo blando (el pulpo): un elipsoide inscrito en su caja, como en CodeShip.
            var b = GameObject.CreatePrimitive(h.soft ? PrimitiveType.Sphere : PrimitiveType.Cube);
            b.name = "bloque";
            var col = b.GetComponent<Collider>();
            if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
            b.transform.SetParent(n, false);
            b.transform.localPosition = h.center;
            b.transform.localScale = BlockSize(h, null);
            Color c = m.ColorOf(h);
            if (h.translucent) c = Color.Lerp(c, Color.white, 0.35f);   // todo opaco: el ala membranosa, más clara
            var rend = b.GetComponent<Renderer>();
            rend.sharedMaterial = CubeCreature.Mat(c);
            _renderers.Add(rend);
            _blocks[h.id] = b.transform;
        }
    }

    static Vector3 BlockSize(MorphLibrary.Bone h, MorphPose p)
    {
        Vector3 e = new Vector3(h.folded > 0f ? h.folded : 1f, 1f, 1f);
        if (p != null && p.scale.TryGetValue(h.id, out var s)) e = s;
        // Un bloque de tamaño 0 desaparece en Unity igual que en three.js; se evita el 0 exacto (rompe normales).
        return new Vector3(Mathf.Max(1e-4f, h.size.x * e.x), Mathf.Max(1e-4f, h.size.y * e.y), Mathf.Max(1e-4f, h.size.z * e.z));
    }

    /// <summary>Pone una pose: giro desde el reposo, escala de lo que se estira y el cuerpo entero.</summary>
    public void Apply(MorphPose p)
    {
        if (_m == null || p == null) return;
        foreach (var h in _m.skeleton)
        {
            p.rot.TryGetValue(h.id, out Vector3 d);
            _nodes[h.id].localRotation = MorphLibrary.Rot(h.rest + d);
            _blocks[h.id].localScale = BlockSize(h, p);
        }
        _body.localPosition = new Vector3(0f, p.y, 0f);
        _body.localRotation = MorphLibrary.Rot(new Vector3(p.pitch, 0f, p.roll));
    }

    /// <summary>El gesto en el instante t (s).</summary>
    public void Play(string g, float t) => Apply(MorphGestures.Pose(_m, g, t, tempo));

    /// <summary>Una acción de conducta (dormir, mamar, incubar…) t segundos después de empezarla.</summary>
    public void PlayAction(string action, float t) => Apply(MorphActions.PoseAction(_m, action, t));

    /// <summary>Una tarea del insecto-humano (yoga, andar erguido, coger, señalar, comer, dormir, volar…) en el instante t (s).</summary>
    public void PlayTask(string id, float t) => Apply(exactTasks ? MorphHumanoid.Pose(_m, id, t * tempo) : MorphHumanoid.CachedPose(_m, id, t * tempo));
    /// <summary>La galería calcula cada fotograma; en las escenas, la pose en caché (W5).</summary>
    public bool exactTasks;

    void Update()
    {
        if (!animate || _m == null) return;
        if (!string.IsNullOrEmpty(task) && _m.plan == "insecto-humano") PlayTask(task, Time.time + timeOffset);
        else Play(gesture, Time.time + timeOffset);
    }

    /// <summary>Enseña o esconde el bloque de un hueso (el insecto-humano vestido esconde las alas bajo la ropa).</summary>
    public void SetBlockVisible(string boneId, bool on)
    {
        if (_blocks.TryGetValue(boneId, out var b) && b != null && b.TryGetComponent(out Renderer r)) r.enabled = on;
    }

    /// <summary>Enseña las articulaciones (un punto rojo en cada una), como el botón «Huesos» de la galería.</summary>
    public void ShowJoints(bool on)
    {
        if (on && _marks == null)
        {
            _marks = new List<GameObject>();
            float r = 0.012f;
            foreach (var h in _m.skeleton)
            {
                if (h.role == "adorno" || h.role == "pupila") continue;
                var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                s.name = "articulacion";
                var col = s.GetComponent<Collider>();
                if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
                s.transform.SetParent(_nodes[h.id], false);
                s.transform.localScale = Vector3.one * r * 2f;
                s.GetComponent<Renderer>().sharedMaterial = CubeCreature.Mat(new Color(1f, 0.19f, 0.19f));
                _marks.Add(s);
            }
        }
        if (_marks != null) foreach (var g in _marks) g.SetActive(on);
    }

    /// <summary>La caja de todos sus bloques en el mundo (para asentarla en el suelo y encuadrarla).</summary>
    public Bounds WorldBounds()
    {
        bool any = false; var bb = new Bounds(transform.position, Vector3.zero);
        foreach (var r in _renderers)
        {
            if (!r || !r.enabled) continue;
            if (!any) { bb = r.bounds; any = true; } else bb.Encapsulate(r.bounds);
        }
        return bb;
    }
}
