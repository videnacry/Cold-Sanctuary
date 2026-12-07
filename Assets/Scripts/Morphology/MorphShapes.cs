using UnityEngine;

/// <summary>
/// LAS FORMAS SIMPLES Y EL MEDIO de las conductas (lote M7; `formaMalla` y `medio` de CodeShip `morfologia-escena.ts`),
/// en CUBOS al estilo del juego: lo que no es una especie de la librería (huevo, nido de piedras, guarida de nieve en
/// corte, ola, flor, banco de peces, carroña, págalo en silueta…) mide 1 en su grupo y el actor lo lleva a su tamaño.
/// Colores por defecto de CodeShip. Animaciones: latir (late), abrir (eclosiona: la cáscara se abre y se va), retorcerse,
/// ondear y nadar. Todo opaco (materiales de CubeCreature.Mat) y sin colliders.
/// </summary>
public static class MorphShapes
{
    static Color H(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f);
    static float Rnd(int i) { float s = Mathf.Sin(i * 12.9898f) * 43758.5453f; return s - Mathf.Floor(s); }

    static Transform C(Transform p, Vector3 at, Vector3 size, Color c, string name = "c")
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name;
        var col = g.GetComponent<Collider>();
        if (Application.isPlaying) Object.Destroy(col); else Object.DestroyImmediate(col);
        g.transform.SetParent(p, false);
        g.transform.localPosition = at;
        g.transform.localScale = size;
        g.GetComponent<Renderer>().sharedMaterial = CubeCreature.Mat(c);
        return g.transform;
    }
    static Transform C(Transform p, float x, float y, float z, float sx, float sy, float sz, Color c, string name = "c") => C(p, new Vector3(x, y, z), new Vector3(sx, sy, sz), c, name);

    /// <summary>La forma, colgada de `parent` (que la lleva a su tamaño). Devuelve su raíz.</summary>
    public static Transform Build(string f, Color? color, Transform parent)
    {
        var g = new GameObject(f).transform;
        g.SetParent(parent, false);
        Color K(int hex) => color ?? H(hex);
        switch (f)
        {
            case "huevo": C(g, 0, 0.5f, 0, 0.7f, 1f, 0.7f, K(0xf4f0e4), "cascara"); break;
            case "huevos":
                for (int i = 0; i < 7; i++) { float a = i / 7f * Mathf.PI * 2f; C(g, 0.3f * Mathf.Cos(a), 0.2f, 0.3f * Mathf.Sin(a), 0.25f, 0.4f, 0.25f, K(0xf4f0e4), "cascara"); }
                break;
            case "racimo-huevos":
                for (int k = 0; k < 3; k++) for (int j = 0; j < 4; j++) C(g, (k - 1) * 0.18f, 0.1f + j * 0.18f, 0, 0.14f, 0.16f, 0.14f, K(0xf2eed8), "cascara");
                break;
            case "huevo-tallo": C(g, 0, 0.45f, 0, 0.03f, 0.9f, 0.03f, H(0xf0f0e8)); C(g, 0, 0.95f, 0, 0.12f, 0.2f, 0.12f, K(0x9acf7a), "cascara"); break;
            case "ooteca": C(g, 0, 0.3f, 0, 0.36f, 0.5f, 0.9f, K(0xb08a5a)); for (int i = 0; i < 5; i++) C(g, 0, 0.56f, -0.35f + i * 0.17f, 0.3f, 0.04f, 0.05f, H(0x8a6a40)); break;
            case "capsula-huevos": C(g, 0, 0.3f, 0, 0.25f, 0.8f, 0.25f, K(0x9a7a50)); C(g, 0, 0.72f, 0.1f, 0.24f, 0.12f, 0.24f, H(0xe8e0c8)); break;
            case "nido-piedras":
            case "nieve":
            {
                bool snow = f == "nieve";
                for (int i = 0; i < 14; i++) { float a = i / 14f * Mathf.PI * 2f, s = 0.14f + 0.08f * Rnd(i); C(g, 0.42f * Mathf.Cos(a), s / 2f, 0.42f * Mathf.Sin(a), s, s * 0.8f, s, K(snow ? 0xf8fafc : 0x8a8680)); }
                break;
            }
            case "nido-papel": C(g, 0, 0.5f, 0, 0.8f, 0.9f, 0.8f, K(0xb89a70)); for (int i = 0; i < 4; i++) C(g, 0, 0.2f + i * 0.2f, 0, 0.84f, 0.04f, 0.84f, H(0x9a7c58)); break;
            case "celda":
            case "panal":
            {
                int n = f == "celda" ? 1 : 7;
                for (int i = 0; i < n; i++)
                {
                    float a = (i - 1) / 6f * Mathf.PI * 2f, r = i == 0 ? 0f : 0.95f;
                    var cell = new GameObject("celda").transform; cell.SetParent(g, false); cell.localPosition = new Vector3(r * Mathf.Cos(a), 0, r * Mathf.Sin(a));
                    // Las paredes de la celda (abierta arriba para ver la larva) y el fondo.
                    for (int w = 0; w < 6; w++) { float b = w / 6f * Mathf.PI * 2f; var wall = C(cell, 0.43f * Mathf.Cos(b), 0.5f, 0.43f * Mathf.Sin(b), 0.05f, 1f, 0.5f, K(0xe8c050)); wall.localRotation = Quaternion.Euler(0, -b * Mathf.Rad2Deg, 0); }
                    C(cell, 0, 0.01f, 0, 0.86f, 0.02f, 0.86f, H(0xc89a30));
                }
                break;
            }
            case "vasija-miel": C(g, 0, 0.35f, 0, 0.8f, 0.7f, 0.8f, K(0xd8b050)); C(g, 0, 0.71f, 0, 0.72f, 0.04f, 0.72f, H(0xe8a020)); break;
            case "guarida-nieve":
                // En corte: el suelo, la pared del fondo y media cúpula, para ver dentro.
                C(g, 0, 0.005f, 0, 0.95f, 0.01f, 0.95f, H(0xb8c8d6));
                C(g, 0, 0.35f, -0.48f, 1f, 0.7f, 0.06f, K(0xf4f7fa));
                C(g, -0.48f, 0.35f, 0, 0.06f, 0.7f, 1f, K(0xf4f7fa));
                C(g, -0.2f, 0.68f, -0.2f, 0.6f, 0.06f, 0.6f, K(0xf4f7fa));
                break;
            case "cueva": C(g, 0, 0.35f, -0.3f, 1.2f, 0.7f, 0.5f, K(0x6e6a64)); C(g, 0, 0.25f, -0.04f, 0.5f, 0.45f, 0.04f, H(0x55524c)); C(g, -0.5f, 0.3f, 0.1f, 0.3f, 0.6f, 0.4f, K(0x6e6a64)); C(g, 0.5f, 0.3f, 0.1f, 0.3f, 0.6f, 0.4f, K(0x6e6a64)); break;
            case "agujero-hielo":
                C(g, 0, 0.004f, 0, 1f, 0.008f, 1f, H(0x123040));
                for (int i = 0; i < 10; i++) { float a = i / 10f * Mathf.PI * 2f; var b = C(g, 0.55f * Mathf.Cos(a), 0.03f, 0.55f * Mathf.Sin(a), 0.18f, 0.06f, 0.25f, H(0xf4f8fb)); b.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0); }
                break;
            case "tempano": C(g, 0, 0, 0, 1f, 0.12f, 0.75f, K(0xf0f5f8)); C(g, 0.1f, -0.09f, 0.05f, 0.9f, 0.06f, 0.65f, H(0xc8dce8)); break;
            case "ola": C(g, 0, 0.12f, 0, 1.6f, 0.25f, 0.3f, K(0x9fd0e8), "ola"); C(g, 0, 0.26f, 0.05f, 1.6f, 0.04f, 0.12f, Color.white, "ola"); break;
            case "flor":
                C(g, 0, 0.42f, 0, 0.04f, 0.84f, 0.04f, H(0x4a8a3a)); C(g, 0.08f, 0.3f, 0, 0.18f, 0.02f, 0.08f, H(0x5a9a4a));
                for (int i = 0; i < 6; i++) { float a = i / 6f * Mathf.PI * 2f; C(g, 0.12f * Mathf.Cos(a), 0.86f, 0.12f * Mathf.Sin(a), 0.14f, 0.02f, 0.14f, K(0xf2d24a)); }
                C(g, 0, 0.88f, 0, 0.11f, 0.06f, 0.11f, H(0xe0901a));
                break;
            case "planta":
            case "hierba":
                C(g, 0, 0.45f, 0, 0.05f, 0.9f, 0.05f, K(0x5a9a4a));
                for (int i = 0; i < 6; i++) C(g, (i % 2 == 1 ? 1 : -1) * 0.1f, 0.25f + i * 0.12f, 0, 0.2f, 0.02f, 0.09f, H(0x6aaa50), "hoja");
                break;
            case "fruta": C(g, 0, 0.45f, 0, 1f, 0.9f, 1f, K(0xd8642a)); break;
            case "pulgones": for (int i = 0; i < 9; i++) C(g, (Rnd(i) - 0.5f) * 0.8f, 0.05f, (Rnd(i + 9) - 0.5f) * 0.8f, 0.1f, 0.08f, 0.14f, K(0x8ac25a)); break;
            case "pez":
            case "banco-peces":
            {
                int n = f == "pez" ? 1 : 9; float s = n == 1 ? 1f : 0.33f;
                for (int i = 0; i < n; i++)
                {
                    var pz = new GameObject("pez").transform; pz.SetParent(g, false);
                    pz.localPosition = n == 1 ? new Vector3(0, 0.15f, 0) : new Vector3((Rnd(i) - 0.5f) * 0.9f, 0.1f + Rnd(i + 3) * 0.6f, (Rnd(i + 7) - 0.5f) * 0.9f);
                    C(pz, 0, 0, 0, 0.12f * s, 0.25f * s, 0.8f * s, K(0x8a9aaa));
                    C(pz, 0, 0, -0.5f * s, 0.03f * s, 0.3f * s, 0.2f * s, K(0x8a9aaa), "cola");
                    C(pz, 0.06f * s, 0.05f * s, 0.3f * s, 0.04f * s, 0.06f * s, 0.06f * s, H(0x101010));
                }
                break;
            }
            case "kril": for (int i = 0; i < 30; i++) C(g, (Rnd(i) - 0.5f) * 1f, Rnd(i + 30) * 0.8f, (Rnd(i + 60) - 0.5f) * 1f, 0.03f, 0.02f, 0.06f, K(0xe8703a)); break;
            case "barro": C(g, 0, 0.3f, 0, 1f, 0.6f, 1f, K(0x8a7a5a)); break;
            case "burbujas":
            case "tinta":
            case "aceite":
            {
                Color bc = f == "burbujas" ? H(0xd8eef8) : f == "tinta" ? H(0x14121a) : H(0xd8b048);
                for (int i = 0; i < 12; i++) { float s = 0.08f + 0.12f * Rnd(i); C(g, (Rnd(i + 1) - 0.5f) * 0.7f, Rnd(i + 2) * 0.9f, (Rnd(i + 3) - 0.5f) * 0.7f, s, s, s, color ?? bc, "gota"); }
                break;
            }
            case "cangrejo":
                C(g, 0, 0.18f, 0, 0.6f, 0.2f, 0.45f, K(0xc8562a));
                for (int s = -1; s <= 1; s += 2) { C(g, s * 0.25f, 0.2f, 0.32f, 0.16f, 0.1f, 0.2f, H(0xa8401a)); C(g, s * 0.08f, 0.3f, 0.2f, 0.05f, 0.05f, 0.05f, H(0x101010)); for (int j = 0; j < 3; j++) C(g, s * 0.38f, 0.08f, -0.12f + j * 0.12f, 0.2f, 0.03f, 0.03f, K(0xc8562a)); }
                break;
            case "carrona": C(g, 0, 0.15f, 0, 0.35f, 0.3f, 0.8f, K(0x7a6a5a)); C(g, 0, 0.2f, 0.42f, 0.22f, 0.2f, 0.2f, K(0x7a6a5a)); C(g, 0, 0.05f, -0.55f, 0.03f, 0.03f, 0.45f, H(0xc89a90)); break;
            case "estiercol": C(g, 0, 0.1f, 0, 0.9f, 0.2f, 0.8f, K(0x4a3a22)); C(g, 0.05f, 0.24f, -0.05f, 0.7f, 0.12f, 0.6f, H(0x5a4628)); break;
            case "larva":
            case "oruga":
                for (int i = 0; i < 9; i++) { float k = i / 8f, r = 0.2f * (0.75f + 0.35f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.2f))); C(g, 0, r / 2f, -0.5f + k, r, r, 0.17f, i == 8 ? H(0x3a2a1a) : K(f == "oruga" ? 0x3a3a3a : 0xf0e8d0), "seg"); }
                break;
            case "pupa":
            case "crisalida": C(g, 0, 0.2f, 0, 0.36f, 0.32f, 0.75f, K(f == "pupa" ? 0xb08a5a : 0x8a9a6a)); for (int i = 0; i < 5; i++) C(g, 0, 0.2f, -0.3f + i * 0.13f, 0.38f, 0.34f, 0.02f, H(0x8a6a40)); break;
            case "ninfa":
            case "exuvia":
            {
                Color nc = K(f == "exuvia" ? 0xc8b48a : 0x6a7a4a);
                C(g, 0, 0.12f, 0.3f, 0.22f, 0.18f, 0.22f, nc); C(g, 0, 0.12f, 0.05f, 0.3f, 0.2f, 0.3f, nc); C(g, 0, 0.1f, -0.3f, 0.26f, 0.16f, 0.45f, nc);
                for (int s = -1; s <= 1; s += 2) for (int j = 0; j < 3; j++) C(g, s * 0.25f, 0.05f, 0.15f - j * 0.12f, 0.25f, 0.02f, 0.03f, nc);
                break;
            }
            case "pagalo":
                C(g, 0, 0.3f, 0, 0.25f, 0.25f, 0.6f, K(0x6a5642)); C(g, 0, 0.42f, 0.34f, 0.18f, 0.18f, 0.18f, H(0x4a3a2c)); C(g, 0, 0.4f, 0.46f, 0.05f, 0.05f, 0.12f, H(0x18181a));
                for (int s = -1; s <= 1; s += 2) C(g, s * 0.55f, 0.36f, 0, 0.9f, 0.03f, 0.3f, H(0x4a3a2c), "ala");
                break;
            case "morena": for (int i = 0; i < 8; i++) C(g, 0.05f * Mathf.Sin(i), 0.06f, -0.45f + i * 0.13f, 0.08f, 0.1f, 0.14f, K(0x4a5a32), "seg"); break;
            case "risco": C(g, 0, 0.4f, 0, 1f, 0.8f, 0.9f, K(0x7a746c)); C(g, 0.25f, 0.85f, -0.1f, 0.5f, 0.2f, 0.5f, H(0x5e5952)); break;
            case "madriguera": C(g, 0, 0.12f, 0, 1f, 0.24f, 0.9f, K(0x7a6448)); C(g, 0, 0.1f, 0.42f, 0.3f, 0.16f, 0.06f, H(0x1a140e)); break;
            case "almiar": C(g, 0, 0.18f, 0, 0.7f, 0.36f, 0.6f, H(0xa8a050)); C(g, 0.1f, 0.3f, 0.1f, 0.4f, 0.2f, 0.3f, H(0x8a9a48)); C(g, 0, 0.5f, -0.25f, 0.9f, 0.12f, 0.5f, H(0x7a746c)); break;
            case "hueso": C(g, 0, 0.04f, 0, 0.08f, 0.08f, 0.8f, K(0xece4d0)); C(g, 0, 0.05f, 0.4f, 0.18f, 0.1f, 0.1f, K(0xece4d0)); C(g, 0, 0.05f, -0.4f, 0.18f, 0.1f, 0.1f, K(0xece4d0)); break;
            case "carcasa": C(g, 0, 0.15f, 0, 0.4f, 0.3f, 0.9f, K(0x8a7458)); C(g, 0.1f, 0.2f, 0, 0.2f, 0.26f, 0.5f, H(0x9a3a32)); for (int i = 0; i < 6; i++) C(g, 0.17f, 0.2f, -0.15f + i * 0.06f, 0.015f, 0.2f, 0.02f, H(0xe8dcc8)); break;
            case "nido-palos":
            case "nido-hierba":
                for (int i = 0; i < 16; i++) { float a = i / 16f * Mathf.PI * 2f; var b = C(g, 0.4f * Mathf.Cos(a), 0.06f + 0.04f * (i % 2), 0.4f * Mathf.Sin(a), 0.06f, 0.06f, 0.45f, K(f == "nido-palos" ? 0x6a5030 : 0xb0a060)); b.localRotation = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0); }
                break;
            case "piedra": C(g, 0, 0.35f, 0, 1f, 0.7f, 0.85f, K(0x8a8680)); break;
            case "almejas": C(g, 0, 0.01f, 0, 1.1f, 0.02f, 1.1f, H(0x5a5040)); for (int i = 0; i < 7; i++) C(g, (Rnd(i) - 0.5f) * 0.8f, 0.05f, (Rnd(i + 7) - 0.5f) * 0.8f, 0.16f, 0.06f, 0.12f, K(0xd8ccb4)); break;
            case "arbol": C(g, 0, 0.3f, 0, 0.06f, 0.6f, 0.06f, H(0x5a4030)); C(g, 0, 0.7f, 0, 0.45f, 0.3f, 0.45f, K(0x3a5a34)); C(g, 0, 0.92f, 0, 0.28f, 0.2f, 0.28f, K(0x3a5a34)); break;
            case "enjambre": for (int i = 0; i < 40; i++) C(g, (Rnd(i) - 0.5f) * 1f, 0.3f + Rnd(i + 40) * 0.6f, (Rnd(i + 80) - 0.5f) * 1f, 0.025f, 0.02f, 0.035f, K(0x2a2a24), "gota"); break;
            case "liquen": for (int i = 0; i < 8; i++) C(g, (Rnd(i) - 0.5f) * 0.8f, 0.02f, (Rnd(i + 8) - 0.5f) * 0.8f, 0.2f, 0.04f, 0.2f, K(0xc8c8a8)); break;
            default: C(g, 0, 0.5f, 0, 1f, 1f, 1f, color ?? Color.magenta); Debug.LogWarning($"[Morfologia] forma sin dibujo: {f}"); break;
        }
        return g;
    }

    /// <summary>La animación propia de la forma (como `animar` de cada FormaMalla).</summary>
    public static void Animate(Transform g, string f, MorphBehaviours.ActorState e)
    {
        float t = e.since;
        switch (e.action)
        {
            case "latir": g.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(t * Mathf.PI * 2f * 1.2f)); break;
            case "abrir":
            {
                // La cáscara se abre y se va en 1,2 s (eclosión).
                float k = Mathf.Min(1f, t / 1.2f);
                foreach (Transform c in g) if (c.name == "cascara") { c.gameObject.SetActive(k < 1f); c.localRotation = Quaternion.Euler(70f * k, 0, 25f * k); }
                break;
            }
            case "retorcerse": g.localRotation = Quaternion.Euler(0, 18f * Mathf.Sin(t * 6f), 8f * Mathf.Sin(t * 4.3f)); break;
            case "ondear": g.localRotation = Quaternion.Euler(10f * Mathf.Sin(t * 2.2f), 0, 6f * Mathf.Sin(t * 1.7f)); break;
            case "nadar":
                g.localPosition = new Vector3(0, 0.05f * Mathf.Sin(t * 3f), 0);
                foreach (Transform c in g) if (c.name == "pez") c.localRotation = Quaternion.Euler(0, 12f * Mathf.Sin(t * 6f + c.GetSiblingIndex()), 0);
                break;
            default:
                g.localScale = Vector3.one; g.localRotation = Quaternion.identity; g.localPosition = Vector3.zero;
                foreach (Transform c in g) if (c.name == "cascara" && !c.gameObject.activeSelf) { c.gameObject.SetActive(true); c.localRotation = Quaternion.identity; }
                break;
        }
    }

    static readonly System.Collections.Generic.Dictionary<string, int> Ground = new System.Collections.Generic.Dictionary<string, int>
    {
        { "tierra", 0x6e5c40 }, { "hielo", 0xdfeaf2 }, { "nieve", 0xf2f5f8 }, { "agua", 0x4a6a6a }, { "bajo-hielo", 0x4a6a6a },
        { "roca", 0x6a6866 }, { "flores", 0x4a7a3a }, { "colmena", 0xc8962e }, { "hojarasca", 0x6a4a2a },
    };

    /// <summary>El medio: el suelo (o el fondo del agua), el borde de la superficie del agua y el techo de hielo.</summary>
    public static Transform Medium(MorphBehaviours.Behaviour c, Bounds box, float u, Transform parent)
    {
        var g = new GameObject("Medio_" + c.medium).transform;
        g.SetParent(parent, false);
        float r = Mathf.Max(4f * u, new Vector2(box.size.x, box.size.z).magnitude * 0.75f);
        Vector3 cen = new Vector3(box.center.x, 0f, box.center.z);
        bool water = c.medium == "agua" || c.medium == "bajo-hielo" || c.hasSurface;
        float floor = Mathf.Min(0f, box.min.y) - (water && box.min.y < 0f ? 0.3f * u : 0f);
        Ground.TryGetValue(c.medium, out int hex);
        C(g, cen + new Vector3(0, floor - 0.05f, 0), new Vector3(2f * r, 0.1f, 2f * r), H(hex == 0 ? 0x6e5c40 : hex), "suelo");
        if (c.medium == "flores") for (int i = 0; i < 40; i++) C(g, cen + new Vector3((Rnd(i) - 0.5f) * 1.6f * r, floor + 0.04f * u, (Rnd(i + 40) - 0.5f) * 1.6f * r), Vector3.one * 0.08f * u, H(i % 2 == 0 ? 0xf2d24a : 0xe86a9a), "flor");
        if (c.hasSurface || c.medium == "bajo-hielo")
        {
            float y = c.hasSurface ? c.surface * u : Mathf.Max(box.max.y, u);
            if (c.medium == "bajo-hielo")
                C(g, cen + new Vector3(0, y + 0.1f * u, 0), new Vector3(2f * r, 0.2f * u, 2f * r), H(0xdfeaf2), "techo-hielo");
            else
                // La superficie, como un marco azul a su altura (todo opaco: no se tapa lo de dentro).
                for (int s = -1; s <= 1; s += 2)
                {
                    C(g, cen + new Vector3(s * r, y, 0), new Vector3(0.06f * u, 0.04f * u, 2f * r), H(0x2a6a90), "superficie");
                    C(g, cen + new Vector3(0, y, s * r), new Vector3(2f * r, 0.04f * u, 0.06f * u), H(0x2a6a90), "superficie");
                }
        }
        return g;
    }
}
