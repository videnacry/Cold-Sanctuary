using System.Linq;
using UnityEngine;

/// <summary>
/// PARTE 3 DEL SANTUARIO 3: LA NAVE (CodeShip <c>montana-hueca.md</c> «La nave», «Muros», «Compuertas y túneles»; <c>santuario3-estructura.md</c> §2, §3).
///  · Muros de 1280 m hasta 200 m, excavada 40 m bajo el lago; en su cara, PANELES DE LA ESTACIÓN ESPACIAL de 40 m (bastidor blanco roto con
///    su junta, un asidero amarillo y una rejilla) hasta la cornisa; la GRECA de 12 m encima (160–172 m); encima ya es el cielo (parte 4).
///  · MURALES: 4 por muro de 160 × 120 m, en 3 registros de 40 m (de 40 a 160 m), pared desnuda entre ellos; 7 culturas, 49 escenas
///    (<see cref="Sanctuary3Rule.Scenes"/>). Cada registro, sus mallas por color; dibujo de cubos con los motivos de su cultura. Un registro que
///    toca un piso del muro se apaga y sus escenas pasan a otro de su cultura (<see cref="ApplyMuralKeepOut"/>).
///  · LAGO de agua clara (el único material transparente), fondo de arena a −40 m; ISLA CENTRAL de hierba de 280 m con su estación de alfombras
///    al sur, el posadero de la abeja (tarima) en el centro libre de 45 m (E16) y la celda de la abeja flotando a media altura (marca, M10).
///  · TÚNELES de 48 m (40 × 13,8 m, marco cada 8 m, tres filas de luces) tras cada compuerta, abiertos en el muro sur, hasta su MUELLE con su
///    estación de alfombras; «Salir» junto a la hoja del fondo.
/// </summary>
public static partial class Sanctuary3SceneBuilder
{
    static readonly Color StationWhite = new Color(0.86f, 0.85f, 0.8f), Seam = new Color(0.55f, 0.56f, 0.58f), Handrail = new Color(0.95f, 0.78f, 0.15f),
        Grille = new Color(0.3f, 0.31f, 0.33f), WallBase = new Color(0.74f, 0.73f, 0.69f), Sand = new Color(0.76f, 0.69f, 0.52f),
        LakeWater = new Color(0.45f, 0.72f, 0.8f, 0.35f), Gold = new Color(0.8f, 0.62f, 0.25f), Wax = new Color(0.93f, 0.8f, 0.45f), Tarima = new Color(0.62f, 0.45f, 0.28f),
        Lamp = new Color(1f, 0.97f, 0.85f);

