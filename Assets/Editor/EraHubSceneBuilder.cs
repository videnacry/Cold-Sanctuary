using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// SALA DE ERAS (Berón, 2026-10-23: «una escena que tenga cada área y era existentes y pobladas, así puedo ir allí y
/// verificar cada área/era»). Assets/Scenes/Sala_de_Eras.unity: una fila de PORTALES, uno por microcosmos, ordenados del
/// más antiguo al más reciente (Eras.OfMicrocosmos), cada uno con su año, su lugar, su bioma y su historia. Se recorre con
/// el explorador (GalleryExplorer); al cruzar un portal se entra en ese microcosmos y su portal de salida devuelve aquí.
/// </summary>
public static class EraHubSceneBuilder
{
    const string ScenePath = "Assets/Scenes/Sala_de_Eras.unity";
    static readonly Vector3 Origin = new Vector3(-9000f, 0f, -9000f);   // lejos de todos los microcosmos (se cargan encima, en aditivo)

    // (escena, nombre del microcosmos en Eras/MicroBiome, historia)
    internal static readonly (string scene, string display, string story)[] All =
    {
        ("Microcosmos_Scene0_SakshiRio", "Sakshi (el río)", "el origen de Sakshi (el microcosmos de la Sala de Yoga)"),
        ("Microcosmos_Scene1_Ambrosio", "Ambrosio (nivel 1)", "Ambrosio: el nivel 1 del microcosmos"),
        ("Microcosmos_Hospital", "Hospital", "Ambrosio, antes del fuego"),
        ("MobWorld_Mesopotamia", "Mesopotamia", "la ciudad-insecto del amanecer de Mesopotamia"),
        ("Microcosmos_Cocina", "Cocina", "la era del fuego: las reencarnaciones"),
        ("Microcosmos_Textil", "Estudio Textil", "una tribu (Estudio Textil)"),
        ("Microcosmos_Mecanica", "Mecánica", "una tribu (Mecánica)"),
        ("Microcosmos_Huerto", "Huerto", "La Sembradora: los primeros cultivos"),
        ("Microcosmos_Egina", "Egina", "Éaco, Zeus y los mirmidones"),
        ("Microcosmos_Buda", "Kapilavastu", "Siddhārtha y los cuatro encuentros"),
        ("Microcosmos_Eratostenes", "Alejandría", "Eratóstenes mide la Tierra"),
        ("Microcosmos_Patanjali", "Patanjali", "Patanjali y los ocho miembros del yoga"),
        ("Microcosmos_Nightingale", "Escútari", "Florence Nightingale"),
        ("Microcosmos_Wright", "Dayton", "los hermanos Wright"),
        ("Microcosmos_PlantaAtomica", "Planta Atómica", "Newton, Curie y Einstein"),
        ("Microcosmos_Tregua1914", "Tregua 1914", "la tregua de Navidad"),
        ("Microcosmos_BruceLee", "Bruce Lee", "Bruce Lee: del Wing Chun al Jeet Kune Do (sé agua)"),
        ("Microcosmos_Pakal", "Palenque", "Pakal de Palenque: el rey que renace como el maíz (683)"),
        // Los microcosmos griegos (docs/microcosmos/microcosmos-grecia.md)
        (GreekMicrocosmos.Academia, "Academia", "La Academia de Platón (360 a. C.)"),
        (GreekMicrocosmos.Republica, "Calípolis", "La República de Platón: Calípolis"),
        (GreekMicrocosmos.Liceo, "Liceo", "El Liceo de Aristóteles y la Ética (330 a. C.)"),
        // La tanda 3 (docs/microcosmos/microcosmos-historias-3.md)
        ("Microcosmos_EloyAlfaro", "Chimbacalle", "Eloy Alfaro y el tren de Guayaquil a Quito (1908)"),
        ("Microcosmos_Galvarino", "Lagunillas", "Galvarino vuelve con su gente (1557)"),
        ("Microcosmos_Atahualpa", "Cajamarca", "Atahualpa y los incas: cómo vivían (1532)"),
        ("Microcosmos_GranLeyDeLaPaz", "Onondaga", "La Gran Ley de la Paz de los Haudenosaunee"),
        ("Microcosmos_Cleopatra", "Alejandría de Cleopatra", "Cleopatra y los años sin crecida (42 a. C.)"),
        ("Microcosmos_Langley", "Langley", "Johnson, Vaughan y Jackson: las calculadoras de Langley (1962)"),
        ("Microcosmos_Beethoven", "Viena 1824", "Beethoven y el estreno de la Novena (1824)"),
        ("Microcosmos_Descartes", "Leiden", "Descartes y el Discurso del método (1637)"),
        ("Microcosmos_CheGuevara", "San Pablo", "Ernesto Guevara y Alberto Granado en San Pablo (1952)"),
        ("Microcosmos_PedroSanchez", "Madrid 2018", "Pedro Sánchez y la moción de censura de 2018"),
        ("Microcosmos_Lincoln", "Gettysburg", "Lincoln en Gettysburg (1863)"),
        ("Microcosmos_Hazanas", "Feria de las Hazañas", "Grandes hazañas de presidentes"),
        ("Microcosmos_Sadhguru", "Velliangiri", "Sadhguru y el Dhyanalinga (1999)"),
        ("Microcosmos_ElonMusk", "Hawthorne", "Elon Musk y el cuarto Falcon 1 (2008)"),
        ("Microcosmos_ElonMuskOmelek", "Omelek", "Elon Musk y el Falcon 1: el lanzamiento desde Omelek (2008)"),
        ("Microcosmos_Goku", "Aldea de la montaña", "Goku en la aldea de la montaña (homenaje)"),
        ("Microcosmos_BillGates", "Albuquerque", "Bill Gates, Paul Allen y el BASIC del Altair (1975)"),
        ("Microcosmos_WarrenBuffett", "Omaha", "Warren Buffett y la señora B (1983)"),
        ("Microcosmos_MacKenzieScott", "Prairie View", "MacKenzie Scott y Prairie View A&M (2020)"),
        ("Microcosmos_IbrahimTraore", "Uagadugú", "Uagadugú 2024: tractores para los productores"),
        ("Microcosmos_GrandesCanciones", "Grandes aportes de las canciones", "Grandes aportes de las canciones"),
        ("Microcosmos_PublicEnemy", "Long Island", "Public Enemy en Long Island (1989)"),
        ("Microcosmos_U2", "Belfast", "U2 y el concierto del Sí (Belfast, 1998)"),
        ("Microcosmos_Wailers", "Kingston", "Bob Marley y los Wailers: el One Love Peace Concert (1978)"),
        ("Microcosmos_Blackpink", "Seúl", "BLACKPINK: las aprendizas de Seúl (2016)"),
        ("Microcosmos_MichaelJackson", "Gary", "Los Jackson en Gary: el primer concurso (1966)"),
        ("Microcosmos_JohnLennon", "Montreal", "John Lennon y Yoko Ono: el Bed-In de Montreal (1969)"),
        ("Microcosmos_BadBunny", "Vega Baja", "Bad Bunny en Vega Baja (2016)"),
        ("Microcosmos_Shakira", "Barranquilla", "Shakira y el colegio de La Playa (2009)"),
        ("Microcosmos_IrenaSendler", "Irena Sendler", "Irena Sendler y los niños del gueto"),
        ("Microcosmos_LeChambon", "Le Chambon-sur-Lignon", "el pueblo que escondió a miles"),
        ("Microcosmos_Pitagoras", "Crotona", "Pitágoras y la escuela de Crotona"),
        ("Microcosmos_Herodoto", "Menfis", "Heródoto en Egipto"),
        ("Microcosmos_AlJuarismi", "Bagdad", "al-Juarismi y la Casa de la Sabiduría"),
        ("Microcosmos_Newton", "Woolsthorpe", "Newton en Woolsthorpe"),
        ("Microcosmos_Jenner", "Berkeley", "Edward Jenner y la vacuna"),
        ("Microcosmos_Bolivar", "Angostura", "Simón Bolívar en Angostura"),
        ("Microcosmos_Nietzsche", "Sils Maria", "Nietzsche en Sils Maria"),
        ("Microcosmos_Curie", "París 1898", "Marie y Pierre Curie"),
        ("Microcosmos_Tesla", "Colorado Springs", "Nikola Tesla en Colorado Springs"),
        ("Microcosmos_Einstein", "Berna", "Albert Einstein en Berna"),
        ("Microcosmos_Patterson", "Pasadena", "Clair C. Patterson y el plomo"),
        ("Microcosmos_Chernobil", "Chernóbil", "Ananenko y su escuadrón en Chernóbil"),
    };

