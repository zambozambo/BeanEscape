using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Only prepares the learning scene; no gameplay algorithms are generated.</summary>
public static class BeanEscapeSetup
{
    private const string ScenePath = "Assets/Scenes/GridPractice.unity";
    private const int Size = 20;

    [MenuItem("Bean Escape/Prepare first learning scene")]
    public static void CreateAndVerify()
    {
        if (File.Exists(ScenePath))
            throw new InvalidOperationException("The learning scene already exists. Refusing to overwrite student work.");

        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Materials");
        AssetDatabase.Refresh();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Material lightTile = MaterialAsset("TileLight", new Color(0.84f, 0.77f, 0.64f));
        Material darkTile = MaterialAsset("TileDark", new Color(0.74f, 0.66f, 0.53f));
        Material border = MaterialAsset("Border", new Color(0.32f, 0.23f, 0.17f));
        Material playerMaterial = MaterialAsset("PlayerBlue", new Color(0.12f, 0.49f, 0.68f), true);
        Material originMaterial = MaterialAsset("Origin", new Color(0.34f, 0.56f, 0.35f));

        Transform board = new GameObject("Board_20x20").transform;
        for (int z = 0; z < Size; z++)
        for (int x = 0; x < Size; x++)
            Cube("Cell_" + x + "_" + z, new Vector3(x, -0.08f, z),
                new Vector3(0.97f, 0.12f, 0.97f),
                x == 0 && z == 0 ? originMaterial : ((x + z) % 2 == 0 ? lightTile : darkTile), board);

        Transform frame = new GameObject("Boundary_visual_only").transform;
        Cube("West", new Vector3(-0.7f, -0.04f, 9.5f), new Vector3(0.35f, 0.22f, 20.75f), border, frame);
        Cube("East", new Vector3(19.7f, -0.04f, 9.5f), new Vector3(0.35f, 0.22f, 20.75f), border, frame);
        Cube("South", new Vector3(9.5f, -0.04f, -0.7f), new Vector3(20.75f, 0.22f, 0.35f), border, frame);
        Cube("North", new Vector3(9.5f, -0.04f, 19.7f), new Vector3(20.75f, 0.22f, 0.35f), border, frame);

        GameObject player = new GameObject("Player");
        player.transform.position = new Vector3(10f, 0f, 10f);
        player.AddComponent<PlayerGridMovement>();
        Cube("Visual", new Vector3(10f, 0.45f, 10f), new Vector3(0.64f, 0.8f, 0.64f),
            playerMaterial, player.transform);

        GameObject cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        Camera camera = cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        camera.transform.position = new Vector3(9.5f, 27f, -9f);
        camera.transform.LookAt(new Vector3(9.5f, 0f, 9.5f));
        camera.orthographic = true;
        camera.orthographicSize = 12.9f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 100f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(0.14f, 0.16f, 0.18f);

        Light light = new GameObject("Directional Light").AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.25f;
        light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        RenderSettings.ambientLight = new Color(0.65f, 0.65f, 0.65f);
        PlayerSettings.companyName = "Student Project";
        PlayerSettings.productName = "Bean Escape - Grid Practice";
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();

        Selection.activeGameObject = player;
        Verify();
        Debug.Log("BEAN_ESCAPE_SETUP_OK: scene saved; movement deliberately remains a student exercise.");
    }

    [MenuItem("Bean Escape/Verify learning scene")]
    public static void Verify()
    {
        if (SceneManager.GetActiveScene().path != ScenePath)
            EditorSceneManager.OpenScene(ScenePath);

        GameObject board = GameObject.Find("Board_20x20");
        GameObject player = GameObject.Find("Player");
        if (board == null || (board.transform.Find("BoardSurface_Continuous") == null && board.transform.childCount != Size * Size))
            throw new InvalidOperationException("Expected a continuous board surface or 400 legacy visual grid cells.");
        if (player == null || player.GetComponent<PlayerGridMovement>() == null)
            throw new InvalidOperationException("Player or learning script is missing.");
        if (player.transform.position != new Vector3(10f, 0f, 10f))
            throw new InvalidOperationException("Player must start at grid (10,10).");
        if (Object.FindObjectsByType<Collider>(FindObjectsSortMode.None).Length != 0)
            throw new InvalidOperationException("The learning scene should not depend on physics colliders.");
        if (Camera.main == null || !Camera.main.orthographic)
            throw new InvalidOperationException("Orthographic main camera is missing.");

        string report = "{\n  \"unityVersion\": \"" + Application.unityVersion + "\",\n" +
            "  \"scene\": \"" + ScenePath + "\",\n  \"gridCells\": 400,\n" +
            "  \"playerAtInitialCell\": true,\n  \"physicsColliders\": 0,\n" +
            "  \"movementImplemented\": false,\n  \"status\": \"scene-ready\"\n}";
        Directory.CreateDirectory("../Logs");
        File.WriteAllText("../Logs/Unity-scene-verification.json", report);
        Debug.Log("BEAN_ESCAPE_VERIFY_OK");
    }

    public static void RenderPreview()
    {
        Verify();
        Camera camera = Camera.main;
        var target = new RenderTexture(1440, 1000, 24);
        RenderTexture previous = RenderTexture.active;
        var image = new Texture2D(1440, 1000, TextureFormat.RGB24, false);
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, 1440, 1000), 0, 0);
            image.Apply();
            Directory.CreateDirectory("../Preview");
            File.WriteAllBytes("../Preview/GridPractice.png", image.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            target.Release();
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(image);
        }
        Debug.Log("BEAN_ESCAPE_PREVIEW_OK");
    }

    public static void OpenForLearning()
    {
        EditorSceneManager.OpenScene(ScenePath);
        Selection.activeGameObject = GameObject.Find("Player");
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        Debug.Log("BEAN_ESCAPE_EDITOR_READY: open PlayerGridMovement.cs to begin the input exercise.");
    }

    private static Material MaterialAsset(string name, Color color, bool lit = false)
    {
        string path = "Assets/Materials/" + name + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;
        Shader shader = Shader.Find(lit ? "Universal Render Pipeline/Lit" : "Universal Render Pipeline/Unlit");
        if (shader == null) throw new InvalidOperationException("URP shader not found.");
        var material = new Material(shader) { color = color };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static GameObject Cube(string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name;
        cube.transform.SetParent(parent, true);
        cube.transform.position = position;
        cube.transform.localScale = scale;
        cube.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(cube.GetComponent<Collider>());
        return cube;
    }
}
