using UnityEngine;

/// <summary>
/// PARTE 5 DEL SANTUARIO 3: LOS SIETE ÁRBOLES COLOSALES, GLICINIAS DE BLOQUES GIRADOS (CodeShip <c>santuario3-estructura.md</c> §4,
/// <c>research/glicinia.md</c>, <c>data/arboles-colosales.ts</c> GLICINIA). Los cinco del santuario 1 (Servicios, Entrenamiento, Ciencias,
/// Producción, Árbol de los Campos) y los dos del entrenamiento; ÁRBOLES, no edificios (sus pisos están en los muros, parte 6).
/// Proporciones de la Gran Glicinia de Ashikaga (las medidas no: ninguna mide 500 m): tres tallos enroscados en sentido horario (~0,9 vueltas)
/// que se ensanchan ×1,8 en el fondo del lago; horquilla al 22 % de la altura; SEIS brazos (regla de Leonardo: 0,41 del tronco) que suben y
/// se arquean y caen, el primero hasta 8 m del techo; 4–6 ramas por brazo (0,55 del brazo), colgantes; follaje y RACIMOS ROSAS ('Honbeni':
/// rosa pálido arriba, púrpura en la punta) de 9 a 16 m. Cada tallo, brazo y rama es una cadena de bloques de tamaños distintos, cada uno
/// girado (como <c>CubeTree.cs</c>). La copa no baja del camino de las alfombras (170 m) ni pasa de 100 m del tronco. Por árbol: madera
/// (sólida), hojas y racimos, tres mallas por color; su estación de alfombras sobre una raíz, a ras del agua («Raíz de …»).
/// Por defecto en un anillo de 440 m del centro (en el lago, fuera de la isla de 280 m), repartidos desde el norte.
/// </summary>
public static partial class Sanctuary3SceneBuilder
{
    static readonly Color Bark = new Color(0.46f, 0.42f, 0.38f), BarkDark = new Color(0.38f, 0.34f, 0.31f), Leaf = new Color(0.32f, 0.5f, 0.22f),
        LeafDark = new Color(0.25f, 0.42f, 0.18f), RacimoPale = new Color(0.95f, 0.76f, 0.86f), RacimoTip = new Color(0.62f, 0.3f, 0.6f);

    static void BuildTrees(Transform root)
    {
        for (int i = 0; i < Sanctuary3Rule.TreeNames.Length; i++) BuildWisteria(root, i);
    }

