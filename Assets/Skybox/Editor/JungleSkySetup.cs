using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

// Menu: Jungle Cafe > Set Up Skybox In Open Scene
// Fixes the sky textures' import settings, creates the sky material, makes it the scene's skybox
// and adds a "Sky Controller" linked to the FiveMinuteClock. Safe to run again.
public static class JungleSkySetup
{
    private const string Folder = "Assets/Skybox";
    private const string MaterialPath = Folder + "/JungleSky.mat";
    private const string ControllerName = "Sky Controller";

    [MenuItem("Jungle Cafe/Set Up Skybox In Open Scene")]
    public static void SetUpSkybox()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Jungle Cafe", "Stop Play mode first.", "OK");
            return;
        }

        Shader shader = Shader.Find("JungleCafe/PixelSky");
        if (shader == null)
        {
            EditorUtility.DisplayDialog("Jungle Cafe", "Couldn't find the JungleCafe/PixelSky shader. Check that Assets/Skybox/PixelSky.shader imported without errors.", "OK");
            return;
        }

        Material mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, MaterialPath);
        }
        else if (mat.shader != shader)
        {
            mat.shader = shader;
        }

        mat.SetTexture("_SunTex", LoadPixelTexture("Sky_Sun"));
        mat.SetTexture("_MoonTex", LoadPixelTexture("Sky_Moon"));
        mat.SetTexture("_StarTex", LoadPixelTexture("Sky_Stars"));
        mat.SetTexture("_CloudTex", LoadPixelTexture("Sky_Clouds"));
        mat.SetTexture("_TreeTex", LoadPixelTexture("Sky_Treeline"));
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();

        RenderSettings.skybox = mat;

        GameObject go = GameObject.Find(ControllerName);
        if (go == null)
        {
            go = new GameObject(ControllerName);
            Undo.RegisterCreatedObjectUndo(go, "Create Sky Controller");
        }
        JungleSkyController sky = go.GetComponent<JungleSkyController>();
        if (sky == null) sky = Undo.AddComponent<JungleSkyController>(go);

        sky.skyMaterial = mat;
        if (sky.clock == null) sky.clock = Object.FindFirstObjectByType<FiveMinuteClock>();
        if (sky.sunLight == null) sky.sunLight = FindDirectionalLight();

        Camera cam = Camera.main;
        string note = "";
        if (cam != null)
        {
            if (cam.clearFlags != CameraClearFlags.Skybox)
            {
                Undo.RecordObject(cam, "Camera Background To Skybox");
                cam.clearFlags = CameraClearFlags.Skybox;
            }
            sky.arcYaw = cam.transform.eulerAngles.y;
            note += "\nThe sun's arc is centred on where the main camera currently faces (Arc Yaw).";
        }
        if (sky.clock == null) note += "\nNo FiveMinuteClock found in this scene - drag one onto the Sky Controller's Clock field.";

        sky.Apply(sky.previewTime);
        EditorUtility.SetDirty(sky);
        EditorSceneManager.MarkSceneDirty(go.scene);
        Selection.activeGameObject = go;

        EditorUtility.DisplayDialog("Jungle Cafe", "Skybox is set up. Drag Preview Time on the Sky Controller to scrub through the day." + note, "OK");
    }

    private static Texture2D LoadPixelTexture(string name)
    {
        string path = Folder + "/Textures/" + name + ".png";
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("Jungle Cafe skybox: missing texture " + path);
            return null;
        }

        importer.textureType = TextureImporterType.Default;
        importer.sRGBTexture = true;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 4096;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Light FindDirectionalLight()
    {
        if (RenderSettings.sun != null) return RenderSettings.sun;
        foreach (Light light in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (light.type == LightType.Directional) return light;
        }
        return null;
    }
}
