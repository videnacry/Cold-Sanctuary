using UnityEngine;

/// <summary>
/// EL CUERPO QUE CAMBIA DE TALLA (PB-171 lote M6; la regla en <see cref="Talla"/>). Escala el ser entero (su cuerpo de cubos, su cápsula o
/// CharacterController y los anclajes de la cámara, que son hijos), con la animación del hechizo (<see cref="Talla.DuracionS"/>) y los
/// pies donde estaban.
///  · LA JUGADORA (hechizo <c>talla()</c>, <see cref="Cast"/>): crece ×<see cref="Talla.CrecerX"/> donde cabe y vuelve a su talla al
///    lanzarlo otra vez. No crece en el agua, en el aire ni bajo un techo más bajo que su nueva altura (un área humana); si crecida entra en
///    un sitio así, SU HECHIZO LA DEVUELVE SOLA a su tamaño («para entrar en el área humana»), como a los insectos.
///  · LOS INSECTOS GIGANTES (santuario 3, lote M10): <see cref="ShrinkToFit"/> los encoge a la talla que cabe por la puerta y bajo el techo
///    de su puesto; <see cref="Restore"/> los devuelve a la suya al salir.
/// Hay que aprenderlo (<see cref="Grimoire"/> «talla»): en CodeShip lo enseña la recepción del santuario 3.
/// </summary>
[DisallowMultipleComponent]
public class TallaBody : MonoBehaviour
{
    Vector3 _baseScale;
    float _baseHeight = -1f, _from = 1f, _to = 1f, _t0 = -1f, _readyAt, _checkAt;
    bool _auto;   // la crecida la decidió la jugadora (y la deshace el techo o el agua)

    /// <summary>El factor de talla ahora (1 = la suya).</summary>
    public float Factor { get; private set; } = 1f;
    /// <summary>El factor al que va (o en el que está).</summary>
    public float Target => _to;
    public bool Grown => _to > 1.01f;
    /// <summary>Su alto a su talla (m), medido de su cuerpo la primera vez.</summary>
    public float BaseHeight { get { if (_baseHeight < 0f) Measure(); return _baseHeight; } }

    public static TallaBody Of(GameObject go) => go.TryGetComponent(out TallaBody t) ? t : go.AddComponent<TallaBody>();

    void Awake() { _baseScale = transform.localScale; }

