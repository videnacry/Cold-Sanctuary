using UnityEngine;

/// <summary>
/// EL GLOBO DE AGUA DEL SANTUARIO 1 (PB-170 fase F5 · PB-171 lote M12; docs/areas/rediseno-pisos-arboles.md; portado de CodeShip
/// <c>sanctuary-one/data/globo.ts</c>, 85f426f). Una masa de agua que sale del mar por una BOQUILLA (pie de 24 m de radio que se estrecha
/// hasta 10 m a 40 m de alto) y se abre en una ESFERA de ~140 m de radio, más alta que cualquier edificio-árbol. PIXELADA, como en
/// CodeShip: capas de <see cref="LayerHeight"/> m hechas de celdas de <see cref="Cell"/> m; cada capa es un <see cref="WaterZone"/> (un
/// solo trigger convexo por capa, nunca un sólido por celda) enlazado con la de encima (<see cref="WaterZone.above"/>), así se nada de la
/// boquilla a la cima sin frenar en cada capa (CodeShip #107). La piel se dibuja con UNA malla (las caras entre agua y aire).
/// Aquí vive la forma (la comparten el constructor <c>SampleSceneBuilder.Globo.cs</c>, este componente y la prueba <c>GloboAguaTest</c>),
/// la LUZ POR PROFUNDIDAD (la niebla bajo el agua se oscurece con la distancia a la piel más cercana: CodeShip <c>globeDepth</c>) y la
/// CORREA de sus habitantes (ballenas arriba, focas abajo, focas y morsas en la boquilla: si su conducta los saca del globo, vuelven dentro).
/// Sin búsquedas por frame (W13): todo va con temporizador y con lo que el constructor dejó asignado.
/// </summary>
public class WaterGlobe : MonoBehaviour
{
    /// <summary>Celda y capa de CodeShip (GLOBE_CELL, GLOBE_LAYER), m.</summary>
    public const float Cell = 8f, LayerHeight = 8f;

    [Header("Forma (la pone el constructor)")]
    [Tooltip("Centro de la esfera (su vientre), en el mundo")] public Vector3 belly;
    [Tooltip("Radio de la esfera (m)")] public float radius = 140f;
    [Tooltip("Cara de abajo de la primera capa: bajo la superficie del mar, para que el agua del globo y la del mar se toquen")] public float baseY = SeaRule.Surface - 4f;
    [Tooltip("Radio del pie de la boquilla al nivel del mar (m)")] public float footRadius = 24f;
    [Tooltip("Radio de la boquilla en lo más estrecho (m)")] public float neckRadius = 10f;
    [Tooltip("Altura a la que la boquilla llega a lo más estrecho (m)")] public float neckTopY = 40f;
    [Tooltip("Las capas, de abajo arriba (cada una, un WaterZone con su trigger convexo)")] public WaterZone[] layers = new WaterZone[0];
    [Tooltip("La salida de la boquilla al mar, bajo la superficie")] public Transform nozzleExit;
    [Tooltip("La guarida del pulpo, en el fondo bajo el globo")] public Transform den;
    [Tooltip("Donde cuelga el huevo del pulpo (el vientre)")] public Transform egg;

    [Header("Vida")]
    [Tooltip("Los que viven dentro (animales y bancos): si salen, vuelven")] public Transform[] residents = new Transform[0];

    [Header("Luz por profundidad")]
    public Color shallowFog = new Color(0.10f, 0.36f, 0.55f), deepFog = new Color(0.01f, 0.05f, 0.12f);
    public float shallowDensity = 0.02f, deepDensity = 0.06f;

    public static WaterGlobe Instance { get; private set; }
    float _lightAt, _leashAt;

    void OnEnable() { Instance = this; }
    void OnDisable() { if (Instance == this) Instance = null; }

