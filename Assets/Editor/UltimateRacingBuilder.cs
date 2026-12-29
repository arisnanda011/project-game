using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Menu: Ultimate Racing > 1. Auto Setup.
/// Membangun semua material, 4 prefab mobil, scene MainMenu + Race lengkap dengan UI, lalu mendaftarkannya ke Build Settings.
/// </summary>
public static class UltimateRacingBuilder
{
    static readonly Vector2 C = new Vector2(0.5f, 0.5f);
    static readonly Color Blue = new Color(0.1f, 0.45f, 0.95f, 0.95f);
    static readonly Color Dark = new Color(0.08f, 0.1f, 0.16f, 0.92f);
    static readonly Color Red = new Color(0.9f, 0.2f, 0.2f, 0.95f);
    static readonly Color Green = new Color(0.15f, 0.75f, 0.35f, 0.95f);

    // =====================================================================
    //  MENU
    // =====================================================================
    [MenuItem("Ultimate Racing/1. Auto Setup (Mobil + Scene + UI)")]
    public static void BuildAll()
    {
        if (TMP_Settings.instance == null)
        {
            EditorUtility.DisplayDialog("TextMeshPro belum siap",
                "Impor dulu: Window > TextMeshPro > Import TMP Essential Resources, lalu jalankan menu ini lagi.", "OK");
            EditorApplication.ExecuteMenuItem("Window/TextMeshPro/Import TMP Essential Resources");
            return;
        }

        bool needRestart = EnsureInputHandling();

        Folder("Assets/Materials"); Folder("Assets/Textures"); Folder("Assets/Prefabs"); Folder("Assets/Scenes");

        // ---- Tekstur & material ----
        Texture2D asphalt = Noise("tex_asphalt", new Color(0.16f, 0.16f, 0.18f), new Color(0.26f, 0.26f, 0.28f), 128);
        Texture2D grass = Noise("tex_grass", new Color(0.16f, 0.36f, 0.12f), new Color(0.28f, 0.5f, 0.2f), 128);
        Texture2D bAlb, bEmi;
        BuildingTextures(out bAlb, out bEmi);

        Material roadMat = Mat("Road", Color.white, 0f, 0.35f, asphalt, null, Color.black);
        Material lineMat = Mat("RoadLine", Color.white, 0f, 0.2f, null, null, Color.black);
        Material groundMat = Mat("Ground", Color.white, 0f, 0.05f, grass, null, Color.black);
        Material buildingMat = Mat("Building", Color.white, 0.1f, 0.5f, bAlb, bEmi, Color.black);
        Material trunkMat = Mat("Trunk", new Color(0.33f, 0.2f, 0.1f), 0f, 0.1f, null, null, Color.black);
        Material leafMat = Mat("Leaf", new Color(0.13f, 0.42f, 0.14f), 0f, 0.15f, null, null, Color.black);
        Material poleMat = Mat("Pole", new Color(0.28f, 0.28f, 0.32f), 0.6f, 0.5f, null, null, Color.black);
        Material lampMat = Mat("LampHead", new Color(1f, 0.9f, 0.65f), 0f, 0.3f, null, null, new Color(1f, 0.82f, 0.5f));
        Material gateMat = Mat("Gate", new Color(1f, 0.85f, 0.1f), 0f, 0.4f, null, null, Color.black);
        Material trafficMat = Mat("Traffic", Color.white, 0.5f, 0.7f, null, null, Color.black);
        Material floorMat = Mat("ShowroomFloor", new Color(0.05f, 0.06f, 0.09f), 0.8f, 0.85f, null, null, Color.black);
        Material skyMat = SkyMaterial();

        // ---- Mobil ----
        GameObject[] prefabs = new GameObject[]
        {
            BuildCar("Street Runner", new Color(0.1f, 0.35f, 0.9f), 1300f, 190f, 1.7f, 1300f, false),
            BuildCar("Red Phantom", new Color(0.85f, 0.08f, 0.1f), 1750f, 230f, 1.5f, 1350f, true),
            BuildCar("Drift King", new Color(1f, 0.5f, 0.05f), 1450f, 205f, 1.25f, 1250f, true),
            BuildCar("Night Viper", new Color(0.12f, 0.12f, 0.16f), 1600f, 215f, 1.8f, 1300f, false),
        };
        CarController[] carControllers = new CarController[prefabs.Length];
        for (int i = 0; i < prefabs.Length; i++) carControllers[i] = prefabs[i].GetComponent<CarController>();

        // ---- Scene ----
        string menuPath = "Assets/Scenes/MainMenu.unity";
        string racePath = "Assets/Scenes/Race.unity";
        BuildMenuScene(menuPath, carControllers, floorMat, skyMat);
        BuildRaceScene(racePath, carControllers, skyMat, roadMat, lineMat, groundMat, buildingMat, trunkMat, leafMat, poleMat, lampMat, gateMat, trafficMat);

        EditorBuildSettings.scenes = new EditorBuildSettingsScene[]
        {
            new EditorBuildSettingsScene(menuPath, true),
            new EditorBuildSettingsScene(racePath, true)
        };
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.OpenScene(menuPath);

        string msg = "Selesai! Scene MainMenu & Race sudah dibuat dan masuk Build Settings.\nTekan Play di scene MainMenu.";
        if (needRestart) msg += "\n\nPENTING: Active Input Handling diubah ke 'Both'. Restart Unity sekali agar berlaku.";
        EditorUtility.DisplayDialog("Ultimate 3D Car Racing", msg, "OK");
    }

