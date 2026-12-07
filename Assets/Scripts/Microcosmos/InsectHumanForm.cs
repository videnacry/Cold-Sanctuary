using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// EL INSECTO-HUMANO ERGUIDO en el microcosmos (lote M8, PB-171; docs/sistemas/insecto-humanos-erguidos.md). Berón,
/// 2026-12-07: «en lugar de usar centauros como en Cold Sanctuary, usaremos dos piernas grandes, que serán sus patas
/// traseras… y el resto de patas serán como brazos con manos». SUSTITUYE a la postura de centauro de <see cref="CubeInsect"/>:
/// cuando la mente manda (lúcido, o un vecino de era civilizada, siempre erguido) se ve la figura de la librería de
/// morfología (<see cref="MorphLibrary.HumanoidOf"/>: el 3.er par, dos piernas; los pares 1 y 2, cuatro brazos con mano de tres
/// dedos y pulgar) haciendo su tarea (<see cref="MorphHumanoid"/>: anda erguido al moverse, Tadasana parado, o la que
/// fije <see cref="task"/>: yoga, coger, señalar, comer, dormir…); cuando el cuerpo toma el control vuelve el animal de
/// CubeInsect a seis patas. La ROPA, la cara humana y el pelo (lo que se añadió al torso y al cuello después de vestir)
/// pasan al pecho y a la cabeza del cuerpo erguido, ajustados a su caja, y vuelven al animal al bajar.
///
/// Solo las especies que tienen insecto-humano en la librería (<see cref="LibraryId"/>: hormiga, mantis, langosta,
/// mariquita, pelotero, abeja); las demás (pulgón, termita, grillo, hormiga león, araña y la fauna de las eras) siguen como
/// centauro hasta que CodeShip las añada. La figura se construye la primera vez que está del todo erguido, con su estatura
/// (la del centauro erguido, la que ya mide FitHeight) y en Play; en el editor se ve el centauro.
/// </summary>
public class InsectHumanForm : MonoBehaviour
{
    /// <summary>¿Los insectos se yerguen como insecto-humanos (true) o como centauros (false, lo de antes)?</summary>
    public static bool UprightHumanoids = true;

    [Tooltip("Tarea fija (MorphHumanoid.Tasks: tadasana, vrksasana, coger, senalar, sentado-comer, dormir…); vacía = andar al moverse y Tadasana parado.")]
    public string task = "";
    public string libraryId;

    // Lo que era el cuerpo al vestir (lo demás bajo el torso y el cuello es ropa, cara humana o pelo).
    [SerializeField, HideInInspector] List<Transform> _bodyParts = new List<Transform>();
    [SerializeField, HideInInspector] List<Renderer> _bodyRenderers = new List<Renderer>();

    CubeInsect _ci;
    MorphFigure _fig;
    Transform _torso, _neck;
    int _anchorBody = -1;   // cuántos hijos del torso y del cuello son cuerpo (si hay más, es ropa nueva que pasar a la figura)
    bool _shown;
    float _speed;
    Vector3 _last;
    struct Moved { public Transform t, parent; public Vector3 pos, scale; public Quaternion rot; }
    readonly List<Moved> _moved = new List<Moved>();
    readonly List<Renderer> _extraHidden = new List<Renderer>();   // lo que quedó en el centauro sin ser cuerpo (útiles en la mano, manguitos, muñones)

    public bool Shown => _shown;

    /// <summary>La mano de la figura erguida (brazos de arriba; derecha o izquierda) para lo que se coge con la mano (ActivityKit.Hand), o null.</summary>
    public Transform Hand(bool right) => _shown && _fig != null ? _fig.Node(MorphHumanoid.Hand(0, right ? 1 : -1)) : null;
    public MorphFigure Figure => _fig;

    /// <summary>La especie de la librería con insecto-humano para una de CubeInsect (null si no la hay).</summary>
    public static string LibraryId(string species)
    {
        var sp = InsectMorphology.For(species);
        switch (sp != null ? sp.name : "")
        {
            case "Ant": return "hormiga";
            case "Mantis": return "mantis";
            case "Grasshopper": return "saltamontes";
            case "Ladybug": return "mariquita";
            case "DungBeetle": return "pelotero";
            case "SnowBee": return "abeja";
            default: return null;
        }
    }

