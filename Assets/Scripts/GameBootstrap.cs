using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Procedurally builds the whole playable scene: arena, lighting, player, HUD, bots.
// Requires no prefabs or hand-placed scene objects: drop on one empty GameObject in an empty scene.
public class GameBootstrap : MonoBehaviour
{
    [Tooltip("Показывать экранные кнопки (джойстик/огонь) и в редакторе, не только на телефоне.")]
    public bool showTouchControlsInEditor = false;

    static readonly Dictionary<int, Material> materialCache = new Dictionary<int, Material>();

    void Awake()
    {
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;

        RenderSettings.ambientLight = new Color(0.36f, 0.39f, 0.44f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.55f, 0.62f, 0.70f);
        RenderSettings.fogStartDistance = 45f;
        RenderSettings.fogEndDistance = 110f;

        CreateLighting();
        Transform[] playerSpawns;
        Transform[] botSpawns;
        CreateArena(out playerSpawns, out botSpawns);

        // --- Player ---
        var playerGo = new GameObject("Player");
        playerGo.tag = "Player";
        var cc = playerGo.AddComponent<CharacterController>();
        cc.height = 1.8f;
        cc.radius = 0.35f;
        cc.center = new Vector3(0f, 0.9f, 0f);
        cc.stepOffset = 0.35f;
        cc.skinWidth = 0.04f;
        cc.slopeLimit = 45f;
        playerGo.transform.position = playerSpawns[0].position;

        var camGo = new GameObject("PlayerCamera");
        camGo.transform.SetParent(playerGo.transform, false);
        camGo.transform.localPosition = new Vector3(0f, 1.62f, 0f);
        var cam = camGo.AddComponent<Camera>();
        cam.nearClipPlane = 0.05f;
        cam.farClipPlane = 220f;
        cam.fieldOfView = 75f;
        camGo.AddComponent<AudioListener>();

        // HUD object hosts touch input and rendering.
        var hudGo = new GameObject("HUD");
        var touch = hudGo.AddComponent<TouchControls>();
        touch.ShowControls = Application.isMobilePlatform || showTouchControlsInEditor;

        var pc = playerGo.AddComponent<PlayerController>();
        pc.cam = cam;
        pc.touch = touch;

        var weapon = playerGo.AddComponent<Weapon>();
        weapon.cam = cam;
        weapon.controller = pc;
        weapon.touch = touch;
        weapon.Setup();

        var playerHealth = playerGo.AddComponent<PlayerHealth>();

        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.Init(playerGo, pc, playerHealth, weapon, playerSpawns, botSpawns);

        var hud = hudGo.AddComponent<HUD>();
        hud.Init(gm, weapon, playerHealth, touch);

        pc.SetControl(true);
    }

    static Shader FindShader(params string[] names)
    {
        for (int i = 0; i < names.Length; i++)
        {
            var s = Shader.Find(names[i]);
            if (s != null) return s;
        }
        return null;
    }

    public static Material Mat(Color c)
    {
        int key = ((Color32)c).GetHashCode();
        Material cached;
        if (materialCache.TryGetValue(key, out cached) && cached != null) return cached;

        Shader sh = GraphicsSettings.currentRenderPipeline != null
            ? FindShader("Universal Render Pipeline/Lit", "Standard", "Legacy Shaders/Diffuse", "Sprites/Default")
            : FindShader("Standard", "Legacy Shaders/Diffuse", "Sprites/Default");
        var m = new Material(sh);
        m.color = c;
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.08f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        materialCache[key] = m;
        return m;
    }