    // ── LA FORMA ──────────────────────────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Radio del globo a la altura <paramref name="y"/>: el pie y la boquilla (suavizados con coseno, como el perfil de CodeShip) y,
    /// desde ahí, la sección de la esfera; sobre el vientre, solo la esfera.</summary>
    public static float RadiusAt(float y, float bellyY, float R, float footR, float neckR, float neckTop)
    {
        float neck;
        if (y <= SeaRule.Surface) neck = footR;
        else if (y >= neckTop) neck = neckR;
        else
        {
            float t = (y - SeaRule.Surface) / (neckTop - SeaRule.Surface);
            neck = footR + (neckR - footR) * (0.5f - 0.5f * Mathf.Cos(Mathf.PI * t));
        }
        float dy = y - bellyY, r2 = R * R - dy * dy;
        float sphere = r2 > 0f ? Mathf.Sqrt(r2) : 0f;
        return y > bellyY ? sphere : Mathf.Max(neck, sphere);
    }

    public float RadiusAt(float y) => RadiusAt(y, belly.y, radius, footRadius, neckRadius, neckTopY);

    /// <summary>Cuántas capas tiene un globo así: hasta que la sección queda por debajo de media celda sobre el vientre.</summary>
    public static int LayerCountFor(float baseY, float bellyY, float R, float footR, float neckR, float neckTop)
    {
        int k = 0;
        for (; k < 128; k++)
        {
            float ym = baseY + (k + 0.5f) * LayerHeight;
            if (ym > bellyY && RadiusAt(ym, bellyY, R, footR, neckR, neckTop) < Cell * 0.5f) break;
        }
        return k;
    }

    /// <summary>¿La celda (i, j) del plano (centrada en el eje) es agua en una capa de radio <paramref name="r"/>? (la del eje, siempre)</summary>
    public static bool CellIn(int i, int j, float r) => (i == 0 && j == 0) || new Vector2(i * Cell, j * Cell).magnitude <= r;

    /// <summary>Radio del trigger (prisma de 24 lados) de una capa de radio <paramref name="r"/>: envuelve hasta la esquina más lejana de sus celdas
    /// (media diagonal) aun en el centro de cada lado del prisma. Lo que es agua dentro de él lo dice <see cref="Contains"/>, por celdas.</summary>
    public static float ZoneRadius(float r) => (r + Cell * 0.71f) / Mathf.Cos(Mathf.PI / 24f);

    public int LayerCount => layers != null && layers.Length > 0 ? layers.Length : LayerCountFor(baseY, belly.y, radius, footRadius, neckRadius, neckTopY);
    public float LayerY0(int k) => baseY + k * LayerHeight;
    public float TopY => LayerY0(LayerCount);
    /// <summary>Ancho por la barriga (m): el del <see cref="GiantOctopusDirector.globeAcross"/>.</summary>
    public float Across => 2f * radius;

    /// <summary>Capa a la altura y (−1: fuera).</summary>
    public int LayerAt(float y) { int k = Mathf.FloorToInt((y - baseY) / LayerHeight); return k >= 0 && k < LayerCount ? k : -1; }

    float LayerRadius(int k) => RadiusAt(LayerY0(k) + LayerHeight * 0.5f);

    /// <summary>¿El punto está dentro del agua del globo (boquilla incluida)? Por CELDAS, las mismas que dibuja la piel (<see cref="CellIn"/>):
    /// el trigger de cada capa es un prisma que las envuelve y en el cuello casi dobla el agua dibujada (revisión del PR #353).</summary>
    public bool Contains(Vector3 p)
    {
        int k = LayerAt(p.y);
        return k >= 0 && CellAt(p, LayerRadius(k));
    }

    /// <summary>¿La celda del plano bajo <paramref name="p"/> es agua en una capa de radio <paramref name="r"/>?</summary>
    bool CellAt(Vector3 p, float r) => CellIn(Mathf.RoundToInt((p.x - belly.x) / Cell), Mathf.RoundToInt((p.z - belly.z) / Cell), r);

