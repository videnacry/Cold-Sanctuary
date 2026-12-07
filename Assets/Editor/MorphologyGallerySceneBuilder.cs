using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// GALERÍA DE MORFOLOGÍA Y CONDUCTAS (lote M7, PB-171; docs/sistemas/morfologia-especies.md). Escena propia,
/// Assets/Scenes/Galeria_Morfologia.unity: un suelo, sol, cámara y la galería (MorphGallery), que en Play enseña cada
/// especie de la librería (s1 y s3, con sus fases) con sus gestos y sus conductas, con filtros y ficha. Se monta lejos del
/// mundo (6000, 0, −6000), como la de insectos-humanos (InsectGallerySceneBuilder, que sigue para el microcosmos: M8).
/// </summary>
public static class MorphologyGallerySceneBuilder
{
    const string ScenePath = "Assets/Scenes/Galeria_Morfologia.unity";
    static readonly Vector3 Origin = new Vector3(6000f, 0f, -6000f);

    [MenuItem("Tools/Cold Sanctuary/Build Galería de morfología")]
    public static void Build()
    {
        MicrocosmosAreaSceneBuilder.DropUntitled();
        Scene prev = EditorSceneManager.GetActiveScene();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
        SceneManager.SetActiveScene(scene);
        var root = new GameObject("Galeria_Morfologia").transform;
        root.position = Origin;
        var sun = new GameObject("Sol").AddComponent<Light>(); sun.type = LightType.Directional; sun.transform.SetParent(root, false); sun.transform.rotation = Quaternion.Euler(45f, 150f, 0f);
        var floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = "Suelo"; floor.transform.SetParent(root, false);
        floor.transform.localPosition = new Vector3(0f, -0.06f, 0f); floor.transform.localScale = new Vector3(60f, 0.1f, 60f);
        floor.GetComponent<Renderer>().sharedMaterial = CubeCreature.Mat(new Color(0.36f, 0.38f, 0.4f));
        var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
        var cam = camGo.AddComponent<Camera>(); cam.fieldOfView = 45f; cam.nearClipPlane = 0.02f; cam.farClipPlane = 800f;
        cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.68f, 0.8f);
        camGo.transform.position = Origin + new Vector3(4f, 2f, -5f); camGo.transform.LookAt(Origin + Vector3.up);
        var stage = new GameObject("Galeria").transform; stage.SetParent(root, false);
        stage.gameObject.AddComponent<MorphGallery>();
        EditorSceneManager.SaveScene(scene, ScenePath);
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == ScenePath)) { list.Add(new EditorBuildSettingsScene(ScenePath, true)); EditorBuildSettings.scenes = list.ToArray(); AssetDatabase.SaveAssets(); }
        if (prev.IsValid()) SceneManager.SetActiveScene(prev);
        EditorSceneManager.CloseScene(scene, removeScene: true);
        Debug.Log($"[Morfologia] Galería construida en {ScenePath}: {MorphLibrary.All.Count} especies, {MorphBehaviours.All.Count} conductas.");
    }
}