    [MenuItem("Ultimate Racing/2. Build Windows EXE")]
    public static void BuildWindows() { Build(BuildTarget.StandaloneWindows64, "Builds/PC/UltimateCarRacing.exe"); }

    [MenuItem("Ultimate Racing/3. Build Android APK")]
    public static void BuildAndroid()
    {
        PlayerSettings.productName = "Ultimate 3D Car Racing";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.yourstudio.ultimate3dcarracing");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        Build(BuildTarget.Android, "Builds/Android/UltimateCarRacing.apk");
    }

    static void Build(BuildTarget target, string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        BuildPlayerOptions opt = new BuildPlayerOptions();
        opt.scenes = new string[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Race.unity" };
        opt.locationPathName = path;
        opt.target = target;
        opt.options = BuildOptions.None;
        BuildReport report = BuildPipeline.BuildPlayer(opt);
        if (report.summary.result == BuildResult.Succeeded)
            EditorUtility.RevealInFinder(path);
        else
            EditorUtility.DisplayDialog("Build gagal", "Lihat jendela Console. Pastikan modul platform sudah terpasang di Unity Hub.", "OK");
    }

    static bool EnsureInputHandling()
    {
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
        if (assets == null || assets.Length == 0) return false;
        SerializedObject so = new SerializedObject(assets[0]);
        SerializedProperty p = so.FindProperty("activeInputHandler");
        if (p != null && p.intValue != 2)
        {
            p.intValue = 2; // 0 = Old, 1 = New, 2 = Both
            so.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            return true;
        }
        return false;
    }

    // =====================================================================
    //  ASET: folder, tekstur, material
    // =====================================================================
    static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
    }