    static void BuildNave(Transform root)
    {
        Vector3 N = Sanctuary3Rule.Nave;
        float H = Sanctuary3Rule.InnerHalf, top = Sanctuary3Rule.WallTop, bot = Sanctuary3Rule.BottomY;
        var b = new Batch();

        // ── MUROS: la roca (detrás de todo, por si un registro se apaga) y sus sólidos; el sur, abierto en cada túnel ──
        for (int w = 0; w < 4; w++)
        {
            if (w == 2) continue;   // el sur va por tramos, con las bocas de los túneles
            Vector3 c = N + Sanctuary3Rule.WallPoint(w, 0f, (bot + top) * 0.5f, -2f);
            Quaternion q = Quaternion.LookRotation(Sanctuary3Rule.WallInward(w));
            b.Box(c, new Vector3(2f * H + 8f, top - bot, 4f), q, WallBase);
        }
        Transform solids = new GameObject("Muros_solidos").transform; solids.SetParent(root, false);
        Solid(solids, "Muro_norte", N + Sanctuary3Rule.WallPoint(0, 0f, (bot + top) * 0.5f, -2f), new Vector3(2f * H + 8f, top - bot, 4f));
        Solid(solids, "Muro_este", N + Sanctuary3Rule.WallPoint(1, 0f, (bot + top) * 0.5f, -2f), new Vector3(4f, top - bot, 2f * H + 8f));
        Solid(solids, "Muro_oeste", N + Sanctuary3Rule.WallPoint(3, 0f, (bot + top) * 0.5f, -2f), new Vector3(4f, top - bot, 2f * H + 8f));
        float gw = Sanctuary3Rule.GateW, gh = Sanctuary3Rule.GateH, dy = Sanctuary3Rule.DockY;
        float[] xs = Sanctuary3Rule.GateX;
        float prevX = -H - 4f;
        for (int i = 0; i <= xs.Length; i++)
        {
            float nextX = i < xs.Length ? xs[i] - gw * 0.5f : H + 4f;
            WallPiece(solids, b, $"Muro_sur_{i}", N + new Vector3((prevX + nextX) * 0.5f, (bot + top) * 0.5f, -H - 2f), new Vector3(nextX - prevX, top - bot, 4f));
            if (i < xs.Length)
            {
                float y0 = dy + gh;   // dintel sobre el túnel; bajo el suelo del túnel, el muro sigue
                WallPiece(solids, b, $"Muro_sur_dintel_{i}", N + new Vector3(xs[i], (y0 + top) * 0.5f, -H - 2f), new Vector3(gw, top - y0, 4f));
                WallPiece(solids, b, $"Muro_sur_zocalo_{i}", N + new Vector3(xs[i], (bot + dy - 0.5f) * 0.5f, -H - 2f), new Vector3(gw, dy - 0.5f - bot, 4f));
                prevX = xs[i] + gw * 0.5f;
            }
        }
        b.Emit(root, "Muros");

        // ── PANELES DE LA ESTACIÓN (40 m por baldosa), del lago a la cornisa; abiertos en las bocas de los túneles ──
        int rows = Mathf.RoundToInt(Sanctuary3Rule.CorniceY0 / Sanctuary3Rule.PanelM);
        int cols = Mathf.RoundToInt(2f * H / Sanctuary3Rule.PanelM);
        float P = Sanctuary3Rule.PanelM;
        for (int w = 0; w < 4; w++)
        {
            Quaternion q = Quaternion.LookRotation(Sanctuary3Rule.WallInward(w));
            for (int cI = 0; cI < cols; cI++)
                for (int r = 0; r < rows; r++)
                {
                    float along = -H + (cI + 0.5f) * P, y = (r + 0.5f) * P;
                    if (w == 2 && r == 0 && xs.Any(x => Mathf.Abs(x - along) < gw * 0.5f + P * 0.5f)) continue;   // la boca del túnel
                    Vector3 c = N + Sanctuary3Rule.WallPoint(w, along, y, 0.15f);
                    b.Box(c, new Vector3(P - 0.6f, P - 0.6f, 0.3f), q, StationWhite);
                    b.Box(N + Sanctuary3Rule.WallPoint(w, along - P * 0.5f, y, 0.2f), new Vector3(0.6f, P, 0.4f), q, Seam);          // junta vertical
                    b.Box(N + Sanctuary3Rule.WallPoint(w, along, y - P * 0.5f, 0.2f), new Vector3(P, 0.6f, 0.4f), q, Seam);          // junta horizontal
                    b.Box(N + Sanctuary3Rule.WallPoint(w, along + P * 0.3f, y - P * 0.25f, 0.6f), new Vector3(6f, 0.8f, 0.6f), q, Handrail);   // asidero
                    b.Box(N + Sanctuary3Rule.WallPoint(w, along - P * 0.25f, y + P * 0.28f, 0.4f), new Vector3(8f, 5f, 0.3f), q, Grille);    // rejilla
                }
        }
        b.Emit(root, "Paneles_estacion");

        // ── LA GRECA de la cornisa (160–172 m): banda y meandro, cada 12 m ──
        float gy = Sanctuary3Rule.CorniceY0, gH = Sanctuary3Rule.CorniceH;
        for (int w = 0; w < 4; w++)
        {
            Quaternion q = Quaternion.LookRotation(Sanctuary3Rule.WallInward(w));
            b.Box(N + Sanctuary3Rule.WallPoint(w, 0f, gy + gH * 0.5f, 0.3f), new Vector3(2f * H, gH, 0.6f), q, new Color(0.15f, 0.2f, 0.42f));
            for (float a = -H + 6f; a < H; a += 12f)
            {
                b.Box(N + Sanctuary3Rule.WallPoint(w, a - 3f, gy + gH * 0.5f, 0.75f), new Vector3(1.5f, gH * 0.7f, 0.4f), q, Gold);
                b.Box(N + Sanctuary3Rule.WallPoint(w, a, gy + gH * 0.82f, 0.75f), new Vector3(7.5f, 1.5f, 0.4f), q, Gold);
                b.Box(N + Sanctuary3Rule.WallPoint(w, a + 3f, gy + gH * 0.45f, 0.75f), new Vector3(1.5f, gH * 0.5f, 0.4f), q, Gold);
                b.Box(N + Sanctuary3Rule.WallPoint(w, a + 1f, gy + gH * 0.2f, 0.75f), new Vector3(5.5f, 1.5f, 0.4f), q, Gold);
            }
        }
        b.Emit(root, "Greca");

        // ── MURALES ──
        Transform murals = new GameObject("Murales").transform; murals.SetParent(root, false);
        for (int w = 0; w < 4; w++)
            for (int m = 0; m < Sanctuary3Rule.MuralsPerWall; m++)
                for (int r = 0; r < Sanctuary3Rule.Registers; r++)
                {
                    int idx = Sanctuary3Rule.RegisterIndex(w, m, r), culture = Sanctuary3Rule.CultureOf(w, m);
                    Transform reg = new GameObject($"Registro_{idx:00}_{Sanctuary3Rule.WallNames[w]}_{m}_{r}_{Sanctuary3Rule.Cultures[culture]}").transform;
                    reg.SetParent(murals, false);
                    var rb = new Batch();
                    PaintRegister(rb, w, m, r, culture, idx);
                    rb.Emit(reg, "Pintura");
                }

        // ── LAGO, FONDO E ISLA CENTRAL ──
        b.Box(N + new Vector3(0f, bot - 1f, 0f), new Vector3(2f * H, 2f, 2f * H), Sand);
        b.Emit(root, "Fondo_del_lago", solid: true);
        b.Box(N + new Vector3(0f, Sanctuary3Rule.LakeY - 0.05f, 0f), new Vector3(2f * H, 0.1f, 2f * H), LakeWater);
        foreach (GameObject g in b.Emit(root, "Lago_agua_clara")) PolarLandscapeBuilder.IgnoreForNav(g);
        b.Prism(N, Sanctuary3Rule.IsleRadius, bot, Sanctuary3Rule.IsleTop, 64, Grass);
        b.Emit(root, "Isla_central", solid: true);
        b.Prism(N, 10f, Sanctuary3Rule.IsleTop, Sanctuary3Rule.IsleTop + 0.18f, 6, Tarima);   // el posadero de la abeja (tarima de 0,18 m)
        b.Emit(root, "Posadero_abeja", solid: true);
        Transform cell = Mark(root, "Celda_abeja", Sanctuary3Rule.BeeCell);
        b.Prism(Sanctuary3Rule.BeeCell + Vector3.down * 4f, 3.2f, Sanctuary3Rule.BeeCell.y - 4f, Sanctuary3Rule.BeeCell.y + 4f, 6, Wax);
        b.Emit(cell, "Cera");
        CarpetPad.BuildZone(root, N + new Vector3(0f, Sanctuary3Rule.IsleTop, -Sanctuary3Rule.IsleRadius + 12f), Quaternion.identity,
            CarpetPad.Kind.Edificio, NaveNetwork, 0, "isla", "Isla central", 2);

        // ── TÚNELES Y MUELLES ──
        for (int i = 0; i < xs.Length; i++)
        {
            string id = Sanctuary3Rule.GateIds[i];
            float x = xs[i], z0 = -H - Sanctuary3Rule.TunnelLength, z1 = -H, zc = (z0 + z1) * 0.5f, L = Sanctuary3Rule.TunnelLength;
            Transform tun = new GameObject($"Tunel_{id}").transform; tun.SetParent(root, false); tun.position = N + new Vector3(x, dy, zc);
            b.Box(N + new Vector3(x, dy - 0.5f, zc), new Vector3(gw + 2f, 1f, L), Concrete);                 // suelo
            b.Box(N + new Vector3(x - gw * 0.5f - 1f, dy + gh * 0.5f, zc), new Vector3(2f, gh, L), Concrete);  // paredes
            b.Box(N + new Vector3(x + gw * 0.5f + 1f, dy + gh * 0.5f, zc), new Vector3(2f, gh, L), Concrete);
            b.Box(N + new Vector3(x, dy + gh + 0.5f, zc), new Vector3(gw + 4f, 1f, L), Concrete);              // techo
            for (float z = z0 + 4f; z < z1; z += 8f)
            {
                b.Box(N + new Vector3(x, dy + gh - 0.3f, z), new Vector3(gw, 0.6f, 0.8f), Steel);                // marco cada 8 m
                for (int k = -1; k <= 1; k++) b.Box(N + new Vector3(x + k * gw * 0.3f, dy + gh - 0.1f, z + 4f), new Vector3(1.2f, 0.2f, 3f), Lamp);   // tres filas de luces
            }
            b.Emit(tun, "Tunel", solid: true);
            BoxCollider vol = tun.gameObject.AddComponent<BoxCollider>(); vol.isTrigger = true; vol.center = new Vector3(0f, gh * 0.5f, 0f); vol.size = new Vector3(gw, gh, L);

            // La hoja de dentro, al fondo sur del túnel: «Salir».
            Transform gate = new GameObject($"Compuerta_{id}_dentro").transform; gate.SetParent(tun, false); gate.position = N + new Vector3(x, dy, z0 + 0.5f);
            b.Box(gate.position + new Vector3(0f, gh * 0.5f, 0f), new Vector3(gw, gh, 1f), Steel);
            b.Box(gate.position + new Vector3(gw * 0.5f - 2f, 1.2f, 1.2f), new Vector3(1.2f, 2.4f, 1.2f), Orange);
            b.Emit(gate, "Hoja", solid: true);
            BoxCollider trig = gate.gameObject.AddComponent<BoxCollider>(); trig.isTrigger = true; trig.center = new Vector3(0f, 2f, 4f); trig.size = new Vector3(gw, 4f, 5f);
            Sanctuary3Gate sg = gate.gameObject.AddComponent<Sanctuary3Gate>();
            sg.id = id; sg.inside = true; sg.target = Sanctuary3Rule.GateOutsideArrival(i); sg.targetYaw = 180f;
            WorldLabel wl = gate.gameObject.AddComponent<WorldLabel>(); wl.text = $"Compuerta {id} · Salir"; wl.height = gh + 1f;

            // El muelle: del muro sur hacia la nave, a la altura del suelo del túnel, con su estación de alfombras.
            Transform dock = new GameObject($"Muelle_{id}").transform; dock.SetParent(root, false); dock.position = N + new Vector3(x, dy, -H + Sanctuary3Rule.DockDepth * 0.5f);
            b.Box(N + new Vector3(x, dy - 0.5f, -H + Sanctuary3Rule.DockDepth * 0.5f), new Vector3(gw + 10f, 1f, Sanctuary3Rule.DockDepth), Concrete);
            b.Box(N + new Vector3(x, (bot + dy - 1f) * 0.5f, -H + Sanctuary3Rule.DockDepth - 2f), new Vector3(gw + 10f, dy - 1f - bot, 2f), Seam);   // su frente, hasta el fondo
            b.Emit(dock, "Muelle", solid: true);
            CarpetPad.BuildZone(dock, N + new Vector3(x, dy, -H + Sanctuary3Rule.DockDepth - 8f), Quaternion.identity,
                CarpetPad.Kind.Edificio, NaveNetwork, 0, $"muelle-{id}", $"Muelle de la compuerta {id}", 1);
        }

        // Sagitario A* se dibuja en el cielo (parte 4); aquí la marca del vértice, para medir.
        Mark(root, "Vertice", Sanctuary3Rule.Apex);
        ApplyMuralKeepOut(root.parent);
    }

