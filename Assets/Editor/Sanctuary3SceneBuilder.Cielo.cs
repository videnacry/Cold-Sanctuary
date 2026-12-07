using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// PARTE 4 DEL SANTUARIO 3: EL CIELO DE LA NAVE (CodeShip <c>montana-hueca.md</c> «El cielo», <c>research/cielo-nave-y-pinturas.md</c>, <c>data/cielo-nave.ts</c>).
/// Un solo cielo de la greca (172 m) por la franja alta de los muros y las cuatro caras del techo hasta el vértice: UNA malla (sin luz, por
/// las dos caras) con UN lienzo de 2048² (<c>Assets/Generated/Santuario3/S3_ViaLactea.asset</c>), proyectado como la cúpula de un planetario
/// (azimutal equidistante desde el centro de la isla, <see cref="Sanctuary3Rule.DomeUV"/>): los brazos pasan de una cara a otra sin costura.
///  · LA VÍA LÁCTEA DE FRENTE: bulbo, barra, brazos mayores (Escudo-Centauro, Perseo) y menores (Norma, Sagitario) en espirales de 12°, el
///    brazo de Orión con el Sol, polvo por el lado de dentro de cada brazo, nebulosas rosas y estrellas. Escala: el Sol (27 000 años luz del
///    centro) cae en el centro de la ventana del sistema solar (cara norte, ~40° del cénit); el borde (50 000) en los muros.
///  · SAGITARIO A* EN EL VÉRTICE, como la imagen del EHT (2022): anillo naranja con su sombra, fuera de escala (3,4°).
///  · UN SISTEMA POR CARA, sin disco, en una ventana ampliada de 680 m: norte el sistema solar (8 planetas con sus elementos medios de JPL en la
///    fecha del juego, Polana y Bennu, cinturón y Kuiper, en raíz cuadrada; flechas a los tres vecinos en su longitud galáctica real), este
///    Alfa Centauri (A y B con e = 0,52; la candidata A b a trazos; Próxima en recuadro), oeste Barnard (sus 4 planetas de 2025), sur Épsilon
///    Eridani (Ægir y el anillo de ALMA).
/// </summary>
public static partial class Sanctuary3SceneBuilder
{
    const int SkyTex = 2048;
    const string SkyDir = "Assets/Generated/Santuario3", SkyTexPath = SkyDir + "/S3_ViaLactea.asset";