    void Measure()
    {
        bool any = false; Bounds b = default;
        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            if (!r.enabled || r is ParticleSystemRenderer || r.GetComponent<TextMesh>() != null) continue;
            if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
        }
        float h = any ? b.size.y / Mathf.Max(0.01f, Factor) : 0f;
        if (h < 0.2f && TryGetComponent(out CharacterController cc)) h = cc.height * transform.lossyScale.y / Mathf.Max(0.01f, Factor);
        _baseHeight = h >= 0.2f ? h : 1.75f;
    }

    /// <summary>Va a la talla <paramref name="factor"/> (veces la suya) con la animación del hechizo.</summary>
    public void SetFactor(float factor)
    {
        if (_baseHeight < 0f) Measure();
        _from = Factor; _to = Mathf.Max(0.05f, factor); _t0 = Time.time;
    }

    /// <summary>Va a medir <paramref name="height"/> metros de alto.</summary>
    public void SetHeight(float height) => SetFactor(height / Mathf.Max(0.01f, BaseHeight));

    /// <summary>Vuelve a su talla.</summary>
    public void Restore() { _auto = false; SetFactor(1f); }

    /// <summary>
    /// Un insecto gigante encoge para entrar en un área humana: la talla humana si cabe; si no, la que cabe por la puerta y bajo el techo
    /// (<see cref="Talla.ParaEntrar"/>). <paramref name="anchoPorMetro"/>: su ancho por metro de alto, erguido y sin antenas. Devuelve la
    /// talla (m).
    /// </summary>
    public static float ShrinkToFit(GameObject who, float anchoPorMetro, float puertaAncho, float puertaAlto, float salaAlto)
    {
        float h = Talla.ParaEntrar(anchoPorMetro, puertaAncho, puertaAlto, salaAlto);
        Of(who).SetHeight(h);
        return h;
    }

    /// <summary>
    /// LA JUGADORA LANZA LA TALLA: crece ×<see cref="Talla.CrecerX"/> donde cabe, o vuelve a la suya si ya estaba crecida. Devuelve lo que
    /// pasó, en palabras (el lanzador lo escribe).
    /// </summary>
    public string Cast()
    {
        if (Time.time < _readyAt) return $"La talla aún se está enfriando ({_readyAt - Time.time:0} s).";
        if (Grown) { Restore(); _readyAt = Time.time + Talla.EnfriamientoS; return $"«{name}» vuelve a su talla."; }
        string why = WhyNotGrow(BaseHeight * Talla.CrecerX);
        if (why != null) return $"«{name}» no puede crecer: {why}.";
        _auto = true; SetFactor(Talla.CrecerX); _readyAt = Time.time + Talla.EnfriamientoS;
        return $"«{name}» crece a la talla de los insectos medianos (×{Talla.CrecerX:0.#}, {BaseHeight * Talla.CrecerX:0.0} m).";
    }

    /// <summary>Por qué no puede tener aquí <paramref name="height"/> m de alto (null si puede): en el agua, en el aire, bajo un techo.</summary>
    string WhyNotGrow(float height)
    {
        if (TryGetComponent(out PlayerController pc) && pc.IsSwimming) return "en el agua no";
        if (TryGetComponent(out CharacterController cc) && cc.enabled && !cc.isGrounded) return "en el aire no";
        if (Headroom(height) < height) return "hay un techo más bajo (un área humana)";
        return null;
    }

    /// <summary>Cuánto alto libre hay sobre sus pies (m), hasta <paramref name="need"/> + 0,2 (un techo, una rama, un piso).</summary>
    float Headroom(float need)
    {
        Vector3 feet = transform.position;
        if (TryGetComponent(out CharacterController cc)) feet = transform.TransformPoint(cc.center) - Vector3.up * cc.height * 0.5f * transform.lossyScale.y;
        Vector3 from = feet + Vector3.up * 0.3f;
        float best = need + Talla.HolguraTecho;
        foreach (RaycastHit h in Physics.RaycastAll(from, Vector3.up, best, ~0, QueryTriggerInteraction.Ignore))
            if (!h.transform.IsChildOf(transform) && h.distance + 0.3f < best) best = h.distance + 0.3f;
        return best - Talla.HolguraTecho;
    }

    void Update()
    {
        if (_t0 >= 0f)
        {
            float k = Mathf.Clamp01((Time.time - _t0) / Talla.DuracionS);
            float f = Mathf.Lerp(_from, _to, k * k * (3f - 2f * k));
            Apply(f);
            if (k >= 1f) _t0 = -1f;
        }
        // Crecida por la jugadora: si entra bajo un techo bajo o en el agua, el hechizo la devuelve sola (cada cuarto de segundo).
        if (_auto && Grown && Time.time >= _checkAt)
        {
            _checkAt = Time.time + 0.25f;
            if (WhyNotGrow(BaseHeight * _to) is string why && why != "en el aire no")
            {
                Restore();
                Debug.Log($"[Talla] «{name}» vuelve a su talla para entrar en el área humana ({why}).");
                StorySubtitle.Show("Talla", "Vuelves a tu talla para entrar en el área humana.", 3f);
            }
        }
    }

    // La escala con los PIES donde estaban (el pivote de un humanoide está en los pies o en el centro de la cápsula).
    void Apply(float f)
    {
        Vector3 feetBefore = Feet();
        Factor = f;
        bool hadCc = TryGetComponent(out CharacterController cc) && cc.enabled;
        if (hadCc) cc.enabled = false;
        transform.localScale = _baseScale * f;
        transform.position += feetBefore - Feet();
        if (hadCc) cc.enabled = true;
    }

    Vector3 Feet()
    {
        if (TryGetComponent(out CharacterController cc)) return transform.TransformPoint(cc.center - Vector3.up * cc.height * 0.5f);
        if (TryGetComponent(out CapsuleCollider cap)) return transform.TransformPoint(cap.center - Vector3.up * cap.height * 0.5f);
        return transform.position;
    }
}