    /// <summary>Un tramo del muro sur: se ve (roca) y es sólido.</summary>
    static void WallPiece(Transform solids, Batch b, string name, Vector3 center, Vector3 size)
    {
        Solid(solids, name, center, size);
        b.Box(center, size, WallBase);
    }

    /// <summary>La red de alfombras de la nave (muelles, isla, raíces): una red propia, no la del santuario 1.</summary>
    public const string NaveNetwork = "S3 · Nave";

    // ── LOS REGISTROS: un dibujo de cubos con los motivos de su cultura ────────────────────────────────────────────

    /// <summary>Paleta de cada cultura: fondo, banda, piel, ropa, acento, línea.</summary>
    static readonly Color[][] Palettes =
    {
        new[] { new Color(0.86f, 0.78f, 0.6f), new Color(0.18f, 0.32f, 0.62f), new Color(0.62f, 0.33f, 0.18f), new Color(0.95f, 0.93f, 0.85f), new Color(0.15f, 0.55f, 0.45f), new Color(0.12f, 0.2f, 0.5f) },   // Egipto: ocre, azul egipcio, verde
        new[] { new Color(0.27f, 0.42f, 0.72f), new Color(0.82f, 0.78f, 0.7f), new Color(0.92f, 0.9f, 0.85f), new Color(0.88f, 0.86f, 0.8f), new Color(0.7f, 0.3f, 0.25f), new Color(0.6f, 0.58f, 0.55f) },     // Grecia: mármol sobre azul
        new[] { new Color(0.88f, 0.82f, 0.66f), new Color(0.6f, 0.5f, 0.35f), new Color(0.85f, 0.72f, 0.58f), new Color(0.35f, 0.45f, 0.5f), new Color(0.55f, 0.35f, 0.25f), new Color(0.15f, 0.13f, 0.12f) },  // China Song: seda, tinta
        new[] { new Color(0.22f, 0.5f, 0.62f), new Color(0.65f, 0.2f, 0.15f), new Color(0.68f, 0.38f, 0.22f), new Color(0.95f, 0.94f, 0.9f), new Color(0.15f, 0.6f, 0.35f), new Color(0.2f, 0.12f, 0.1f) },    // Bonampak: azul maya, quetzal
        new[] { new Color(0.68f, 0.22f, 0.16f), new Color(0.85f, 0.65f, 0.4f), new Color(0.88f, 0.55f, 0.35f), new Color(0.25f, 0.55f, 0.5f), new Color(0.2f, 0.45f, 0.7f), new Color(0.35f, 0.1f, 0.08f) },   // Teotihuacan: rojo
        new[] { new Color(0.66f, 0.48f, 0.26f), new Color(0.35f, 0.42f, 0.25f), new Color(0.72f, 0.5f, 0.32f), new Color(0.3f, 0.45f, 0.65f), new Color(0.8f, 0.25f, 0.2f), new Color(0.25f, 0.18f, 0.1f) },     // Ajanta: ocre, verde, lapislázuli
        new[] { new Color(0.38f, 0.58f, 0.52f), new Color(0.6f, 0.2f, 0.18f), new Color(0.88f, 0.75f, 0.62f), new Color(0.72f, 0.22f, 0.2f), new Color(0.25f, 0.35f, 0.65f), new Color(0.2f, 0.15f, 0.12f) },   // Dunhuang: verde, rojo
    };