    static void CreateBox(string name, Vector3 pos, Vector3 scale, Color color, Transform parent)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = Mat(color);
    }

    void CreateLighting()
    {
        var go = new GameObject("Sun");
        var l = go.AddComponent<Light>();
        l.type = LightType.Directional;
        l.color = new Color(1f, 0.96f, 0.88f);
        l.intensity = 1.15f;
        l.shadows = LightShadows.Soft;
        go.transform.rotation = Quaternion.Euler(52f, -35f, 0f);
    }

    void CreateArena(out Transform[] playerSpawns, out Transform[] botSpawns)
    {
        var root = new GameObject("Arena").transform;
        Color wall = new Color(0.55f, 0.52f, 0.46f);

        CreateBox("Floor", new Vector3(0f, -0.5f, 0f), new Vector3(60f, 1f, 60f), new Color(0.42f, 0.44f, 0.40f), root);
        CreateBox("WallN", new Vector3(0f, 2.5f, 30f), new Vector3(60f, 5f, 1f), wall, root);
        CreateBox("WallS", new Vector3(0f, 2.5f, -30f), new Vector3(60f, 5f, 1f), wall, root);
        CreateBox("WallE", new Vector3(30f, 2.5f, 0f), new Vector3(1f, 5f, 60f), wall, root);
        CreateBox("WallW", new Vector3(-30f, 2.5f, 0f), new Vector3(1f, 5f, 60f), wall, root);

        // x, z, width (x), depth (z), height, color index
        float[,] boxes = {
            {   0f,   0f, 2.4f, 2.4f, 2.2f, 0 },
            {   8f,   7f, 6.0f, 1.0f, 1.6f, 1 },
            {  -8f,   7f, 1.0f, 6.0f, 1.6f, 1 },
            {   9f,  -7f, 1.0f, 5.0f, 2.4f, 2 },
            {  -9f,  -7f, 5.0f, 1.0f, 1.4f, 2 },
            {  18f,  13f, 3.0f, 3.0f, 2.2f, 0 },
            { -18f, -13f, 3.0f, 3.0f, 2.2f, 0 },
            {  16f, -17f, 1.0f, 8.0f, 2.6f, 3 },
            { -16f,  17f, 8.0f, 1.0f, 2.6f, 3 },
            {  -2f,  18f, 10.0f, 1.0f, 1.8f, 1 },
            {   2f, -19f, 8.0f, 1.0f, 2.0f, 1 },
            {  21f,  -2f, 2.0f, 2.0f, 3.0f, 2 },
            { -21f,   2f, 2.0f, 2.0f, 3.0f, 2 },
            {  11f,  23f, 4.0f, 1.0f, 1.5f, 0 },
            { -11f, -23f, 4.0f, 1.0f, 1.5f, 0 },
            {  25f,   8f, 1.0f, 7.0f, 2.5f, 3 },
            { -25f,  -8f, 1.0f, 7.0f, 2.5f, 3 },
            {   5f, -10f, 2.0f, 2.0f, 1.2f, 0 },
            {  -5f,  10f, 2.0f, 2.0f, 1.2f, 0 },
            {  14f,   0f, 1.0f, 1.0f, 2.8f, 2 },
            { -14f,   0f, 1.0f, 1.0f, 2.8f, 2 }
        };
        Color[] crateColors = {
            new Color(0.50f, 0.38f, 0.24f),
            new Color(0.36f, 0.42f, 0.50f),
            new Color(0.44f, 0.46f, 0.42f),
            new Color(0.58f, 0.30f, 0.22f)
        };
        for (int i = 0; i < boxes.GetLength(0); i++)
        {
            float x = boxes[i, 0], z = boxes[i, 1], w = boxes[i, 2], d = boxes[i, 3], h = boxes[i, 4];
            int ci = Mathf.Abs((int)boxes[i, 5]) % crateColors.Length;
            CreateBox("Cover_" + i, new Vector3(x, h * 0.5f, z), new Vector3(w, h, d), crateColors[ci], root);
        }

        Vector3[] ps = {
            new Vector3(0f, 0.05f, -25f),
            new Vector3(-8f, 0.05f, -25f),
            new Vector3(8f, 0.05f, -25f)
        };
        playerSpawns = CreateSpawns("PlayerSpawns", ps, root);

        Vector3[] bs = {
            new Vector3(0f, 0.05f, 25f),
            new Vector3(-9f, 0.05f, 25f),
            new Vector3(9f, 0.05f, 25f),
            new Vector3(24f, 0.05f, 18f),
            new Vector3(-24f, 0.05f, 18f),
            new Vector3(22f, 0.05f, -22f),
            new Vector3(-22f, 0.05f, -22f)
        };
        botSpawns = CreateSpawns("BotSpawns", bs, root);
    }

    static Transform[] CreateSpawns(string name, Vector3[] positions, Transform parent)
    {
        var root = new GameObject(name).transform;
        root.SetParent(parent, false);
        var result = new Transform[positions.Length];
        for (int i = 0; i < positions.Length; i++)
        {
            var go = new GameObject(name + "_" + i);
            go.transform.SetParent(root, false);
            go.transform.position = positions[i];
            result[i] = go.transform;
        }
        return result;
    }
}