    float Horizontal(Vector3 p) => new Vector2(p.x - belly.x, p.z - belly.z).magnitude;

    /// <summary>Lo alto del agua sobre (x, z): la cara de arriba de la capa más alta que lo cubre (−∞ si ninguna).</summary>
    public float TopAt(Vector3 p)
    {
        for (int k = LayerCount - 1; k >= 0; k--) if (CellAt(p, LayerRadius(k))) return LayerY0(k + 1);
        return float.NegativeInfinity;
    }

    /// <summary>Cuánto agua hay entre el punto y la piel más cercana (hasta arriba o hacia el lado: el cielo está alrededor), m. 0 fuera.</summary>
    public float DepthAt(Vector3 p)
    {
        if (!Contains(p)) return 0f;
        float side = LayerRadius(LayerAt(p.y)) + Cell * 0.5f - Horizontal(p);
        return Mathf.Max(0f, Mathf.Min(TopAt(p) - p.y, side));
    }

    /// <summary>El color de la niebla bajo el agua a esa profundidad: claro junto a la piel, oscuro en el centro (la luz viene de fuera).</summary>
    public Color FogColorAt(float depth) => Color.Lerp(shallowFog, deepFog, Mathf.Clamp01(depth / Mathf.Max(1f, radius * 0.8f)));
    public float FogDensityAt(float depth) => Mathf.Lerp(shallowDensity, deepDensity, Mathf.Clamp01(depth / Mathf.Max(1f, radius * 0.8f)));

    // ── EN JUEGO ──────────────────────────────────────────────────────────────────────────────────────────────────────────────

    void Update()
    {
        float now = Time.unscaledTime;
        if (now >= _lightAt) { _lightAt = now + 0.25f; DepthLight(); }
        if (now >= _leashAt) { _leashAt = now + 0.5f; Leash(); }
    }

    /// <summary>Con la cámara dentro y bajo el agua, la niebla según su profundidad. (Al salir la restaura <see cref="SwimBody"/>, que la tiñó al entrar.)</summary>
    void DepthLight()
    {
        Camera cam = Camera.main;
        if (cam == null) return;
        Vector3 c = cam.transform.position;
        if (!Contains(c) || !WaterZone.Underwater(c)) return;
        float d = DepthAt(c);
        RenderSettings.fogColor = FogColorAt(d);
        RenderSettings.fogDensity = FogDensityAt(d);
    }

    /// <summary>La correa: quien se ha salido (su conducta lo lleva a su nido, a cazar…) vuelve al punto de dentro más cercano.</summary>
    void Leash()
    {
        if (residents == null) return;
        foreach (Transform r in residents)
        {
            if (r == null || !r.gameObject.activeInHierarchy) continue;
            Vector3 p = r.position;
            if (Contains(p)) continue;
            Vector3 q = Inside(p);
            r.position = q;
            if (r.TryGetComponent(out Rigidbody rb) && !rb.isKinematic) { rb.position = q; rb.linearVelocity = Vector3.zero; }
        }
    }

    /// <summary>El punto de dentro más cercano a <paramref name="p"/>: el centro de una celda de agua de su capa (a media celda de la piel).</summary>
    public Vector3 Inside(Vector3 p)
    {
        float y = Mathf.Clamp(p.y, baseY + 1f, TopY - 2f);
        int k = Mathf.Max(0, LayerAt(y));
        float rr = Mathf.Max(0f, LayerRadius(k) - Cell * 0.71f);   // al redondear a la celda se avanza como mucho media diagonal: su centro queda dentro del radio
        Vector2 d = new Vector2(p.x - belly.x, p.z - belly.z);
        if (d.magnitude > rr) d = d.normalized * rr;
        d = new Vector2(Mathf.Round(d.x / Cell), Mathf.Round(d.y / Cell)) * Cell;
        return new Vector3(belly.x + d.x, y, belly.z + d.y);
    }
}