    static Texture2D SaveTex(Texture2D t, string name)
    {
        string path = "Assets/Textures/" + name + ".png";
        File.WriteAllBytes(path, t.EncodeToPNG());
        Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Texture2D Noise(string name, Color a, Color b, int size)
    {
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true);
        System.Random rnd = new System.Random(name.Length * 31);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float blotch = Mathf.PerlinNoise(x * 0.12f, y * 0.12f);
                float n = (float)rnd.NextDouble();
                t.SetPixel(x, y, Color.Lerp(a, b, Mathf.Clamp01(blotch * 0.6f + n * 0.4f)));
            }
        t.Apply();
        return SaveTex(t, name);
    }

    static void BuildingTextures(out Texture2D albedo, out Texture2D emission)
    {
        int s = 64;
        Texture2D a = new Texture2D(s, s, TextureFormat.RGBA32, true);
        Texture2D e = new Texture2D(s, s, TextureFormat.RGBA32, true);
        System.Random rnd = new System.Random(5);
        Color wall = new Color(0.62f, 0.64f, 0.68f), glass = new Color(0.12f, 0.17f, 0.25f), lit = new Color(1f, 0.82f, 0.5f);
        for (int cy = 0; cy < 4; cy++)
            for (int cx = 0; cx < 4; cx++)
            {
                bool on = rnd.NextDouble() < 0.55;
                for (int py = 0; py < 16; py++)
                    for (int px = 0; px < 16; px++)
                    {
                        bool win = px >= 3 && px <= 12 && py >= 4 && py <= 12;
                        int x = cx * 16 + px, y = cy * 16 + py;
                        a.SetPixel(x, y, win ? (on ? Color.Lerp(glass, lit, 0.5f) : glass) : wall);
                        e.SetPixel(x, y, (win && on) ? lit : Color.black);
                    }
            }
        a.Apply(); e.Apply();
        albedo = SaveTex(a, "tex_building");
        emission = SaveTex(e, "tex_building_emission");
    }

    static void SetCol(Material m, Color c)
    {
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
    }

    static Material Mat(string name, Color color, float metallic, float smooth, Texture2D tex, Texture2D emisTex, Color emisColor)
    {
        string path = "Assets/Materials/" + name + ".mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        bool isNew = m == null;
        if (isNew)
        {
            Shader sh = GraphicsSettings.currentRenderPipeline != null ? Shader.Find("Universal Render Pipeline/Lit") : Shader.Find("Standard");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
        }
        SetCol(m, color);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", smooth);
        if (tex != null)
        {
            m.mainTexture = tex;
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        }
        if (emisTex != null || emisColor.maxColorComponent > 0f)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", emisTex != null ? Color.white : emisColor);
            if (emisTex != null) m.SetTexture("_EmissionMap", emisTex);
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        return m;
    }

    static Material SkyMaterial()
    {
        string path = "Assets/Materials/Sky.mat";
        Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Skybox/Procedural"));
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    // =====================================================================
    //  MOBIL
    // =====================================================================
    static Transform Piece(Transform parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = name;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g.transform;
    }

    static GameObject BuildCar(string name, Color color, float torque, float topSpeed, float sideStiff, float mass, bool spoiler)
    {
        GameObject root = new GameObject(name);
        Rigidbody rb = root.AddComponent<Rigidbody>();
        rb.mass = mass;

        string id = name.Replace(" ", "_");
        Material body = Mat("Car_" + id, color, 0.85f, 0.9f, null, null, Color.black);
        Material glass = Mat("CarGlass", new Color(0.04f, 0.06f, 0.09f), 0.9f, 0.95f, null, null, Color.black);
        Material black = Mat("CarBlack", new Color(0.04f, 0.04f, 0.045f), 0.2f, 0.3f, null, null, Color.black);
        Material rim = Mat("CarRim", new Color(0.75f, 0.77f, 0.8f), 1f, 0.85f, null, null, Color.black);
        Material head = Mat("CarHeadlight", Color.white, 0f, 0.9f, null, null, new Color(1f, 1f, 0.85f));
        Material tail = Mat("CarTaillight", new Color(0.8f, 0.02f, 0.02f), 0f, 0.8f, null, null, new Color(0.9f, 0.05f, 0.05f));

        Transform t = root.transform;
        Piece(t, "Body", PrimitiveType.Cube, new Vector3(0f, 0.55f, 0f), new Vector3(1.9f, 0.5f, 4.4f), body);
        Piece(t, "Cabin", PrimitiveType.Cube, new Vector3(0f, 1.0f, -0.25f), new Vector3(1.6f, 0.45f, 2.1f), glass);
        Piece(t, "Roof", PrimitiveType.Cube, new Vector3(0f, 1.24f, -0.25f), new Vector3(1.55f, 0.05f, 1.7f), body);
        Piece(t, "FrontBumper", PrimitiveType.Cube, new Vector3(0f, 0.38f, 2.2f), new Vector3(1.9f, 0.22f, 0.25f), black);
        Piece(t, "RearBumper", PrimitiveType.Cube, new Vector3(0f, 0.38f, -2.2f), new Vector3(1.9f, 0.22f, 0.25f), black);
        Piece(t, "HeadlightL", PrimitiveType.Cube, new Vector3(-0.65f, 0.62f, 2.2f), new Vector3(0.45f, 0.14f, 0.08f), head);
        Piece(t, "HeadlightR", PrimitiveType.Cube, new Vector3(0.65f, 0.62f, 2.2f), new Vector3(0.45f, 0.14f, 0.08f), head);
        Piece(t, "TaillightL", PrimitiveType.Cube, new Vector3(-0.68f, 0.68f, -2.2f), new Vector3(0.45f, 0.14f, 0.08f), tail);
        Piece(t, "TaillightR", PrimitiveType.Cube, new Vector3(0.68f, 0.68f, -2.2f), new Vector3(0.45f, 0.14f, 0.08f), tail);
        if (spoiler)
        {
            Piece(t, "Wing", PrimitiveType.Cube, new Vector3(0f, 1.2f, -2.05f), new Vector3(1.75f, 0.06f, 0.45f), black);
            Piece(t, "WingStandL", PrimitiveType.Cube, new Vector3(-0.6f, 0.98f, -2.05f), new Vector3(0.07f, 0.4f, 0.12f), black);
            Piece(t, "WingStandR", PrimitiveType.Cube, new Vector3(0.6f, 0.98f, -2.05f), new Vector3(0.07f, 0.4f, 0.12f), black);
        }

        BoxCollider bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 0.7f, 0f);
        bc.size = new Vector3(1.9f, 0.9f, 4.4f);

        // Roda
        string[] ids = { "FL", "FR", "RL", "RR" };
        float[] xs = { -0.95f, 0.95f, -0.95f, 0.95f };
        float[] zs = { 1.35f, 1.35f, -1.3f, -1.3f };
        WheelCollider[] wcs = new WheelCollider[4];
        Transform[] meshes = new Transform[4];
        float k = mass / 1300f;
        for (int i = 0; i < 4; i++)
        {
            GameObject wcGo = new GameObject("WC_" + ids[i]);
            wcGo.transform.SetParent(t, false);
            wcGo.transform.localPosition = new Vector3(xs[i], 0.45f, zs[i]);
            WheelCollider wc = wcGo.AddComponent<WheelCollider>();
            wc.mass = 20f; wc.radius = 0.35f; wc.suspensionDistance = 0.2f;
            wc.wheelDampingRate = 0.25f; wc.forceAppPointDistance = 0f;
            JointSpring sp = wc.suspensionSpring;
            sp.spring = 35000f * k; sp.damper = 4500f * k; sp.targetPosition = 0.5f;
            wc.suspensionSpring = sp;
            wcs[i] = wc;

            Transform pivot = new GameObject("Wheel_" + ids[i]).transform;
            pivot.SetParent(t, false);
            pivot.localPosition = new Vector3(xs[i], 0.35f, zs[i]);
            Transform tire = Piece(pivot, "Tire", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.7f, 0.12f, 0.7f), black);
            tire.localRotation = Quaternion.Euler(0f, 0f, 90f);
            Transform r = Piece(pivot, "Rim", PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.45f, 0.13f, 0.45f), rim);
            r.localRotation = Quaternion.Euler(0f, 0f, 90f);
            meshes[i] = pivot;
        }

        // Lampu depan (menyala saat malam)
        Light[] lights = new Light[2];
        for (int i = 0; i < 2; i++)
        {
            GameObject lg = new GameObject(i == 0 ? "SpotL" : "SpotR");
            lg.transform.SetParent(t, false);
            lg.transform.localPosition = new Vector3(i == 0 ? -0.65f : 0.65f, 0.7f, 2.3f);
            lg.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
            Light l = lg.AddComponent<Light>();
            l.type = LightType.Spot; l.range = 45f; l.spotAngle = 55f; l.intensity = 3f;
            l.color = new Color(1f, 0.97f, 0.85f); l.shadows = LightShadows.None; l.enabled = false;
            lights[i] = l;
        }

        CarController cc = root.AddComponent<CarController>();
        cc.carName = name;
        cc.motorTorque = torque;
        cc.topSpeedKmh = topSpeed;
        cc.sidewaysStiffness = sideStiff;
        cc.frontLeftCollider = wcs[0]; cc.frontRightCollider = wcs[1];
        cc.rearLeftCollider = wcs[2]; cc.rearRightCollider = wcs[3];
        cc.frontLeftMesh = meshes[0]; cc.frontRightMesh = meshes[1];
        cc.rearLeftMesh = meshes[2]; cc.rearRightMesh = meshes[3];
        cc.headlights = lights;

        root.AddComponent<NitroSystem>();
        WheelEffects fx = root.AddComponent<WheelEffects>();
        fx.car = cc;

        string path = "Assets/Prefabs/" + id + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
        return prefab;
    }

    // =====================================================================
    //  HELPER UI
    // =====================================================================
    static Canvas MakeCanvas(string name)
    {
        GameObject go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = 5;
        Canvas c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler cs = go.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        return c;
    }

    static RectTransform R(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return rt;
    }

    static RectTransform Stretch(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    static Image Img(RectTransform rt, Color c)
    {
        Image i = rt.gameObject.AddComponent<Image>();
        i.color = c;
        return i;
    }

    static TextMeshProUGUI Txt(Transform parent, string name, string text, float size, Vector2 anchor, Vector2 pos, Vector2 box,
        TextAlignmentOptions align, Color color)
    {
        RectTransform rt = R(parent, name, anchor, pos, box);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.enableAutoSizing = true;
        t.fontSizeMin = 12f;
        t.fontSizeMax = size;
        t.alignment = align;
        t.color = color;
        t.fontStyle = FontStyles.Bold;
        t.raycastTarget = false;
        return t;
    }

    static TextMeshProUGUI Txt(Transform parent, string name, string text, float size, Vector2 anchor, Vector2 pos, Vector2 box)
    {
        return Txt(parent, name, text, size, anchor, pos, box, TextAlignmentOptions.Center, Color.white);
    }

    static Button Btn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, Color color, float fontSize)
    {
        RectTransform rt = R(parent, "Btn_" + label, anchor, pos, size);
        Image img = Img(rt, color);
        Button b = rt.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        ColorBlock cb = b.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.85f, 0.95f, 1f);
        cb.pressedColor = new Color(0.6f, 0.6f, 0.6f);
        b.colors = cb;
        Txt(rt, "Label", label, fontSize, C, Vector2.zero, size - new Vector2(20f, 10f));
        return b;
    }

    static void Hold(Transform parent, string label, UIHoldButton.ButtonAction act, Vector2 anchor, Vector2 pos, Vector2 size, Color color, float fs)
    {
        RectTransform rt = R(parent, "Hold_" + label, anchor, pos, size);
        Img(rt, color);
        UIHoldButton h = rt.gameObject.AddComponent<UIHoldButton>();
        h.action = act;
        Txt(rt, "Label", label, fs, C, Vector2.zero, size - new Vector2(10f, 10f));
    }

    static RectTransform Bar(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color fillColor, out Image fillImage)
    {
        RectTransform bg = R(parent, name, anchor, pos, size);
        Img(bg, new Color(0f, 0f, 0f, 0.55f));
        RectTransform fill = Stretch(bg, "Fill");
        fillImage = Img(fill, fillColor);
        fillImage.raycastTarget = false;
        return fill;
    }

    static Slider Sld(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        DefaultControls.Resources res = new DefaultControls.Resources();
        res.standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        res.background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        res.knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        GameObject go = DefaultControls.CreateSlider(res);
        go.layer = 5;
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = anchor; rt.anchorMax = anchor; rt.pivot = anchor;
        rt.anchoredPosition = pos; rt.sizeDelta = size;
        return go.GetComponent<Slider>();
    }

    static GameObject MakeEventSystem()
    {
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<StandaloneInputModule>();
        return es;
    }

    /// <summary>Panel pengaturan. Mengembalikan panel dan tombol kembali.</summary>
    static GameObject BuildSettings(Transform canvas, out Button back)
    {
        RectTransform panel = Stretch(canvas, "SettingsPanel");
        Img(panel, new Color(0.03f, 0.05f, 0.09f, 0.97f));
        SettingsPanel sp = panel.gameObject.AddComponent<SettingsPanel>();

        Txt(panel, "Title", "PENGATURAN", 80f, C, new Vector2(0f, 400f), new Vector2(1000f, 120f));
        string[] names = { "Volume Utama", "Musik", "Efek Suara" };
        Slider[] sl = new Slider[3];
        for (int i = 0; i < 3; i++)
        {
            float y = 250f - i * 100f;
            Txt(panel, "Label" + i, names[i], 40f, C, new Vector2(-420f, y), new Vector2(520f, 60f), TextAlignmentOptions.Right, Color.white);
            sl[i] = Sld(panel, C, new Vector2(180f, y), new Vector2(700f, 40f));
        }
        sp.masterSlider = sl[0]; sp.musicSlider = sl[1]; sp.sfxSlider = sl[2];
        sp.qualityButton = Btn(panel, "GRAFIS", C, new Vector2(0f, -70f), new Vector2(800f, 90f), Blue, 40f);
        sp.vsyncButton = Btn(panel, "VSYNC", C, new Vector2(0f, -175f), new Vector2(800f, 90f), Blue, 40f);
        sp.shadowsButton = Btn(panel, "BAYANGAN", C, new Vector2(0f, -280f), new Vector2(800f, 90f), Blue, 40f);
        back = Btn(panel, "KEMBALI", C, new Vector2(0f, -400f), new Vector2(500f, 90f), Red, 44f);
        panel.gameObject.SetActive(false);
        return panel.gameObject;
    }

    // =====================================================================
    //  SCENE: MAIN MENU
    // =====================================================================
    static void BuildMenuScene(string path, CarController[] cars, Material floorMat, Material skyMat)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        RenderSettings.skybox = skyMat;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.25f, 0.28f, 0.38f);

        GameObject camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(3.2f, 1.5f, -7.5f);
        camGo.transform.LookAt(new Vector3(0f, 0.8f, 0f));
        camGo.GetComponent<Camera>().fieldOfView = 40f;

        GameObject sunGo = new GameObject("Sun");
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional; sun.intensity = 0.9f; sun.shadows = LightShadows.Soft;
        sunGo.transform.rotation = Quaternion.Euler(40f, -30f, 0f);

        Color[] pc = { new Color(0.2f, 0.5f, 1f), new Color(1f, 0.2f, 0.6f) };
        for (int i = 0; i < 2; i++)
        {
            GameObject pl = new GameObject("ShowroomLight" + i);
            Light l = pl.AddComponent<Light>();
            l.type = LightType.Point; l.range = 14f; l.intensity = 3f; l.color = pc[i];
            pl.transform.position = new Vector3(i == 0 ? -4f : 4f, 3f, i == 0 ? 2f : -2f);
        }

        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        floor.name = "ShowroomFloor";
        floor.transform.position = new Vector3(0f, -0.03f, 0f);
        floor.transform.localScale = new Vector3(12f, 0.03f, 12f);
        floor.GetComponent<Renderer>().sharedMaterial = floorMat;

        GameObject show = new GameObject("Showroom");
        CarSelection cs = show.AddComponent<CarSelection>();
        Transform pp = new GameObject("PreviewPoint").transform;
        pp.SetParent(show.transform, false);
        cs.previewPoint = pp;
        cs.carPrefabs = cars;

        MakeEventSystem();
        Canvas canvas = MakeCanvas("MenuCanvas");
        MainMenu menu = canvas.gameObject.AddComponent<MainMenu>();

        // ---- Panel utama ----
        RectTransform main = Stretch(canvas.transform, "MainPanel");
        Txt(main, "Title", "ULTIMATE 3D CAR RACING", 96f, new Vector2(0f, 1f), new Vector2(100f, -60f), new Vector2(1500f, 140f), TextAlignmentOptions.Left, Color.white);
        Txt(main, "Subtitle", "Balapan kota - siang, malam, hujan", 40f, new Vector2(0f, 1f), new Vector2(104f, -200f), new Vector2(1000f, 60f), TextAlignmentOptions.Left, new Color(0.6f, 0.8f, 1f));
        menu.playButton = Btn(main, "PLAY", new Vector2(0f, 0.5f), new Vector2(100f, 100f), new Vector2(520f, 100f), Green, 52f);
        menu.carButton = Btn(main, "PILIH MOBIL", new Vector2(0f, 0.5f), new Vector2(100f, -20f), new Vector2(520f, 100f), Blue, 48f);
        menu.settingsButton = Btn(main, "PENGATURAN", new Vector2(0f, 0.5f), new Vector2(100f, -140f), new Vector2(520f, 100f), Blue, 48f);
        menu.quitButton = Btn(main, "KELUAR", new Vector2(0f, 0.5f), new Vector2(100f, -260f), new Vector2(520f, 100f), Red, 48f);
        menu.bestText = Txt(main, "Best", "REKOR", 34f, new Vector2(0f, 0f), new Vector2(100f, 50f), new Vector2(1100f, 60f), TextAlignmentOptions.Left, Color.white);
        Txt(main, "Hint", "W/A/S/D atau Panah = kemudi | Space = handbrake | Shift = nitro | C = kamera | R = respawn | F1 hujan | F2 siang/malam",
            26f, new Vector2(0f, 0f), new Vector2(100f, 100f), new Vector2(1700f, 40f), TextAlignmentOptions.Left, new Color(1f, 1f, 1f, 0.6f));
        menu.mainPanel = main.gameObject;

        // ---- Panel pilih mobil ----
        RectTransform carP = Stretch(canvas.transform, "CarPanel");
        Image bottom = Img(R(carP, "BottomBar", new Vector2(0.5f, 0f), Vector2.zero, new Vector2(1920f, 440f)), new Color(0f, 0f, 0f, 0.55f));
        bottom.raycastTarget = false;
        cs.nameText = Txt(carP, "CarName", "NAMA MOBIL", 72f, new Vector2(0.5f, 0f), new Vector2(0f, 330f), new Vector2(1000f, 90f));
        string[] stat = { "KECEPATAN", "AKSELERASI", "KONTROL" };
        RectTransform[] fills = new RectTransform[3];
        Color[] sc = { new Color(1f, 0.4f, 0.2f), new Color(1f, 0.85f, 0.1f), new Color(0.2f, 0.8f, 1f) };
        for (int i = 0; i < 3; i++)
        {
            float y = 255f - i * 48f;
            Txt(carP, "StatLabel" + i, stat[i], 30f, new Vector2(0.5f, 0f), new Vector2(-250f, y), new Vector2(300f, 40f), TextAlignmentOptions.Right, Color.white);
            Image fi;
            fills[i] = Bar(carP, "StatBar" + i, new Vector2(0.5f, 0f), new Vector2(110f, y), new Vector2(500f, 28f), sc[i], out fi);
        }
        cs.speedFill = fills[0]; cs.accelFill = fills[1]; cs.handlingFill = fills[2];
        cs.prevButton = Btn(carP, "<", new Vector2(0f, 0.5f), new Vector2(60f, 60f), new Vector2(150f, 150f), Blue, 90f);
        cs.nextButton = Btn(carP, ">", new Vector2(1f, 0.5f), new Vector2(-60f, 60f), new Vector2(150f, 150f), Blue, 90f);
        menu.carBackButton = Btn(carP, "KEMBALI", new Vector2(0.5f, 0f), new Vector2(-250f, 50f), new Vector2(380f, 90f), Red, 44f);
        cs.confirmButton = Btn(carP, "BALAPAN!", new Vector2(0.5f, 0f), new Vector2(190f, 50f), new Vector2(420f, 90f), Green, 48f);
        // pivot anchor (0.5,0) -> nilai pos.y positif naik dari bawah
        menu.carPanel = carP.gameObject;
        carP.gameObject.SetActive(false);

        // ---- Panel pengaturan ----
        Button back;
        menu.settingsPanel = BuildSettings(canvas.transform, out back);
        menu.settingsBackButton = back;

        EditorSceneManager.SaveScene(scene, path);
    }

    // =====================================================================
    //  SCENE: RACE
    // =====================================================================
    static void BuildRaceScene(string path, CarController[] cars, Material skyMat, Material roadMat, Material lineMat,
        Material groundMat, Material buildingMat, Material trunkMat, Material leafMat, Material poleMat,
        Material lampMat, Material gateMat, Material trafficMat)
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Matahari + siklus siang/malam
        GameObject sunGo = new GameObject("Sun");
        Light sun = sunGo.AddComponent<Light>();
        sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.9f; sun.intensity = 1.2f;

        // Reflection probe (refleksi pada bodi mobil)
        GameObject probeGo = new GameObject("ReflectionProbe");
        ReflectionProbe probe = probeGo.AddComponent<ReflectionProbe>();
        probe.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
        probe.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.ViaScripting;
        probe.timeSlicingMode = UnityEngine.Rendering.ReflectionProbeTimeSlicingMode.AllFacesAtOnce;
        probe.resolution = 128;
        probe.size = new Vector3(1400f, 250f, 1400f);
        probeGo.transform.position = new Vector3(0f, 40f, 0f);

        DayNightCycle dn = sunGo.AddComponent<DayNightCycle>();
        dn.sun = sun; dn.skyboxMaterial = skyMat; dn.reflectionProbe = probe;

        // Kamera
        GameObject camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camGo.tag = "MainCamera";
        camGo.transform.position = new Vector3(0f, 5f, -10f);
        Camera cam = camGo.GetComponent<Camera>();
        cam.farClipPlane = 1500f;
        CarCamera carCam = camGo.AddComponent<CarCamera>();

        // Sistem: trek, checkpoint, cuaca, race manager
        GameObject world = new GameObject("World");
        CheckpointSystem cps = world.AddComponent<CheckpointSystem>();
        TrackGenerator track = world.AddComponent<TrackGenerator>();
        track.checkpointSystem = cps;
        track.roadMat = roadMat; track.lineMat = lineMat; track.groundMat = groundMat; track.buildingMat = buildingMat;
        track.trunkMat = trunkMat; track.leafMat = leafMat; track.poleMat = poleMat; track.lampHeadMat = lampMat;
        track.gateMat = gateMat; track.trafficMat = trafficMat;

        new GameObject("Weather").AddComponent<WeatherSystem>();

        GameObject rmGo = new GameObject("RaceManager");
        RaceManager rm = rmGo.AddComponent<RaceManager>();
        rm.carPrefabs = cars; rm.track = track; rm.checkpointSystem = cps; rm.carCamera = carCam;

        // ---------------- HUD ----------------
        MakeEventSystem();
        Canvas canvas = MakeCanvas("HUD");
        PauseMenu pause = canvas.gameObject.AddComponent<PauseMenu>();
        pause.race = rm;

        Vector2 TL = new Vector2(0f, 1f), TR = new Vector2(1f, 1f), TC = new Vector2(0.5f, 1f), BC = new Vector2(0.5f, 0f);
        rm.lapText = Txt(canvas.transform, "Lap", "LAP 1/3", 52f, TL, new Vector2(40f, -30f), new Vector2(500f, 70f), TextAlignmentOptions.Left, Color.white);
        rm.timeText = Txt(canvas.transform, "Time", "WAKTU 00:00.00", 38f, TL, new Vector2(40f, -100f), new Vector2(600f, 55f), TextAlignmentOptions.Left, Color.white);
        rm.bestLapText = Txt(canvas.transform, "Best", "TERBAIK --:--.--", 30f, TL, new Vector2(40f, -155f), new Vector2(600f, 45f), TextAlignmentOptions.Left, new Color(1f, 1f, 1f, 0.75f));
        rm.scoreText = Txt(canvas.transform, "Score", "SKOR 0", 52f, TR, new Vector2(-40f, -30f), new Vector2(600f, 70f), TextAlignmentOptions.Right, new Color(1f, 0.9f, 0.3f));
        rm.messageText = Txt(canvas.transform, "Message", "", 48f, TC, new Vector2(0f, -120f), new Vector2(1200f, 80f), TextAlignmentOptions.Center, new Color(1f, 0.9f, 0.2f));
        rm.countdownText = Txt(canvas.transform, "Countdown", "", 220f, C, new Vector2(0f, 120f), new Vector2(900f, 320f), TextAlignmentOptions.Center, Color.white);
        pause.pauseButton = Btn(canvas.transform, "PAUSE", TR, new Vector2(-40f, -115f), new Vector2(200f, 80f), Dark, 36f);

        // Speedometer
        SpeedometerUI speedo = canvas.gameObject.AddComponent<SpeedometerUI>();
        speedo.speedText = Txt(canvas.transform, "Speed", "0", 130f, BC, new Vector2(0f, 135f), new Vector2(500f, 150f));
        Txt(canvas.transform, "Unit", "KM/H", 38f, BC, new Vector2(0f, 95f), new Vector2(300f, 50f), TextAlignmentOptions.Center, new Color(0.7f, 0.85f, 1f));
        speedo.gearText = Txt(canvas.transform, "Gear", "1", 96f, BC, new Vector2(-300f, 120f), new Vector2(200f, 130f), TextAlignmentOptions.Center, new Color(1f, 0.85f, 0.2f));
        Image rpmImg, nitroImg;
        speedo.rpmFill = Bar(canvas.transform, "RpmBar", BC, new Vector2(0f, 62f), new Vector2(480f, 22f), new Color(1f, 0.55f, 0.1f), out rpmImg);
        speedo.nitroFill = Bar(canvas.transform, "NitroBar", BC, new Vector2(0f, 32f), new Vector2(480f, 22f), speedo.nitroNormal, out nitroImg);
        speedo.nitroFillImage = nitroImg;
        Txt(canvas.transform, "NitroLabel", "NITRO", 24f, BC, new Vector2(-330f, 28f), new Vector2(120f, 30f), TextAlignmentOptions.Center, new Color(0.7f, 0.9f, 1f));
        rm.speedometer = speedo;

        // Kontrol Android
        RectTransform mobile = Stretch(canvas.transform, "MobileControls");
        Color tint = new Color(1f, 1f, 1f, 0.35f);
        Hold(mobile, "<", UIHoldButton.ButtonAction.Left, new Vector2(0f, 0f), new Vector2(40f, 60f), new Vector2(200f, 200f), tint, 100f);
        Hold(mobile, ">", UIHoldButton.ButtonAction.Right, new Vector2(0f, 0f), new Vector2(260f, 60f), new Vector2(200f, 200f), tint, 100f);
        Hold(mobile, "GAS", UIHoldButton.ButtonAction.Gas, new Vector2(1f, 0f), new Vector2(-40f, 60f), new Vector2(240f, 240f), new Color(0.2f, 0.9f, 0.4f, 0.45f), 60f);
        Hold(mobile, "REM", UIHoldButton.ButtonAction.Brake, new Vector2(1f, 0f), new Vector2(-300f, 60f), new Vector2(200f, 200f), new Color(0.95f, 0.25f, 0.25f, 0.45f), 52f);
        Hold(mobile, "NITRO", UIHoldButton.ButtonAction.Nitro, new Vector2(1f, 0f), new Vector2(-40f, 320f), new Vector2(240f, 120f), new Color(0.2f, 0.6f, 1f, 0.5f), 44f);
        MobileInput mi = canvas.gameObject.AddComponent<MobileInput>();
        mi.controlsRoot = mobile.gameObject;

        // Panel finish
        RectTransform fin = Stretch(canvas.transform, "FinishPanel");
        Img(fin, new Color(0f, 0f, 0f, 0.8f));
        rm.finishText = Txt(fin, "FinishText", "FINISH!", 64f, C, new Vector2(0f, 100f), new Vector2(1200f, 600f));
        rm.finishRestartButton = Btn(fin, "ULANGI", C, new Vector2(-260f, -330f), new Vector2(440f, 100f), Green, 48f);
        rm.finishMenuButton = Btn(fin, "MENU UTAMA", C, new Vector2(260f, -330f), new Vector2(440f, 100f), Blue, 48f);
        rm.finishPanel = fin.gameObject;
        fin.gameObject.SetActive(false);

        // Panel pause
        RectTransform pp = Stretch(canvas.transform, "PausePanel");
        Img(pp, new Color(0f, 0f, 0f, 0.8f));
        Txt(pp, "Title", "PAUSE", 90f, C, new Vector2(0f, 440f), new Vector2(800f, 120f));
        Vector2 bs = new Vector2(560f, 78f);
        pause.resumeButton = Btn(pp, "LANJUTKAN", C, new Vector2(0f, 320f), bs, Green, 40f);
        pause.respawnButton = Btn(pp, "RESPAWN (R)", C, new Vector2(0f, 225f), bs, Blue, 40f);
        pause.timeButton = Btn(pp, "WAKTU", C, new Vector2(0f, 130f), bs, Blue, 40f);
        pause.weatherButton = Btn(pp, "CUACA", C, new Vector2(0f, 35f), bs, Blue, 40f);
        pause.settingsButton = Btn(pp, "PENGATURAN", C, new Vector2(0f, -60f), bs, Blue, 40f);
        pause.restartButton = Btn(pp, "RESTART", C, new Vector2(0f, -155f), bs, Dark, 40f);
        pause.menuButton = Btn(pp, "MENU UTAMA", C, new Vector2(0f, -250f), bs, Red, 40f);
        pause.pausePanel = pp.gameObject;
        pp.gameObject.SetActive(false);

        Button back;
        pause.settingsPanel = BuildSettings(canvas.transform, out back);
        pause.settingsBackButton = back;

        EditorSceneManager.SaveScene(scene, path);
    }
}
