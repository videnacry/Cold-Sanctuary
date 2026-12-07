using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// LA ESCENA DE UNA CONDUCTA (lote M7; `EscenaConducta` de CodeShip `morfologia-escena.ts`): todo el REPARTO de una
/// conducta de MorphBehaviours (la madre y sus crías, la presa, el nido, el huevo…), su MEDIO (suelo de tierra, nieve,
/// hielo, roca, flores, panal u hojarasca; el agua con su superficie; el techo de hielo) y la secuencia, que se repite.
/// El protagonista mide `unit` metros (2 m en la galería); los demás, en largos suyos, con las escalas reales. Lo que está
/// en el suelo se asienta (lo más bajo toca el suelo: la osa tumbada, el oso erguido). Las formas simples (huevo, nido,
/// guarida, ola, flor, pez…) son cubos al estilo del juego, con su animación: latir, abrirse, retorcerse, ondear, nadar.
/// Todo OPACO: el agua se marca con un fondo azul y el borde de su superficie, no con un volumen translúcido.
/// </summary>
public class MorphBehaviourStage : MonoBehaviour
{
    public float unit = 2f;
    public float time;
    public bool running = true;

    MorphBehaviours.Behaviour _c;
    MorphLibrary.Species _base;
    readonly List<Member> _cast = new List<Member>();
    Bounds _box;

    class Member { public MorphBehaviours.Actor a; public Transform node; public MorphFigure fig; public Transform shape; public float size; }

    public MorphBehaviours.Behaviour Behaviour => _c;
    /// <summary>La caja por donde pasa la escena (para encuadrar la cámara), en coordenadas locales.</summary>
    public Bounds Box => _box;
    public string Moment { get; private set; }

    /// <summary>Crea la escena de la conducta `id` de la especie.</summary>
    public static MorphBehaviourStage Create(string species, string id, Transform parent, float unit = 2f)
    {
        var c = MorphBehaviours.Get(species, id);
        if (c == null) { Debug.LogWarning($"[Morfologia] conducta desconocida: {species}/{id}"); return null; }
        var go = new GameObject($"Conducta_{species}_{id}");
        if (parent) go.transform.SetParent(parent, false);
        var s = go.AddComponent<MorphBehaviourStage>();
        s.unit = unit;
        s.Build(c);
        return s;
    }

    void Build(MorphBehaviours.Behaviour c)
    {
        _c = c; _base = MorphLibrary.Get(c.species);
        float u = unit;
        bool anyBox = false;
        foreach (var a in c.cast)
        {
            var node = new GameObject(a.id).transform;
            node.SetParent(transform, false);
            var mb = new Member { a = a, node = node };
            Vector3 tam;
            if (a.shape != null)
            {
                mb.size = a.hasSize ? a.size : 1f;
                var holder = new GameObject("forma_" + a.shape).transform;
                holder.SetParent(node, false);
                holder.localScale = Vector3.one * mb.size * u;
                mb.shape = MorphShapes.Build(a.shape, a.hasColor ? a.color : (Color?)null, holder);
                tam = Vector3.one * mb.size * u;
            }
            else
            {
                var m = MorphLibrary.Get(a.species ?? c.species) ?? _base;
                mb.size = a.hasSize ? a.size : (a.species != null && a.species != c.species && _base != null ? m.Length / _base.Length : 1f);
                mb.fig = MorphFigure.Create(m.id, node, mb.size * u);
                mb.fig.animate = false;
                mb.fig.Apply(MorphGestures.Pose(m, "calma", 0f));
                Bounds fb = mb.fig.WorldBounds();
                tam = fb.size;
            }
            float radius = Mathf.Max(tam.x, tam.z) * 0.5f;
            foreach (var p in a.steps)
            {
                if (!p.hasAt) continue;
                float k = p.hasScale ? p.scale : 1f;
                var lo = new Vector3(p.at.x * u - radius * k, p.at.y * u, p.at.z * u - radius * k);
                var hi = new Vector3(p.at.x * u + radius * k, p.at.y * u + tam.y * k, p.at.z * u + radius * k);
                if (!anyBox) { _box = new Bounds(lo, Vector3.zero); anyBox = true; }
                _box.Encapsulate(lo); _box.Encapsulate(hi);
            }
            _cast.Add(mb);
        }
        if (!anyBox) _box = new Bounds(new Vector3(0f, u * 0.5f, 0f), new Vector3(2f * u, u, 2f * u));
        MorphShapes.Medium(c, _box, u, transform);
        Tick(0f);
    }

    /// <summary>Lo que no se asienta en el suelo: vuela, nada, salta, planea, se cierne o se abalanza en arco.</summary>
    static readonly HashSet<string> Air = new HashSet<string> { "volar", "nadar", "saltar", "planear", "cernirse", "abalanzarse" };

    /// <summary>Pone a cada uno en su instante t (s) y devuelve el rótulo del momento.</summary>
    public string Tick(float t)
    {
        float u = unit;
        foreach (var x in _cast)
        {
            var e = MorphBehaviours.StateOf(x.a, t, _c.duration);
            x.node.gameObject.SetActive(e.visible);
            if (!e.visible) continue;
            x.node.localPosition = e.at * u;
            // three.js «YXZ»: primero el rumbo, luego el cabeceo y el balanceo.
            x.node.localRotation = Quaternion.AngleAxis(e.heading * Mathf.Rad2Deg, Vector3.up) * Quaternion.AngleAxis(e.pitch * Mathf.Rad2Deg, Vector3.right) * Quaternion.AngleAxis(e.roll * Mathf.Rad2Deg, Vector3.forward);
            x.node.localScale = Vector3.one * e.scale;
            if (x.shape != null) MorphShapes.Animate(x.shape, x.a.shape, e);
            else if (x.fig != null)
            {
                // Lo que tiene principio (saltar) cuenta desde que empezó; lo que se repite (andar, nadar), con el reloj.
                x.fig.PlayAction(e.action, e.action == "saltar" ? e.since : t);
                if (Mathf.Abs(e.at.y) < 0.03f && !Air.Contains(e.action))
                {
                    float ground = transform.position.y + e.at.y * u;
                    var p = x.node.position; p.y += ground - x.fig.WorldBounds().min.y; x.node.position = p;
                }
            }
        }
        Moment = MorphBehaviours.MomentAt(_c, t);
        return Moment;
    }

    void Update()
    {
        if (!running || _c == null) return;
        time += Time.deltaTime;
        Tick(time);
    }
}
