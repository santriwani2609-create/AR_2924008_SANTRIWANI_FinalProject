using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.XR.ARSubsystems;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public static class UASSetup
{
    const string Source = "Assets/Scenes/pertemuan_12.unity";
    const string Target = "Assets/Scenes/UAS_Motherboard.unity";
    const string Dir = "Assets/UAS/";

    [MenuItem("UAS/Buat Scene UAS_Motherboard")]
    static void Build()
    {
        var obj = AssetDatabase.LoadAssetAtPath<GameObject>(Dir + "Models/Motherboard_Baru.obj");
        if (obj == null)
        {
            Debug.LogError("Motherboard_Baru.obj belum ada di Assets/UAS/Models");
            return;
        }

        if (File.Exists(Target) && !EditorUtility.DisplayDialog("UAS", "Scene sudah ada. Timpa?", "Timpa", "Batal")) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        var scene = EditorSceneManager.OpenScene(Source);
        EditorSceneManager.SaveScene(scene, Target);

        // 1. Reference Image Library
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "Marker_Motherboard.png");
        string libraryPath = Dir + "RefLib_Motherboard.asset";
        AssetDatabase.DeleteAsset(libraryPath);
        var library = ScriptableObject.CreateInstance<XRReferenceImageLibrary>();
        AssetDatabase.CreateAsset(library, libraryPath);
        library.Add();
        library.SetName(0, "Marker_Motherboard");
        library.SetTexture(0, texture, false);
        library.SetSpecifySize(0, true);
        library.SetSize(0, new Vector2(0.15f, 0.15f));
        EditorUtility.SetDirty(library);
        AssetDatabase.SaveAssets();

        // 2. Prefab motherboard
        var root = new GameObject("Motherboard_Baru");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(obj);
        model.transform.SetParent(root.transform, false);
        foreach (var renderer in model.GetComponentsInChildren<Renderer>())
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = GetMaterial(materials[i].name);
            renderer.sharedMaterials = materials;
        }
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Dir + "Motherboard_Baru.prefab");
        Object.DestroyImmediate(root);

        // 3. Tracked Image Manager
        var manager = Object.FindAnyObjectByType<ARTrackedImageManager>();
        var serialized = new SerializedObject(manager);
        serialized.FindProperty("m_SerializedLibrary").objectReferenceValue = library;
        serialized.FindProperty("m_TrackedImagePrefab").objectReferenceValue = null;
        serialized.ApplyModifiedProperties();

        // 4. Info Panel
        foreach (var go in scene.GetRootGameObjects())
        foreach (var text in go.GetComponentsInChildren<TMP_Text>(true))
        {
            if (!text.text.Contains("Gedung") && !text.text.Contains("gedung")) continue;
            text.text = text.text.Contains("Arahkan")
                ? "Papan sirkuit utama komputer yang menghubungkan CPU, RAM, penyimpanan, dan perangkat lain, sekaligus menyalurkan daya."
                : "Motherboard";
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = 18;
            text.enableAutoSizing = true;
            EditorUtility.SetDirty(text);
        }

        // 5. MarkerTracker
        var tracker = new GameObject("MarkerTracker").AddComponent<MarkerTracker>();
        tracker.imageManager = manager;
        tracker.prefab = prefab;
        tracker.controller = Object.FindAnyObjectByType<ARObjectController>();
        tracker.panels = new[] { GameObject.Find("InfoPanel"), GameObject.Find("ControlPanel") };

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Target, true) };
        Debug.Log("Scene UAS_Motherboard selesai dibuat.");
    }

    static Material GetMaterial(string name)
    {
        string path = Dir + "Models/Baru_" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;

        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        string html = name switch
        {
            "pcb" => "#146B3A", "gold" => "#D4A937", "silver" => "#B8BEC4", "black" => "#1B1D20",
            "blue" => "#1F5FBF", "red" => "#BE282D", "yellow" => "#EBBE1E", "dark" => "#464A52",
            _ => "#EDEBE0"
        };
        ColorUtility.TryParseHtmlString(html, out var color);
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
}