    static void PaintRegister(Batch b, int w, int m, int r, int culture, int seed)
    {
        Color[] pal = Palettes[culture];
        Vector3 N = Sanctuary3Rule.Nave;
        Quaternion q = Quaternion.LookRotation(Sanctuary3Rule.WallInward(w));
        Rect rect = Sanctuary3Rule.RegisterRect(m, r);
        var rnd = new System.Random(1000 + seed);
        // Lo que dibuja una caja en el registro: (a lo largo, alto) del centro, (ancho, alto) y cuánto sale del muro.
        void P(float along, float y, float sw, float sh, float out0, Color c, float roll = 0f)
            => b.Box(N + Sanctuary3Rule.WallPoint(w, along, y, out0), new Vector3(sw, sh, 0.4f), q * Quaternion.Euler(0f, 0f, roll), c);
        float L = rect.xMin, B = rect.yMin, Wd = rect.width, Ht = rect.height;
        P(L + Wd * 0.5f, B + Ht * 0.5f, Wd, Ht, 0.6f, pal[0]);                         // fondo
        P(L + Wd * 0.5f, B + Ht - 0.8f, Wd, 1.6f, 0.9f, pal[1]);                       // friso de arriba
        P(L + Wd * 0.5f, B + 0.8f, Wd, 1.6f, 0.9f, pal[1]);                            // línea de suelo
        float g = B + 1.6f;   // suelo de las figuras

        // Una figura de pie o sentada, de perfil: piernas, cuerpo, brazo, cabeza (y lo que la distingue).
        void Figure(float x, float h, bool seated, bool animalHead, bool headdress, Color skin, Color cloth)
        {
            float u = h / 10f;
            if (seated)
            {
                P(x, g + 2f * u, 3f * u, 4f * u, 1.0f, pal[5]);                           // asiento
                P(x + 1.2f * u, g + 4.4f * u, 4f * u, 1.4f * u, 1.1f, cloth);              // muslos
                P(x + 3f * u, g + 2.2f * u, 1.1f * u, 4.4f * u, 1.1f, skin);               // piernas
                P(x, g + 7.2f * u, 2.6f * u, 4.6f * u, 1.1f, cloth);                       // cuerpo
                P(x + 1.6f * u, g + 7.4f * u, 3f * u, 0.9f * u, 1.2f, skin, -20f);         // brazo
                P(x, g + 10.4f * u, 1.8f * u, 1.9f * u, 1.1f, skin);                       // cabeza
            }
            else
            {
                P(x - 0.6f * u, g + 2.5f * u, 0.9f * u, 5f * u, 1.0f, skin);               // piernas en paso
                P(x + 0.9f * u, g + 2.5f * u, 0.9f * u, 5f * u, 1.0f, skin, 8f);
                P(x, g + 6.5f * u, 2.4f * u, 3.6f * u, 1.1f, cloth);                       // faldellín / túnica
                P(x, g + 8.6f * u, 2f * u, 2.2f * u, 1.1f, skin);                          // torso
                P(x + 1.4f * u, g + 7.6f * u, 0.8f * u, 3.4f * u, 1.2f, skin, 25f);        // brazo
                if (animalHead) { P(x, g + 10.6f * u, 1.7f * u, 1.8f * u, 1.1f, pal[4]); P(x + 1.6f * u, g + 10.4f * u, 1.8f * u, 0.8f * u, 1.15f, pal[4]); }   // cabeza de animal (hocico)
                else P(x, g + 10.6f * u, 1.6f * u, 1.8f * u, 1.1f, skin);
                if (headdress) for (int k = 0; k < 4; k++) P(x - 0.8f * u + k * 0.6f * u, g + 12.6f * u + (k % 2) * 0.6f * u, 0.4f * u, 2.6f * u, 1.15f, pal[4], -30f + k * 20f);   // penacho
            }
        }
        void Quadruped(float x, float h, Color c)   // jaguar, coyote, ciervo, buey, camello
        {
            float u = h / 6f;
            P(x, g + 3.2f * u, 6f * u, 2.2f * u, 1.1f, c);
            for (int k = 0; k < 4; k++) P(x - 2.4f * u + k * 1.6f * u, g + 1.1f * u, 0.6f * u, 2.2f * u, 1.0f, c);
            P(x + 3.6f * u, g + 4.2f * u, 1.8f * u, 1.6f * u, 1.15f, c);
            P(x - 3.4f * u, g + 3.6f * u, 1.6f * u, 0.4f * u, 1.0f, c, 30f);
        }

        switch (culture)
        {
            case 0:   // EGIPTO: figuras de perfil (dioses con cabeza de animal), columnas de jeroglíficos entre ellas, línea de signos arriba
                for (int k = 0; k < 8; k++)
                {
                    float x = L + 10f + k * 19f;
                    Figure(x, 26f, false, k % 3 == 1, false, pal[2], pal[3]);
                    for (int s = 0; s < 6; s++) P(x + 9f, g + 4f + s * 4.2f, 2.2f, 2.2f + (s % 2), 1.1f, s % 3 == 0 ? pal[5] : pal[4]);   // columna de signos (Gardiner)
                }
                for (float x = L + 3f; x < L + Wd - 2f; x += 3.2f) P(x, B + Ht - 3.6f, 2f, 2.2f, 1.1f, pal[5]);   // línea de jeroglíficos
                break;
            case 1:   // GRECIA: los olímpicos sentados (registros de arriba) o la procesión con jinetes y vacas (los de abajo), relieve de mármol
                if (r < 2) for (int k = 0; k < 6; k++) Figure(L + 14f + k * 26f, 24f, true, false, false, pal[2], pal[3]);
                else
                    for (int k = 0; k < 9; k++)
                    {
                        float x = L + 9f + k * 17.5f;
                        if (k % 3 == 2) Quadruped(x, 14f, pal[3]); else Figure(x, 24f, false, false, false, pal[2], pal[3]);
                    }
                break;
            case 2:   // CHINA SONG (Qingming): el río con barcos, el Puente Arco Iris, la puerta y la multitud, en tinta y color suave
                P(L + Wd * 0.5f, g + 4f, Wd, 6f, 0.8f, pal[3]);                                                  // el río Bian
                for (int k = 0; k < 4; k++) { float x = L + 18f + k * 38f; P(x, g + 6.5f, 18f, 3f, 1.0f, pal[4]); P(x, g + 14f, 0.7f, 12f, 1.05f, pal[5]); }   // barcos y mástiles
                if (r == 1 || (seed % 3) == 0) for (int s = 0; s < 9; s++) { float t = s / 8f; P(L + Wd * 0.5f - 30f + t * 60f, g + 12f + Mathf.Sin(t * Mathf.PI) * 10f, 8f, 1.6f, 1.1f, pal[1], Mathf.Cos(t * Mathf.PI) * 30f); }   // el puente en arco
                for (int k = 0; k < 22; k++) Figure(L + 4f + k * 7f + (float)rnd.NextDouble() * 2f, 8f + (float)rnd.NextDouble() * 2f, false, false, false, pal[2], k % 2 == 0 ? pal[3] : pal[4]);   // la gente
                for (int k = 0; k < 5; k++) P(L + 8f + k * 34f, B + Ht - 9f, 6f, 10f, 1.0f, pal[1]);              // tejados y sauces
                break;
            case 3:   // BONAMPAK: la corte con capas blancas y penachos de quetzal; inscripción de glifos en bloques
                for (int k = 0; k < 8; k++) Figure(L + 10f + k * 19f, 22f, false, false, true, pal[2], k % 2 == 0 ? pal[3] : pal[1]);
                if (r == 0) for (int s = 0; s < 14; s++) P(L + 8f + s * 11f, B + Ht - 5f, 4f, 4f, 1.1f, pal[5]);   // la Serie Inicial (bloques de glifos)
                break;
            case 4:   // TEOTIHUACAN: jaguares con caracol, coyotes en red, Tláloc con sus gotas, la gran diosa con el árbol
                for (int k = 0; k < 6; k++)
                {
                    float x = L + 14f + k * 26f;
                    if (k % 2 == 0) Quadruped(x, 16f, k % 4 == 0 ? pal[1] : pal[2]); else Figure(x, 24f, false, false, true, pal[2], pal[3]);
                    for (int d = 0; d < 4; d++) P(x + 10f, g + 6f + d * 5f, 1.2f, 2f, 1.1f, pal[4]);              // gotas de agua de Tláloc
                }
                break;
            case 5:   // AJANTA: el Buda en meditación al centro (padmasana), Padmapani, apsaras; fondo de selva
                Figure(L + Wd * 0.5f, 34f, true, false, false, pal[2], pal[4]);
                P(L + Wd * 0.5f, g + 21f, 9f, 9f, 0.8f, pal[1]);                                                   // aureola
                for (int k = 0; k < 4; k++) Figure(L + 18f + k * 38f + (k >= 2 ? 30f : 0f), 22f, false, false, false, pal[2], pal[3]);
                for (int k = 0; k < 10; k++) P(L + 6f + k * 16f, B + Ht - 6f, 7f, 5f, 0.9f, pal[1]);              // hojas
                break;
            default:   // DUNHUANG: feitian volando con sus cintas, los mil budas en filas
                for (int k = 0; k < 5; k++)
                {
                    float x = L + 16f + k * 32f, y = g + 18f + (k % 2) * 6f;
                    P(x, y, 14f, 3f, 1.1f, pal[2], 8f);                                                            // cuerpo tendido, volando
                    P(x + 8f, y + 1f, 2.6f, 2.6f, 1.15f, pal[2]);                                                    // cabeza
                    for (int s = 0; s < 4; s++) P(x - 10f - s * 4f, y + Mathf.Sin(s) * 3f, 5f, 1.2f, 1.1f, s % 2 == 0 ? pal[3] : pal[4], 20f - s * 15f);   // cintas
                }
                for (int k = 0; k < 16; k++) P(L + 5f + k * 10f, g + 4f, 3.6f, 5f, 1.0f, k % 2 == 0 ? pal[3] : pal[4]);   // fila de budas
                break;
        }
    }

