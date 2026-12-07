using UnityEngine;

/// <summary>
/// EL CUERPO QUE CAMBIA DE TALLA (PB-171 lote M6; la regla en <see cref="Talla"/>). Escala el ser entero (su cuerpo de cubos, su cápsula o
/// CharacterController y los anclajes de la cámara, que son hijos), con la animación del hechizo (<see cref="Talla.DuracionS"/>) y los
/// pies donde estaban.
///  · LA JUGADORA (hechizo <c>talla()</c>, <see cref="Cast"/>): crece ×<see cref="Talla.CrecerX"/> donde cabe y vuelve a su talla al
///    lanzarlo otra vez. No crece en el agua, en el aire ni bajo un techo más bajo que su nueva altura (un área humana); si crecida entra en
///    un sitio así, SU HECHIZO LA DEVUELVE SOLA a su tamaño («para entrar en el área humana»), como a los insectos.
///  · Cuesta un cuarto de la energía (CodeShip: 0,25 de la reserva; aquí de <see cref="CharacterLevel"/>, como <c>SpellBase.PayEnergy</c>).
///  · Con el cuerpo de insecto del microcosmos (<see cref="InsectForm"/>, que ya encoge por componentes) no se lanza: un solo cambio de
///    talla a la vez. Los insectos gigantes del santuario 3 (lote M10) usarán la regla <see cref="Talla.ParaEntrar"/> con UNO de los dos
///    (este o <see cref="InsectForm"/>), no un tercero.
/// Cambia los CHOQUES con la talla (CodeShip no: allí «su paso y sus choques siguen siendo los suyos»), así que antes de crecer comprueba
/// que la cápsula nueva cabe sin tocar nada (<see cref="Physics.CheckCapsule(Vector3, Vector3, float, int, QueryTriggerInteraction)"/>).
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
    public bool Grown => _to > 1.01f;
    /// <summary>Su alto a su talla (m), medido de su cuerpo la primera vez.</summary>
    public float BaseHeight { get { if (_baseHeight < 0f) Measure(); return _baseHeight; } }

    public static TallaBody Of(GameObject go) => go.TryGetComponent(out TallaBody t) ? t : go.AddComponent<TallaBody>();
    /// <summary>Lo que cuesta de la energía (fracción de la máxima; CodeShip TALLA.coste).</summary>
    public const float CosteEnergia = 0.25f;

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
        // La base se toma de la escala de AHORA (LifeStage y StatPhysique también escriben localScale): si creció de etapa o de grosor
        // mientras estaba crecida, volver la deja en la suya de ahora, no en la de antes.
        if (_t0 < 0f) _baseScale = transform.localScale / Mathf.Max(0.01f, Factor);
        if (_baseHeight < 0f) Measure();
        _from = Factor; _to = Mathf.Max(0.05f, factor); _t0 = Time.time;
    }

    /// <summary>Vuelve a su talla.</summary>
    public void Restore() { _auto = false; SetFactor(1f); }

    /// <summary>
    /// LA JUGADORA LANZA LA TALLA: crece ×<see cref="Talla.CrecerX"/> donde cabe, o vuelve a la suya si ya estaba crecida. Devuelve lo que
    /// pasó, en palabras (el lanzador lo escribe).
    /// </summary>
    public string Cast()
    {
        if (Time.time < _readyAt) return $"La talla aún se está enfriando ({_readyAt - Time.time:0} s).";
        if (Grown) { Restore(); _readyAt = Time.time + Talla.EnfriamientoS; return $"«{name}» vuelve a su talla."; }
        if (TryGetComponent(out InsectForm _)) return $"«{name}» ya tiene el cuerpo de insecto encogido: la talla no se lanza con él.";
        string why = WhyNotGrow(BaseHeight * Talla.CrecerX) ?? WhyNotWide(Talla.CrecerX);
        if (why != null) return $"«{name}» no puede crecer: {why}.";
        if (TryGetComponent(out CharacterLevel cl) && !cl.SpendEnergy(cl.MaxEnergy * CosteEnergia)) return $"«{name}» no tiene energía para la talla.";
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

    /// <summary>¿Cabe a lo ancho? La cápsula a la talla <paramref name="factor"/> (de pie donde está) no puede tocar paredes ni muebles.</summary>
    string WhyNotWide(float factor)
    {
        if (!TryGetComponent(out CharacterController cc)) return null;
        float k = factor / Mathf.Max(0.01f, Factor), s = transform.lossyScale.y;
        float r = cc.radius * s * k, h = Mathf.Max(cc.height * s * k, 2f * r);
        Vector3 feet = transform.TransformPoint(cc.center) - Vector3.up * cc.height * 0.5f * s + Vector3.up * 0.05f;
        Vector3 a = feet + Vector3.up * r, b = feet + Vector3.up * (h - r);
        foreach (Collider c in Physics.OverlapCapsule(a, b, r, ~0, QueryTriggerInteraction.Ignore))
            if (!c.transform.IsChildOf(transform) && c.transform != transform) return "no cabe a lo ancho (una pared o un mueble al lado)";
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