    /// <summary>
    /// Lo llama CubeInsect.Dress al vestir al adulto (antes de la ropa): apunta qué es cuerpo. Sin insecto-humano en la
    /// librería, o si no es adulto, se quita.
    /// </summary>
    public static void Attach(CubeInsect ci, string species, bool adult)
    {
        var f = ci.GetComponent<InsectHumanForm>();
        string id = adult ? LibraryId(species) : null;
        if (id == null || MorphLibrary.HumanoidOf(id) == null) { if (f != null) { f.Detach(); f.libraryId = null; } ci.form = null; return; }
        if (f == null) f = ci.gameObject.AddComponent<InsectHumanForm>();
        f.Detach();
        f.libraryId = id;
        ci.form = f;
        f._bodyParts.Clear(); f._bodyRenderers.Clear();
        // El cuerpo recién hecho (el viejo, si se redibuja, aún no se ha destruido en Play: es el último «Insecto»).
        Transform root = null;
        foreach (Transform c in ci.transform) if (c.name == "Insecto") root = c;
        if (root == null) return;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) f._bodyParts.Add(t);
        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) f._bodyRenderers.Add(r);
    }

    /// <summary>(2026-12-07, re-test del duelo) QUITA el insecto-humano del ser: la figura y este componente. Lo llama
    /// <see cref="InsectForm.Restore"/> al salir del microcosmos: la figura «Insecto_humano» cuelga del ser (no del «Insecto»), así que
    /// sin esto se quedaba, pequeña y vestida como él, dentro del cuerpo humano de Kushal en el santuario.</summary>
    public void Remove()
    {
        Detach();
        if (Application.isPlaying) Destroy(this); else DestroyImmediate(this);
    }

    /// <summary>Vuelve al animal y quita la figura (al redibujar: metamorfosis, cambio de sexo).</summary>
    void Detach()
    {
        if (_shown) Show(false);
        if (_fig != null) { if (Application.isPlaying) Destroy(_fig.gameObject); else DestroyImmediate(_fig.gameObject); }
        _fig = null;
    }

    void Start() { _ci = GetComponent<CubeInsect>(); _last = transform.position; }

    void Update()
    {
        if (_ci == null) { _ci = GetComponent<CubeInsect>(); if (_ci == null) return; }
        Vector3 v = (transform.position - _last) / Mathf.Max(Time.deltaTime, 1e-4f); v.y = 0f;
        _last = transform.position;
        _speed = Mathf.Lerp(_speed, v.magnitude, Mathf.Clamp01(Time.deltaTime * 6f));
        // Las formas marciales de la mantis (CubeInsect.Martial: Bruce Lee, MantisFist) mueven el cuerpo de CubeInsect: mientras dura, ese.
        bool want = UprightHumanoids && !string.IsNullOrEmpty(libraryId) && _ci.Shown == Metamorphosis.Phase.Adult && _ci.Calm > 0.5f && !_ci.InMartial;
        // La figura se hace la primera vez que está del todo erguido: así mide lo que mide el centauro erguido.
        if (want && _fig == null) { if (_ci.Calm < 0.98f || !Build()) return; }
        if (want != _shown) Show(want);
        if (!_shown) return;
        // Ropa puesta estando erguido (el uniforme de la jornada, un sombrero, la cara): CubeInsect la cuelga del torso o del
        // cuello del centauro (Anchors devuelve antes lo que estaba en la figura): se pasa a la figura.
        if (_anchorBody >= 0 && (_torso != null ? _torso.childCount : 0) + (_neck != null ? _neck.childCount : 0) != _anchorBody) DressAll();
        Animate();
    }

    bool Build()
    {
        var m = MorphLibrary.HumanoidOf(libraryId);
        if (m == null) return false;
        // La estatura: la del cuerpo erguido (sin ropa ni pelo), en el marco del anfitrión.
        float low = float.MaxValue, high = float.MinValue;
        foreach (var r in _bodyRenderers)
        {
            if (r == null || !r.enabled) continue;
            Bounds b = r.bounds;
            float lo = transform.InverseTransformPoint(b.min).y, hi = transform.InverseTransformPoint(b.max).y;
            low = Mathf.Min(low, Mathf.Min(lo, hi)); high = Mathf.Max(high, Mathf.Max(lo, hi));
        }
        if (high - low < 1e-3f) return false;
        _fig = MorphFigure.Create(m, transform, 1f);
        _fig.name = "Insecto_humano";
        _fig.animate = true;
        _fig.task = "tadasana";
        _fig.timeOffset = Random.Range(0f, 30f);
        _fig.transform.localPosition = new Vector3(0f, low, 0f);
        _fig.transform.localRotation = Quaternion.identity;
        _fig.transform.localScale = Vector3.one * ((high - low) / MorphHumanoid.Stature(m));
        // Las alas membranosas: las de debajo de los élitros (mariquita, pelotero) van escondidas, como en el insecto; y el
        // vecino vestido (era civilizada) las lleva bajo la ropa. Opacas (regla del proyecto), sueltas parecían placas.
        bool elytra = m.WithRole("elitro").GetEnumerator().MoveNext();
        foreach (var h in m.skeleton)
            if ((h.role == "ala-anterior" || h.role == "ala-posterior" || h.role == "halterio" || (h.parent != null && h.parent.StartsWith("halterio"))) && (_ci.folk || (elytra && h.role == "ala-posterior")))
                _fig.SetBlockVisible(h.id, false);
        _fig.gameObject.SetActive(false);
        return true;
    }

    void Animate()
    {
        if (!string.IsNullOrEmpty(task)) { _fig.task = task; _fig.tempo = 1f; return; }
        float stride = MorphHumanoid.WalkSpeed(_fig.Species) * _fig.Scale;   // lo que avanza el cuerpo andando (m/s, a su escala)
        if (_speed > 0.05f * _fig.Scale && stride > 1e-4f) { _fig.task = "andar-erguido"; _fig.tempo = Mathf.Clamp(_speed / stride, 0.4f, 2.5f); }
        else { _fig.task = "tadasana"; _fig.tempo = 1f; }
    }

    /// <summary>Erguido (la figura, con la ropa) o animal (el cuerpo de CubeInsect, con la ropa de vuelta).</summary>
    void Show(bool upright)
    {
        // Lo que tiene cogido pasa de la mano de un cuerpo a la del otro (antes de esconder lo que quede en el centauro).
        Transform beforeR = ActivityKit.Hand(gameObject, true), beforeL = ActivityKit.Hand(gameObject, false);
        _shown = upright;
        ActivityKit.MoveProps(gameObject, beforeR, ActivityKit.Hand(gameObject, true));
        ActivityKit.MoveProps(gameObject, beforeL, ActivityKit.Hand(gameObject, false));
        if (_fig != null) _fig.gameObject.SetActive(upright);
        foreach (var r in _bodyRenderers) if (r != null) r.enabled = !upright;
        if (upright && _fig != null) DressAll();
        else PutBack();
    }

    void DressAll()
    {
        if (_torso == null) _torso = Find("Torso");
        if (_neck == null) _neck = Find("Cuello");
        if (_torso != null) Dress(_torso, _fig.Node("mesotorax"), TorsoBox(_torso), ChestBox(_fig.Species));
        if (_neck != null) Dress(_neck, _fig.Node("cabeza"), HeadBox(_neck), BoneBox(_fig.Species.Bone("cabeza")));
        _anchorBody = (_torso != null ? _torso.childCount : 0) + (_neck != null ? _neck.childCount : 0);
        // Lo demás que cuelga del centauro y no es cuerpo (un útil que tenía en la mano, manguitos, el muñón de una herida) no
        // se puede quedar flotando donde estaba el cuerpo oculto: se esconde mientras se ve la figura.
        Transform root = null;
        foreach (var t in _bodyParts) if (t != null && t.name == "Insecto") { root = t; break; }
        if (root != null)
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
                if (r.enabled && !_bodyRenderers.Contains(r)) { r.enabled = false; _extraHidden.Add(r); }
    }

    /// <summary>Devuelve la ropa al torso y al cuello del centauro, donde la buscan las funciones de vestir.</summary>
    void PutBack()
    {
        foreach (var r in _extraHidden) if (r != null) r.enabled = true;
        _extraHidden.Clear();
        foreach (var mv in _moved)
        {
            if (mv.t == null || mv.parent == null) continue;
            mv.t.SetParent(mv.parent, false);
            mv.t.localPosition = mv.pos; mv.t.localRotation = mv.rot; mv.t.localScale = mv.scale;
        }
        _moved.Clear();
    }

    /// <summary>
    /// Antes de vestir (CubeInsect.Anchors): la ropa vuelve al centauro, para que la de antes se quite o se sustituya (Humanize
    /// borra la cara vieja) y no queden dos; la figura se la vuelve a poner en su Update.
    /// </summary>
    public static void BeforeDressing(GameObject host)
    {
        var f = host.GetComponent<InsectHumanForm>();
        if (f != null && f._shown) f.PutBack();
    }

    /// <summary>
    /// La huella (CubeInsect.Footprint) cuando se ve la figura: ancho y largo de sus bloques (y la ropa), de pie o barriendo
    /// una zancada de andar erguido; deja la pose como estaba (la vuelve a poner su Update).
    /// </summary>
    public bool Footprint(bool walking, System.Func<Transform, Vector2> span, out Vector2 best)
    {
        best = Vector2.zero;
        if (!_shown || _fig == null) return false;
        int steps = walking ? 9 : 1;
        float period = MorphHumanoid.Period(_fig.Species, "andar-erguido");
        for (int k = 0; k < steps; k++)
        {
            if (walking) _fig.Apply(MorphHumanoid.CachedPose(_fig.Species, "andar-erguido", period * k / steps));
            else _fig.Apply(MorphHumanoid.CachedPose(_fig.Species, "tadasana", 0f));
            Vector2 f = span(_fig.transform);
            best = new Vector2(Mathf.Max(best.x, f.x), Mathf.Max(best.y, f.y));
        }
        return true;
    }

    Transform Find(string n) { foreach (var t in _bodyParts) if (t != null && t.name == n) return t; return null; }
    bool IsBody(Transform t) => _bodyParts.Contains(t);

    /// <summary>Lleva lo que no es cuerpo de <paramref name="from"/> a <paramref name="to"/>, de una caja a la otra (mismos ejes: el torso erguido del centauro y el mesotórax van girados igual; el cuello y la cabeza, derechos).</summary>
    void Dress(Transform from, Transform to, Bounds src, Bounds dst)
    {
        if (to == null) return;
        var items = new List<Transform>();
        foreach (Transform c in from) if (!IsBody(c) && !(_fig != null && c == _fig.transform)) items.Add(c);
        Vector3 k = new Vector3(dst.size.x / Mathf.Max(1e-5f, src.size.x), dst.size.y / Mathf.Max(1e-5f, src.size.y), dst.size.z / Mathf.Max(1e-5f, src.size.z));
        foreach (var c in items)
        {
            _moved.Add(new Moved { t = c, parent = from, pos = c.localPosition, rot = c.localRotation, scale = c.localScale });
            Vector3 rel = c.localPosition - src.center;
            c.SetParent(to, false);
            c.localPosition = dst.center + Vector3.Scale(rel, k);
            c.localScale = Vector3.Scale(c.localScale, k);
        }
    }

    // ── Las cajas (en el marco de cada ancla) ──
    Bounds HeadBox(Transform neck)
    {
        foreach (Transform t in neck) if ((t.name == "Cabeza" || t.name == "Cabeza_humana") && t.GetComponent<Renderer>() != null) return new Bounds(t.localPosition, t.localScale);
        foreach (Transform t in neck) if (IsBody(t) && t.GetComponent<Renderer>() != null) return new Bounds(t.localPosition, t.localScale);
        return new Bounds(Vector3.zero, Vector3.one * 0.2f);
    }
    Bounds TorsoBox(Transform torso)
    {
        bool any = false; var b = new Bounds();
        foreach (Transform t in torso)
        {
            if (!IsBody(t) || t.name.StartsWith("Pata_") || t.name == "Cuello" || t.GetComponent<Renderer>() == null) continue;
            var c = new Bounds(t.localPosition, t.localScale);
            if (!any) { b = c; any = true; } else b.Encapsulate(c);
        }
        return any ? b : new Bounds(Vector3.zero, Vector3.one * 0.2f);
    }
    static Bounds BoneBox(MorphLibrary.Bone h) => h == null ? new Bounds(Vector3.zero, Vector3.one * 0.1f) : new Bounds(h.center, h.size);
    /// <summary>El pecho del erguido: el mesotórax y el protórax (que cuelga de él sin girar), en el marco del mesotórax.</summary>
    static Bounds ChestBox(MorphLibrary.Species m)
    {
        var b = BoneBox(m.Bone("mesotorax"));
        var pro = m.Bone("protorax");
        if (pro != null && pro.parent == "mesotorax") b.Encapsulate(new Bounds(pro.at + MorphLibrary.Rot(pro.rest) * pro.center, pro.size));
        return b;
    }
}