    /// <summary>
    /// keepOut de los murales (CodeShip <c>wallArt(keepOut)</c>): apaga cada registro que toca un piso del muro (de su suelo a 8 m encima)
    /// y reparte las escenas de su cultura entre los registros que quedan; lo guarda en <see cref="Sanctuary3Site"/>. Lo llaman la nave y los pisos.
    /// </summary>
    static void ApplyMuralKeepOut(Transform site)
    {
        if (site == null) return;
        Sanctuary3Site s = site.GetComponent<Sanctuary3Site>();
        Transform murals = site.Find(Sanctuary3Rule.PartNave + "/Murales");
        var floors = site.GetComponentsInChildren<Sanctuary3WallFloor>(true);
        var kept = new bool[Sanctuary3Rule.RegisterCount];
        int off = 0;
        for (int w = 0; w < 4; w++)
            for (int m = 0; m < Sanctuary3Rule.MuralsPerWall; m++)
                for (int r = 0; r < Sanctuary3Rule.Registers; r++)
                {
                    int idx = Sanctuary3Rule.RegisterIndex(w, m, r);
                    Rect rr = Sanctuary3Rule.RegisterRect(m, r);
                    kept[idx] = !floors.Any(f => f.wall == w && f.WallRect.Overlaps(rr));
                    if (!kept[idx]) off++;
                    if (murals != null)
                    {
                        Transform reg = murals.Cast<Transform>().FirstOrDefault(t => t.name.StartsWith($"Registro_{idx:00}_"));
                        if (reg != null) reg.gameObject.SetActive(kept[idx]);
                    }
                }
        if (s != null) { s.registerKept = kept; s.registerScenes = Sanctuary3Rule.DistributeScenes(kept); }
        if (off > 0) Debug.Log($"[S3] Murales: {off} registros ceden su sitio a los pisos del muro; sus escenas pasan a otros de su cultura.");
    }
}