    static void BuildSky(Transform root)
    {
        Vector3 N = Sanctuary3Rule.Nave;
        Texture2D tex = PaintSky();
        Material mat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture")) { name = "S3_Cielo" };
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex); else mat.mainTexture = tex;
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);   // se ve desde dentro, sea cual sea el orden de los vértices

        // La superficie: la franja alta de cada muro (172–200 m) y cada cara del techo, en rejilla (para que la proyección se curve bien).
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
        const int cols = 64, faceRows = 40;
        float H = Sanctuary3Rule.InnerHalf;
        Vector3 apex = new Vector3(0f, Sanctuary3Rule.ApexY, 0f);
        for (int w = 0; w < 4; w++)
        {
            // franja del muro: 2 filas
            Grid(v, uv, t, N, cols, 2, (i, j) => Sanctuary3Rule.WallPoint(w, -H + 2f * H * i / cols, Mathf.Lerp(Sanctuary3Rule.SkyFromY, Sanctuary3Rule.WallTop, j / 2f), 0.2f));
            // la cara del techo, de su base (muro a 200 m) al vértice
            Grid(v, uv, t, N, cols, faceRows, (i, j) => Vector3.Lerp(Sanctuary3Rule.WallPoint(w, -H + 2f * H * i / cols, Sanctuary3Rule.WallTop, 0.2f), apex + Vector3.down * 0.5f, j / (float)faceRows));
        }
        var mesh = new Mesh { name = "S3_Cielo", indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        GameObject sky = new GameObject("Cielo_Via_Lactea"); sky.transform.SetParent(root, false);
        sky.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = sky.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat;
        mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
        sky.isStatic = true;

        Mark(root, "Sagitario_A*", Sanctuary3Rule.Apex + Vector3.down * 1f);
        for (int w = 0; w < 4; w++) Mark(root, $"Ventana_{Sanctuary3Rule.FaceSystems[w]}", N + Sanctuary3Rule.WindowCenter(w));
    }

    static void Grid(List<Vector3> v, List<Vector2> uv, List<int> t, Vector3 origin, int cols, int rows, System.Func<int, int, Vector3> at)
    {
        int i0 = v.Count;
        for (int j = 0; j <= rows; j++)
            for (int i = 0; i <= cols; i++)
            {
                Vector3 p = at(i, j);
                v.Add(origin + p); uv.Add(Sanctuary3Rule.DomeUV(p));
            }
        for (int j = 0; j < rows; j++)
            for (int i = 0; i < cols; i++)
            {
                int a = i0 + j * (cols + 1) + i, b = a + cols + 1;
                t.Add(a); t.Add(b); t.Add(a + 1); t.Add(a + 1); t.Add(b); t.Add(b + 1);
            }
    }

    // ── EL LIENZO ───────────────────────────────────────────────────────────────────────────────────────────────

    static Texture2D PaintSky()
    {
        int S = SkyTex;
        var px = new Color[S * S];
        float lyPerUV = Sanctuary3Rule.LyPerDeg * Sanctuary3Rule.DomeMaxDeg;   // años luz por unidad de radio del lienzo
        var rnd = new System.Random(2026);
        const float pitch = 12f * Mathf.Deg2Rad;
        float k = 1f / Mathf.Tan(pitch), sinP = Mathf.Sin(pitch);
        // Brazos: ángulo de arranque, ancho (años luz) y fuerza. El de Orión pasa por el Sol (en el norte, a 27 000 años luz).
        float orion0 = -k * Mathf.Log(Sanctuary3Rule.SunLy / 4000f);
        var arms = new (float a0, float w, float s, float rMin, float rMax)[]
        {
            (0.3f, 1300f, 1f, 4000f, 48000f), (0.3f + Mathf.PI, 1300f, 1f, 4000f, 48000f),                              // Escudo-Centauro, Perseo
            (0.3f + Mathf.PI * 0.5f, 800f, 0.6f, 4000f, 42000f), (0.3f + Mathf.PI * 1.5f, 800f, 0.6f, 4000f, 42000f),  // Norma, Sagitario
            (orion0, 600f, 0.55f, 21000f, 33000f),                                                                       // Orión
        };
        float barAng = 27f * Mathf.Deg2Rad;
        Color bg = new Color(0.012f, 0.014f, 0.035f), warm = new Color(1f, 0.85f, 0.6f), blue = new Color(0.72f, 0.8f, 1f), pink = new Color(1f, 0.42f, 0.62f);
        for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy), R = r * lyPerUV, phi = Mathf.Atan2(dx, dy);
                Color c = bg;
                if (R < Sanctuary3Rule.GalaxyLy * 1.1f)
                {
                    float bulge = Mathf.Exp(-(R / 3500f) * (R / 3500f));
                    float xb = R * Mathf.Cos(phi - barAng), yb = R * Mathf.Sin(phi - barAng);
                    float bar = 0.7f * Mathf.Exp(-(xb / 9000f) * (xb / 9000f) - (yb / 2200f) * (yb / 2200f));
                    float arm = 0f, dust = 0f;
                    if (R > 1f)
                        foreach (var a in arms)
                        {
                            if (R < a.rMin * 0.8f || R > a.rMax * 1.1f) continue;
                            float d = Mathf.Repeat(phi - (a.a0 + k * Mathf.Log(R / 4000f)) + Mathf.PI, 2f * Mathf.PI) - Mathf.PI;
                            float ds = d * R * sinP;
                            float fade = Mathf.Clamp01((R - a.rMin * 0.8f) / (a.rMin * 0.2f)) * Mathf.Clamp01((a.rMax * 1.1f - R) / (a.rMax * 0.1f));
                            arm += a.s * fade * Mathf.Exp(-(ds / a.w) * (ds / a.w));
                            dust += a.s * fade * Mathf.Exp(-((ds + a.w * 0.7f) / (a.w * 0.3f)) * ((ds + a.w * 0.7f) / (a.w * 0.3f)));
                        }
                    float clump = 0.65f + 0.7f * Mathf.PerlinNoise(x * 0.02f, y * 0.02f);
                    float disc = 0.12f * Mathf.Exp(-R / 14000f) * Mathf.Clamp01((Sanctuary3Rule.GalaxyLy * 1.1f - R) / 5000f);
                    c += warm * (bulge * 1.1f + bar) + blue * (arm * clump * 0.55f + disc);
                    c *= 1f - 0.65f * Mathf.Clamp01(dust);
                    if (arm > 0.5f && Mathf.PerlinNoise(x * 0.07f + 13f, y * 0.07f + 7f) > 0.74f) c += pink * 0.45f;   // regiones HII
                }
                double star = rnd.NextDouble();
                if (star < 0.0025) c += Color.white * (0.4f + (float)rnd.NextDouble() * 0.6f);
                c.a = 1f;
                px[y * S + x] = c;
            }

        // SAGITARIO A* en el centro (el vértice): anillo naranja del EHT, más brillante abajo, con su sombra.
        float ringR = 3.4f / Sanctuary3Rule.DomeMaxDeg * S * 0.5f;
        for (int y = -(int)ringR - 2; y <= ringR + 2; y++)
            for (int x = -(int)ringR - 2; x <= ringR + 2; x++)
            {
                float d = Mathf.Sqrt(x * x + y * y) / ringR;
                int ix = S / 2 + x, iy = S / 2 + y;
                if (d > 1.05f) continue;
                if (d < 0.55f) px[iy * S + ix] = new Color(0.01f, 0.005f, 0f);
                else px[iy * S + ix] = Color.Lerp(new Color(1f, 0.55f, 0.12f), new Color(0.6f, 0.15f, 0.02f), Mathf.Abs(d - 0.78f) * 3f) * (1.1f - 0.4f * (y / ringR + 1f) * 0.5f);
            }

        PaintSystems(px, S);
        var tex = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "S3_ViaLactea", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, anisoLevel = 4 };
        tex.SetPixels(px); tex.Apply(true, false);
        if (!AssetDatabase.IsValidFolder("Assets/Generated")) AssetDatabase.CreateFolder("Assets", "Generated");
        if (!AssetDatabase.IsValidFolder(SkyDir)) AssetDatabase.CreateFolder("Assets/Generated", "Santuario3");
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(SkyTexPath) != null) AssetDatabase.DeleteAsset(SkyTexPath);
        AssetDatabase.CreateAsset(tex, SkyTexPath);
        AssetDatabase.SaveAssets();
        return tex;
    }

    /// <summary>Dibuja los cuatro sistemas en sus ventanas: cada punto de la ventana (m, en la cara) pasa por la proyección del cielo.</summary>
    static void PaintSystems(Color[] px, int S)
    {
        Vector3 apex = new Vector3(0f, Sanctuary3Rule.ApexY, 0f);
        void Dot(int w, float a, float b, Color c, int rad)
        {
            Vector3 C = Sanctuary3Rule.WindowCenter(w);
            Vector3 T = (w == 0 || w == 2) ? Vector3.right : Vector3.forward;
            Vector3 Sl = (apex - Sanctuary3Rule.WallPoint(w, 0f, Sanctuary3Rule.WallTop)).normalized;
            Vector2 uv = Sanctuary3Rule.DomeUV(C + T * a + Sl * b);
            int cx = Mathf.RoundToInt(uv.x * S), cy = Mathf.RoundToInt(uv.y * S);
            for (int y = -rad; y <= rad; y++)
                for (int x = -rad; x <= rad; x++)
                {
                    if (x * x + y * y > rad * rad + rad) continue;
                    int ix = cx + x, iy = cy + y;
                    if (ix >= 0 && iy >= 0 && ix < S && iy < S) px[iy * S + ix] = c;
                }
        }
        void Orbit(int w, float ca, float cb, float aM, float e, float rotDeg, Color c, bool dashed = false)
        {
            int n = Mathf.Max(240, Mathf.RoundToInt(aM * 6f));
            float rot = rotDeg * Mathf.Deg2Rad;
            for (int i = 0; i < n; i++)
            {
                if (dashed && (i / 6) % 2 == 1) continue;
                float nu = i * Mathf.PI * 2f / n;
                float r = aM * (1f - e * e) / (1f + e * Mathf.Cos(nu));
                Dot(w, ca + r * Mathf.Cos(nu + rot), cb + r * Mathf.Sin(nu + rot), c, 1);
            }
        }
        void Belt(int w, float r0, float r1, int count, Color c, int seed)
        {
            var rr = new System.Random(seed);
            for (int i = 0; i < count; i++) { float a = (float)rr.NextDouble() * Mathf.PI * 2f, r = Mathf.Lerp(r0, r1, (float)rr.NextDouble()); Dot(w, r * Mathf.Cos(a), r * Mathf.Sin(a), c, 0); }
        }
        Color orbit = new Color(0.55f, 0.7f, 0.9f), rock = new Color(0.6f, 0.55f, 0.5f);

        // NORTE: el sistema solar (raíz cuadrada: 40·√a m).
        Dot(0, 0f, 0f, new Color(1f, 0.92f, 0.5f), 7);
        Color[] pc = { new Color(0.7f, 0.65f, 0.6f), new Color(0.95f, 0.85f, 0.6f), new Color(0.35f, 0.6f, 1f), new Color(0.9f, 0.4f, 0.25f), new Color(0.9f, 0.75f, 0.55f),
                       new Color(0.95f, 0.85f, 0.55f), new Color(0.6f, 0.9f, 0.95f), new Color(0.35f, 0.5f, 1f), rock, rock };
        for (int i = 0; i < Sanctuary3Rule.Planets.Length; i++)
        {
            var p = Sanctuary3Rule.Planets[i];
            float rM = Sanctuary3Rule.SolarM(p.a);
            if (i < 8) Orbit(0, 0f, 0f, rM, 0f, 0f, orbit);
            float L = (p.L0 + 360f * Sanctuary3Rule.DaysJ2000ToGame / p.days) * Mathf.Deg2Rad;
            Dot(0, rM * Mathf.Cos(L), rM * Mathf.Sin(L), pc[i], i < 8 ? (i >= 4 && i < 6 ? 4 : 3) : 2);
        }
        Belt(0, Sanctuary3Rule.SolarM(2.2f), Sanctuary3Rule.SolarM(3.2f), 500, rock, 1);
        Belt(0, Sanctuary3Rule.SolarM(30f), Sanctuary3Rule.SolarM(50f), 900, new Color(0.5f, 0.6f, 0.75f), 2);
        // Flechas a los vecinos en su longitud galáctica real (l = 0 hacia el centro galáctico, el vértice): Alfa Centauri 315,7°, Barnard 31,0°, Épsilon Eridani 195,8°.
        foreach (float l in new[] { 315.7f, 31.0f, 195.8f })
            for (float s = 40f; s < 320f; s += 1.5f) Dot(0, s * Mathf.Sin(l * Mathf.Deg2Rad), s * Mathf.Cos(l * Mathf.Deg2Rad), new Color(1f, 0.8f, 0.3f), 1);

        // ESTE: Alfa Centauri (A y B alrededor del centro de masas, a = 23,3 UA, e = 0,52; 9 m por UA). A b, candidata (a trazos). Próxima en recuadro.
        float aAB = 23.3f * 9f;
        Orbit(1, 0f, 0f, aAB * 0.45f, 0.52f, 0f, new Color(1f, 0.9f, 0.6f));
        Orbit(1, 0f, 0f, aAB * 0.55f, 0.52f, 180f, new Color(1f, 0.75f, 0.45f));
        Dot(1, aAB * 0.45f * (1f - 0.52f), 0f, new Color(1f, 0.95f, 0.7f), 6);
        Dot(1, -aAB * 0.55f * (1f - 0.52f), 0f, new Color(1f, 0.75f, 0.45f), 5);
        Orbit(1, aAB * 0.45f * (1f - 0.52f), 0f, 1.6f * 9f + 6f, 0f, 0f, new Color(0.7f, 0.9f, 0.7f), dashed: true);
        for (float s = -60f; s <= 60f; s += 1.5f) { Dot(1, 200f + s, -230f, Color.gray, 0); Dot(1, 200f + s, -350f, Color.gray, 0); Dot(1, 140f, -290f + s, Color.gray, 0); Dot(1, 260f, -290f + s, Color.gray, 0); }
        Dot(1, 200f, -290f, new Color(1f, 0.4f, 0.25f), 4); Orbit(1, 200f, -290f, 20f, 0f, 0f, orbit); Orbit(1, 200f, -290f, 32f, 0f, 0f, orbit);

        // OESTE: la estrella de Barnard y sus cuatro planetas de 2025 (7 km por UA).
        Dot(3, 0f, 0f, new Color(1f, 0.45f, 0.3f), 4);
        foreach (float a in new[] { 0.0188f, 0.0229f, 0.0274f, 0.0381f }) { Orbit(3, 0f, 0f, a * 7000f, 0f, 0f, orbit); Dot(3, a * 7000f * 0.7f, a * 7000f * 0.7f, rock, 3); }

        // SUR: Épsilon Eridani (raíz cuadrada, K = 34): Ægir a 3,5 UA y el anillo de polvo de ALMA a ~64 UA.
        Dot(2, 0f, 0f, new Color(1f, 0.7f, 0.4f), 6);
        Orbit(2, 0f, 0f, 34f * Mathf.Sqrt(3.5f), 0.07f, 0f, orbit);
        Dot(2, 34f * Mathf.Sqrt(3.5f), 0f, new Color(0.85f, 0.7f, 0.55f), 4);
        Belt(2, 34f * Mathf.Sqrt(60f), 34f * Mathf.Sqrt(68f), 800, new Color(0.85f, 0.6f, 0.45f), 3);
    }
}