    static void BuildWisteria(Transform root, int i)
    {
        Vector3 N = Sanctuary3Rule.Nave;
        string name = Sanctuary3Rule.TreeNames[i];
        Vector3 site = Sanctuary3Rule.TreeSite(i);   // local de la nave, al fondo del lago
        Transform tree = new GameObject($"Glicinia_{name}").transform; tree.SetParent(root, false); tree.position = N + site;
        var rnd = new System.Random(7 + i * 101);
        float Rf(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        var wood = new Batch(); var leaves = new Batch();
        Vector3 inward = new Vector3(-site.x, 0f, -site.z).normalized;
        float bot = Sanctuary3Rule.BottomY;
        // Lo más alto (el brazo 0, hacia el centro: donde el techo sube): 8 m bajo el techo, en su sitio.
        Vector3 apex0 = site + inward * Sanctuary3Rule.CrownReach * 0.6f;
        float top = Sanctuary3Rule.CeilingAt(apex0.x, apex0.z) - Sanctuary3Rule.TreeTopGap;
        float forkY = bot + Sanctuary3Rule.TreeForkFrac * (top - bot);
        float trunk = Sanctuary3Rule.TreeTrunkAtFork;
        float Ceil(Vector3 p) => Sanctuary3Rule.CeilingAt(p.x, p.z) - Sanctuary3Rule.TreeTopGap;
        // Un tramo de madera que nunca pasa de 8 m bajo el techo: se mira cada esquina del bloque (con su giro) y, si alguna pasa,
        // el tramo entero baja lo que pase (el techo en punta sube 1,29 m por metro hacia el centro: no basta con mirar el eje).
        void Wood(Vector3 a, Vector3 b, float w, Color c)
        {
            float roll = Rf(0f, 90f);
            if (!Batch.SegmentBox(a, b, w, roll, out Vector3 bc, out Vector3 bs, out Quaternion bq)) return;
            float excess = 0f;
            for (int k = 0; k < 8; k++)
            {
                Vector3 p = bc + bq * Vector3.Scale(bs * 0.5f, new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1));
                excess = Mathf.Max(excess, p.y - Ceil(p));
            }
            wood.Segment(N + a + Vector3.down * excess, N + b + Vector3.down * excess, w, roll, c);
        }

        // ── LOS TRES TALLOS, enroscados en sentido horario, del fondo a la horquilla ──
        const int stemSeg = 10;
        float twist = 0.9f * Mathf.PI * 2f, a0 = Rf(0f, Mathf.PI * 2f);
        var forkTips = new Vector3[Sanctuary3Rule.TreeStems];
        for (int s = 0; s < Sanctuary3Rule.TreeStems; s++)
        {
            Vector3 prev = Vector3.zero;
            for (int k = 0; k <= stemSeg; k++)
            {
                float t = k / (float)stemSeg;
                float width = trunk * Mathf.Lerp(Sanctuary3Rule.TreeBaseFlare, 1f, t);
                float ang = a0 + s * Mathf.PI * 2f / 3f - twist * t;
                Vector3 p = site + new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * width * 0.28f + Vector3.up * Mathf.Lerp(0f, forkY - bot, t);
                if (k > 0) Wood(prev, p, width / Mathf.Sqrt(3f) * Rf(1.0f, 1.15f), s == 1 ? BarkDark : Bark);
                prev = p;
            }
            forkTips[s] = prev;
        }
        // Raíces en el fondo del lago.
        for (int k = 0; k < 5; k++)
        {
            float ang = a0 + k * Mathf.PI * 2f / 5f;
            Vector3 d = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            Wood(site + d * trunk * 0.6f + Vector3.up * 6f, site + d * (trunk + Rf(18f, 30f)) + Vector3.up * 1.5f, Rf(6f, 9f), BarkDark);
        }

        // ── SEIS BRAZOS (2 por tallo) que suben, se arquean y caen; el 0 hacia el centro, hasta 8 m del techo ──
        for (int j = 0; j < Sanctuary3Rule.TreeArms; j++)
        {
            Vector3 start = forkTips[j % Sanctuary3Rule.TreeStems];
            Vector3 dir;
            if (j == 0) dir = inward;
            else { float ang = Mathf.Atan2(start.z - site.z, start.x - site.x) + (j % 2 == 0 ? -0.45f : 0.45f) + Rf(-0.2f, 0.2f); dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)); }
            float reach = j == 0 ? Sanctuary3Rule.CrownReach : Sanctuary3Rule.CrownReach * Rf(0.65f, 0.95f);
            float armW = trunk * 0.41f;
            float wAtApex = Mathf.Lerp(armW, armW * 0.35f, 0.6f);
            float apexY = j == 0 ? top - wAtApex * 0.5f : Mathf.Min(top - 22f - 16f * j * Rf(0.6f, 1f), Ceil(site + dir * reach * 0.6f) - 4f);
            apexY = Mathf.Max(apexY, Sanctuary3Rule.CarpetLaneY + 70f);
            const int armSeg = 12;
            Vector3 prev = start;
            for (int k = 1; k <= armSeg; k++)
            {
                float t = k / (float)armSeg;
                float y = t <= 0.6f ? start.y + (apexY - start.y) * (1f - (1f - t / 0.6f) * (1f - t / 0.6f)) : apexY - 60f * ((t - 0.6f) / 0.4f) * ((t - 0.6f) / 0.4f);
                Vector3 p = new Vector3(start.x, 0f, start.z) + dir * reach * t + Vector3.up * y;
                float w = Mathf.Lerp(armW, armW * 0.35f, t);
                if (j == 0 && k == Mathf.RoundToInt(0.6f * armSeg)) { p.y = apexY; }   // la cima del árbol, justo en su sitio
                Wood(prev, p, w, Bark);
                // Ramas colgantes con follaje y racimos (de la mitad del brazo a su punta).
                if (t >= 0.33f && (k % 2 == 0 || k == armSeg)) Branch(p, dir, w * 0.55f);
                prev = p;
            }
            for (int f = 0; f < 3; f++) Foliage(Vector3.Lerp(start, prev, Rf(0.5f, 1f)) + Vector3.down * Rf(2f, 8f));
        }

        void Branch(Vector3 from, Vector3 armDir, float w)
        {
            float ang = Mathf.Atan2(armDir.z, armDir.x) + (rnd.NextDouble() < 0.5 ? -1f : 1f) * Rf(0.7f, 1.4f);
            Vector3 d = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
            float len = Rf(30f, 50f);
            Vector3 prev = from;
            for (int k = 1; k <= 5; k++)
            {
                float t = k / 5f;
                Vector3 p = from + d * len * t + Vector3.up * (6f * Mathf.Sin(t * Mathf.PI * 0.5f) - 30f * t * t);
                p.y = Mathf.Max(p.y, Sanctuary3Rule.CarpetLaneY + 10f);
                Wood(prev, p, Mathf.Lerp(w, 1.5f, t), Bark);
                if (k >= 2) Foliage(p);
                prev = p;
            }
        }

        void Foliage(Vector3 at)
        {
            float s = Rf(6f, 10f);
            at.y = Mathf.Min(at.y, Ceil(at) - s);
            leaves.Box(N + at, new Vector3(s, s * Rf(0.5f, 0.8f), s * Rf(0.8f, 1.2f)), Quaternion.Euler(Rf(-20f, 20f), Rf(0f, 90f), Rf(-20f, 20f)), rnd.NextDouble() < 0.5 ? Leaf : LeafDark);
            int n = rnd.NextDouble() < 0.6 ? 2 : 1;
            for (int c = 0; c < n; c++)
            {
                float len = Rf(9f, 16f), wd = Rf(2f, 2.8f);
                Vector3 hang = at + new Vector3(Rf(-s, s) * 0.4f, -s * 0.3f, Rf(-s, s) * 0.4f);
                Quaternion q = Quaternion.Euler(Rf(-6f, 6f), Rf(0f, 90f), Rf(-6f, 6f));
                leaves.Box(N + hang + Vector3.down * len * 0.3f, new Vector3(wd, len * 0.6f, wd), q, RacimoPale);                           // flores abiertas (de la base)
                leaves.Box(N + hang + Vector3.down * len * 0.8f, new Vector3(wd * 0.7f, len * 0.4f, wd * 0.7f), q, RacimoTip);              // botones (la punta)
            }
        }

        // ── LA ESTACIÓN DEL PIE, sobre una raíz a ras del agua ──
        float baseHalf = trunk * Sanctuary3Rule.TreeBaseFlare * 0.5f;
        Vector3 slab = site + inward * (baseHalf + 16f);
        slab.y = Sanctuary3Rule.DockY;
        Wood(site + inward * baseHalf * 0.6f + Vector3.up * 8f, new Vector3(slab.x, -1.5f, slab.z), 7f, BarkDark);
        wood.Box(N + slab + Vector3.down * 0.5f, new Vector3(22f, 1f, 16f), Quaternion.LookRotation(inward), BarkDark);
        wood.Emit(tree, "Madera", solid: true);
        leaves.Emit(tree, "Copa");
        Transform foot = new GameObject($"Raiz_{name}").transform; foot.SetParent(tree, false); foot.position = N + slab;
        foot.rotation = Quaternion.LookRotation(inward);
        CarpetPad.BuildZone(foot, N + slab + foot.right * 5f, foot.rotation, CarpetPad.Kind.Edificio, NaveNetwork, 0, $"raiz-{i}", $"Raíz de {name}", 1);
        if (i < 5) CarpetPad.BuildZone(foot, N + slab - foot.right * 5f, foot.rotation, CarpetPad.Kind.Edificio, BuildingNetwork(name), 0, "pie", $"Raíz de {name}", 1);
    }

    /// <summary>La red de alfombras de un edificio del santuario 1 en la nave: sus pisos del muro y la raíz de su árbol.</summary>
    public static string BuildingNetwork(string treeName) => "S3 · " + treeName;
}