    [MenuItem("Tools/Cold Sanctuary/Build Sala de Eras (portales a cada microcosmos)")]
    public static void Build()
    {
        MicrocosmosAreaSceneBuilder.DropUntitled();
        Scene prev = EditorSceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var root = new GameObject("Sala_de_Eras").transform; root.position = Origin;
        var sun = new GameObject("Sol").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.SetParent(root, false); sun.transform.rotation = Quaternion.Euler(45f, 150f, 0f);

        var list = new List<(string scene, string display, string story, int year, string place)>();
        foreach (var (sc, d, st) in All)
        {
            if (!System.IO.File.Exists($"Assets/Scenes/{sc}.unity")) { Debug.LogWarning($"[Eras] falta {sc}"); continue; }
            var e = Eras.OfMicrocosmos(d);
            list.Add((sc, d, st, e.HasValue ? e.Value.year : Eras.Present, e.HasValue ? e.Value.place : d));
        }
        list.Sort((a, b) => a.year.CompareTo(b.year));

        const float step = 7f;
        float len = list.Count * step + 10f;
        Box(root, "Suelo", new Vector3(len * 0.5f - 5f, -0.05f, 0f), new Vector3(len, 0.1f, 16f), new Color(0.6f, 0.58f, 0.55f), true);
        Box(root, "Linea_del_tiempo", new Vector3(len * 0.5f - 5f, 0.02f, -3f), new Vector3(len, 0.02f, 0.3f), new Color(0.25f, 0.25f, 0.3f), false);
        for (int i = 0; i < list.Count; i++)
        {
            var it = list[i];
            float x = i * step;
            Transform p = Box(root, $"Portal_{it.display}", new Vector3(x, 1.6f, 2f), new Vector3(3f, 3.2f, 0.3f), Tint(it.year), true);
            EraPortal ep = p.gameObject.AddComponent<EraPortal>(); ep.scene = it.scene; ep.label = it.display;
            p.localRotation = Quaternion.Euler(0f, 180f, 0f);   // de cara al explorador (−Z)
            Box(root, "Marco", new Vector3(x, 3.4f, 2f), new Vector3(3.4f, 0.3f, 0.4f), new Color(0.3f, 0.28f, 0.25f), false);
            var bio = MicroBiome.For(it.display);
            Text(root, $"{Eras.Format(it.year)}\n{it.place}\n<{it.story}>" + (bio != null ? $"\n{bio.title}" : ""), new Vector3(x, 4.6f, 2f), 0.07f);
            Text(root, Eras.Format(it.year), new Vector3(x, 0.05f, -3.6f), 0.06f).localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        GalleryExplorer.Spawn(Origin + new Vector3(0f, 0.1f, -8f), 0f);
        Debug.Log($"[Eras] Sala de Eras: {list.Count} portales del {Eras.Format(list[0].year)} al {Eras.Format(list[list.Count - 1].year)} → {ScenePath}");

        EditorSceneManager.SaveScene(scene, ScenePath);
        // Fuera de la lista las escenas de antes del hospital que ya no genera nadie (los archivos se quedan).
        var bs = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        bs.RemoveAll(s => s.path == "Assets/Scenes/Microcosmos_Enfermeria.unity" || s.path == "Assets/Scenes/Microcosmos_Veterinaria.unity");
        if (!bs.Exists(s => s.path == ScenePath)) bs.Add(new EditorBuildSettingsScene(ScenePath, true));
        EditorBuildSettings.scenes = bs.ToArray();
        AssetDatabase.SaveAssets();   // que la lista quede escrita en ProjectSettings ya
        EditorSceneManager.CloseScene(scene, removeScene: true);
        if (prev.IsValid()) SceneManager.SetActiveScene(prev);
    }

    static Color Tint(int year) => year < -10000 ? new Color(0.45f, 0.35f, 0.25f) : year < 0 ? new Color(0.75f, 0.6f, 0.35f) : year < 1900 ? new Color(0.5f, 0.6f, 0.75f) : new Color(0.55f, 0.65f, 0.55f);

    static Transform Box(Transform parent, string name, Vector3 local, Vector3 size, Color c, bool solid)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = local; g.transform.localScale = size;
        if (!solid) Object.DestroyImmediate(g.GetComponent<Collider>());
        g.GetComponent<Renderer>().sharedMaterial = KitchenProps.Mat(c);
        return g.transform;
    }

    static Transform Text(Transform parent, string text, Vector3 local, float size)
    {
        var go = new GameObject("Cartel"); go.transform.SetParent(parent, false); go.transform.localPosition = local;
        TextMesh tm = go.AddComponent<TextMesh>(); tm.text = text; tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center;
        tm.characterSize = size; tm.fontSize = 40; tm.color = Color.black;
        tm.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (tm.font != null) go.GetComponent<MeshRenderer>().sharedMaterial = tm.font.material;
        return go.transform;
    }
}
