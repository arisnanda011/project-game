using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Membuat lintasan balap tertutup (spline), jalan dengan marka, tanah, gedung, pohon, lampu jalan,
/// checkpoint dan lalu lintas secara otomatis saat game mulai. Ubah "controlPoints" untuk mengganti bentuk trek.
/// </summary>
[DefaultExecutionOrder(-100)]
public class TrackGenerator : MonoBehaviour
{
    [Header("Trek")]
    public Vector2[] controlPoints = DefaultPoints();
    public float roadWidth = 14f;
    public float sampleSpacing = 6f;
    public int checkpointCount = 12;
    public bool generateOnAwake = true;

    [Header("Lingkungan")]
    public int buildingCount = 90;
    public int treeCount = 160;
    public int trafficCount = 8;
    public float lampSpacing = 36f;
    public int seed = 12345;
    public float groundSize = 2600f;
    public float groundTiling = 260f;

    [Header("Material (diisi otomatis oleh Auto Setup)")]
    public Material roadMat, lineMat, groundMat, buildingMat, trunkMat, leafMat, poleMat, lampHeadMat, gateMat, trafficMat;

    public CheckpointSystem checkpointSystem;
    public float TotalLength { get; private set; }

    Vector3[] points, tangents;
    float spacing;
    Transform envRoot;
    readonly List<Vector3> placed = new List<Vector3>(); // x, z, radius

    static Vector2[] DefaultPoints()
    {
        return new Vector2[]
        {
            new Vector2(0,-200), new Vector2(120,-210), new Vector2(240,-150), new Vector2(280,-40),
            new Vector2(220,60), new Vector2(120,100), new Vector2(100,200), new Vector2(180,290),
            new Vector2(60,350), new Vector2(-80,320), new Vector2(-120,220), new Vector2(-60,130),
            new Vector2(-170,60), new Vector2(-260,-20), new Vector2(-220,-120), new Vector2(-110,-190)
        };
    }

    void Awake() { if (generateOnAwake) Generate(); }

    public void Generate()
    {
        Random.InitState(seed);
        EnsureMaterials();
        BuildPath();
        envRoot = new GameObject("Environment").transform;
        envRoot.SetParent(transform, false);
        BuildRoad();
        BuildGround();
        BuildCheckpoints();
        BuildEnvironment();
        BuildTraffic();
        Random.InitState(System.Environment.TickCount);
    }

    // ---------------- API ----------------
    public void Evaluate(float distance, float lateral, out Vector3 pos, out Quaternion rot)
    {
        float d = Mathf.Repeat(distance, TotalLength);
        int n = points.Length;
        float f = d / spacing;
        int i = Mathf.FloorToInt(f) % n;
        float t = f - Mathf.Floor(f);
        int j = (i + 1) % n;
        Vector3 p = Vector3.Lerp(points[i], points[j], t);
        Vector3 tg = Vector3.Lerp(tangents[i], tangents[j], t).normalized;
        Vector3 right = Vector3.Cross(Vector3.up, tg);
        pos = p + right * lateral;
        rot = Quaternion.LookRotation(tg, Vector3.up);
    }

    public void GetSpawn(out Vector3 pos, out Quaternion rot)
    {
        if (points == null) Generate();
        Evaluate(TotalLength - 14f, 0f, out pos, out rot);
        pos += Vector3.up * 0.8f;
    }

    // ---------------- Jalur ----------------
    Vector3 CP(int i)
    {
        int n = controlPoints.Length;
        Vector2 v = controlPoints[((i % n) + n) % n];
        return new Vector3(v.x, 0f, v.y);
    }

    static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
    {
        float t2 = t * t, t3 = t2 * t;
        return 0.5f * ((2f * p1) + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3);
    }

    void BuildPath()
    {
        int n = controlPoints.Length;
        List<Vector3> dense = new List<Vector3>();
        for (int i = 0; i < n; i++)
            for (int s = 0; s < 30; s++)
                dense.Add(CatmullRom(CP(i - 1), CP(i), CP(i + 1), CP(i + 2), s / 30f));

        int m = dense.Count;
        float[] cum = new float[m + 1];
        for (int i = 0; i < m; i++) cum[i + 1] = cum[i] + Vector3.Distance(dense[i], dense[(i + 1) % m]);
        TotalLength = cum[m];

        int count = Mathf.Max(16, Mathf.RoundToInt(TotalLength / sampleSpacing));
        spacing = TotalLength / count;
        points = new Vector3[count];
        tangents = new Vector3[count];
        int seg = 0;
        for (int k = 0; k < count; k++)
        {
            float target = k * spacing;
            while (seg < m - 1 && cum[seg + 1] < target) seg++;
            float len = cum[seg + 1] - cum[seg];
            float t = len > 0f ? (target - cum[seg]) / len : 0f;
            points[k] = Vector3.Lerp(dense[seg], dense[(seg + 1) % m], t);
        }
        for (int k = 0; k < count; k++)
            tangents[k] = (points[(k + 1) % count] - points[(k - 1 + count) % count]).normalized;
    }

    // ---------------- Jalan ----------------
    Mesh Ribbon(float offset, float width, float y, float vTile, bool dashed)
    {
        int N = points.Length;
        List<Vector3> verts = new List<Vector3>();
        List<Vector2> uvs = new List<Vector2>();
        List<int> tris = new List<int>();
        for (int i = 0; i <= N; i++)
        {
            int k = i % N;
            Vector3 right = Vector3.Cross(Vector3.up, tangents[k]);
            Vector3 c = points[k] + right * offset + Vector3.up * y;
            verts.Add(c - right * width * 0.5f);
            verts.Add(c + right * width * 0.5f);
            float v = i * spacing / vTile;
            uvs.Add(new Vector2(0f, v));
            uvs.Add(new Vector2(1f, v));
        }
        for (int i = 0; i < N; i++)
        {
            if (dashed && i % 2 == 1) continue;
            int a = i * 2;
            tris.Add(a); tris.Add(a + 2); tris.Add(a + 1);
            tris.Add(a + 1); tris.Add(a + 2); tris.Add(a + 3);
        }
        Mesh mesh = new Mesh();
        mesh.SetVertices(verts);
        mesh.SetUVs(0, uvs);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    void BuildRoad()
    {
        GameObject road = new GameObject("Road");
        road.transform.SetParent(transform, false);
        Mesh m = Ribbon(0f, roadWidth, 0f, 10f, false);
        road.AddComponent<MeshFilter>().sharedMesh = m;
        road.AddComponent<MeshRenderer>().sharedMaterial = roadMat;
        road.AddComponent<MeshCollider>().sharedMesh = m;

        AddLine("EdgeLeft", -(roadWidth * 0.5f - 0.7f), 0.35f, false);
        AddLine("EdgeRight", roadWidth * 0.5f - 0.7f, 0.35f, false);
        AddLine("CenterLine", 0f, 0.3f, true);
    }

    void AddLine(string name, float offset, float width, bool dashed)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = Ribbon(offset, width, 0.03f, 6f, dashed);
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = lineMat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void BuildGround()
    {
        Vector3 center = Vector3.zero;
        foreach (Vector3 p in points) center += p;
        center /= points.Length;
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = "Ground";
        g.transform.SetParent(envRoot, false);
        g.transform.position = new Vector3(center.x, -0.55f, center.z);
        g.transform.localScale = new Vector3(groundSize, 1f, groundSize);
        Material gm = new Material(groundMat);
        gm.mainTextureScale = new Vector2(groundTiling, groundTiling);
        g.GetComponent<Renderer>().sharedMaterial = gm;
    }

    // ---------------- Checkpoint ----------------
    Transform Piece(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat, bool keepCollider)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        if (!keepCollider) Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = mat;
        return g.transform;
    }

    void BuildCheckpoints()
    {
        if (checkpointSystem == null) checkpointSystem = FindFirstObjectByType<CheckpointSystem>();
        if (checkpointSystem == null) checkpointSystem = gameObject.AddComponent<CheckpointSystem>();

        for (int i = 0; i < checkpointCount; i++)
        {
            Vector3 p; Quaternion r;
            Evaluate(i * TotalLength / checkpointCount, 0f, out p, out r);
            GameObject go = new GameObject(i == 0 ? "FinishLine" : "Checkpoint_" + i);
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(p, r);

            BoxCollider box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(roadWidth + 2f, 8f, 3f);
            box.center = new Vector3(0f, 4f, 0f);

            float half = roadWidth * 0.5f + 0.6f;
            List<Renderer> rends = new List<Renderer>();
            rends.Add(Piece(go.transform, PrimitiveType.Cylinder, new Vector3(-half, 3f, 0f), new Vector3(0.4f, 3f, 0.4f), gateMat, false).GetComponent<Renderer>());
            rends.Add(Piece(go.transform, PrimitiveType.Cylinder, new Vector3(half, 3f, 0f), new Vector3(0.4f, 3f, 0.4f), gateMat, false).GetComponent<Renderer>());
            rends.Add(Piece(go.transform, PrimitiveType.Cube, new Vector3(0f, 6.2f, 0f), new Vector3(roadWidth + 1.6f, 0.9f, 0.5f), gateMat, false).GetComponent<Renderer>());

            Checkpoint cp = go.AddComponent<Checkpoint>();
            cp.renderers = rends.ToArray();
            checkpointSystem.Register(cp);
        }
    }

    // ---------------- Lingkungan kota ----------------
    float DistToTrack(Vector3 p)
    {
        float best = float.MaxValue;
        for (int i = 0; i < points.Length; i++)
        {
            float dx = points[i].x - p.x, dz = points[i].z - p.z;
            float d = dx * dx + dz * dz;
            if (d < best) best = d;
        }
        return Mathf.Sqrt(best);
    }

    bool Overlaps(Vector3 p, float r)
    {
        foreach (Vector3 q in placed)
        {
            float dx = q.x - p.x, dz = q.y - p.z;
            if (Mathf.Sqrt(dx * dx + dz * dz) < q.z + r) return true;
        }
        return false;
    }

    void BuildEnvironment()
    {
        DayNightCycle dn = DayNightCycle.Instance;

        // Gedung
        int made = 0, tries = 0;
        while (made < buildingCount && tries < buildingCount * 40)
        {
            tries++;
            int i = Random.Range(0, points.Length);
            Vector3 right = Vector3.Cross(Vector3.up, tangents[i]);
            float side = Random.value < 0.5f ? -1f : 1f;
            float w = Random.Range(14f, 30f), dd = Random.Range(14f, 30f), h = Random.Range(16f, 85f);
            float r = Mathf.Max(w, dd) * 0.75f;
            float off = roadWidth * 0.5f + 10f + Random.Range(0f, 70f) + r * 0.7f;
            Vector3 p = points[i] + right * side * off;
            p.y = h * 0.5f;
            if (DistToTrack(p) < roadWidth * 0.5f + 8f + r * 0.8f) continue;
            if (Overlaps(p, r)) continue;
            placed.Add(new Vector3(p.x, p.z, r));

            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            b.name = "Building";
            b.transform.SetParent(envRoot, false);
            b.transform.position = p;
            b.transform.rotation = Quaternion.LookRotation(tangents[i]);
            b.transform.localScale = new Vector3(w, h, dd);
            Material mat = new Material(buildingMat);
            mat.mainTextureScale = new Vector2(Mathf.Max(1f, w / 10f), Mathf.Max(1f, h / 10f));
            mat.color = Color.Lerp(Color.white, Random.ColorHSV(0f, 1f, 0.05f, 0.25f, 0.6f, 1f), 0.5f);
            b.GetComponent<Renderer>().sharedMaterial = mat;
            if (dn != null) dn.RegisterGlow(mat);
            made++;
        }

        // Pohon
        made = 0; tries = 0;
        while (made < treeCount && tries < treeCount * 30)
        {
            tries++;
            int i = Random.Range(0, points.Length);
            Vector3 right = Vector3.Cross(Vector3.up, tangents[i]);
            float side = Random.value < 0.5f ? -1f : 1f;
            Vector3 p = points[i] + right * side * (roadWidth * 0.5f + 4f + Random.Range(0f, 35f));
            if (DistToTrack(p) < roadWidth * 0.5f + 3.5f) continue;
            if (Overlaps(p, 3f)) continue;
            GameObject tree = new GameObject("Tree");
            tree.transform.SetParent(envRoot, false);
            tree.transform.position = p;
            tree.transform.localScale = Vector3.one * Random.Range(0.8f, 1.4f);
            Piece(tree.transform, PrimitiveType.Cylinder, new Vector3(0f, 2f, 0f), new Vector3(0.45f, 2f, 0.45f), trunkMat, true);
            Piece(tree.transform, PrimitiveType.Sphere, new Vector3(0f, 5.2f, 0f), new Vector3(3.6f, 3.2f, 3.6f), leafMat, false);
            made++;
        }

        // Lampu jalan
        Material lampGlow = new Material(lampHeadMat);
        if (dn != null) dn.RegisterGlow(lampGlow);
        int lampIndex = 0;
        for (float d = 0f; d < TotalLength; d += lampSpacing)
        {
            for (int s = 0; s < 2; s++)
            {
                float lat = (s == 0 ? -1f : 1f) * (roadWidth * 0.5f + 1.8f);
                Vector3 p; Quaternion r;
                Evaluate(d, lat, out p, out r);
                GameObject lamp = new GameObject("StreetLamp");
                lamp.transform.SetParent(envRoot, false);
                lamp.transform.position = p;
                Piece(lamp.transform, PrimitiveType.Cylinder, new Vector3(0f, 4f, 0f), new Vector3(0.18f, 4f, 0.18f), poleMat, true);
                Piece(lamp.transform, PrimitiveType.Sphere, new Vector3(0f, 8.1f, 0f), new Vector3(0.7f, 0.5f, 0.7f), lampGlow, false);
                if (lampIndex % 3 == 0)
                {
                    GameObject lg = new GameObject("LampLight");
                    lg.transform.SetParent(lamp.transform, false);
                    lg.transform.localPosition = new Vector3(0f, 7.8f, 0f);
                    Light l = lg.AddComponent<Light>();
                    l.type = LightType.Point; l.range = 24f; l.intensity = 2.2f;
                    l.color = new Color(1f, 0.85f, 0.6f); l.shadows = LightShadows.None;
                    l.enabled = false;
                    if (dn != null) dn.RegisterLamp(l);
                }
                lampIndex++;
            }
        }
    }

    // ---------------- Lalu lintas ----------------
    void BuildTraffic()
    {
        Color[] palette = { Color.white, new Color(0.15f, 0.15f, 0.18f), new Color(0.7f, 0.1f, 0.1f),
                            new Color(0.15f, 0.35f, 0.7f), new Color(0.8f, 0.7f, 0.1f), new Color(0.3f, 0.6f, 0.3f) };
        for (int i = 0; i < trafficCount; i++)
        {
            float d = Random.Range(200f, TotalLength - 200f);
            float lane = (Random.value < 0.5f ? -1f : 1f) * roadWidth * 0.25f;
            Vector3 p; Quaternion r;
            Evaluate(d, lane, out p, out r);

            GameObject go = new GameObject("Traffic_" + i);
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(p, r);
            Material mat = new Material(trafficMat);
            mat.color = palette[Random.Range(0, palette.Length)];
            Piece(go.transform, PrimitiveType.Cube, new Vector3(0f, 0.6f, 0f), new Vector3(1.8f, 0.7f, 4.2f), mat, false);
            Piece(go.transform, PrimitiveType.Cube, new Vector3(0f, 1.2f, -0.2f), new Vector3(1.5f, 0.5f, 2.0f), mat, false);

            BoxCollider bc = go.AddComponent<BoxCollider>();
            bc.size = new Vector3(1.8f, 1.3f, 4.2f);
            bc.center = new Vector3(0f, 0.75f, 0f);
            Rigidbody rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;

            TrafficCar tc = go.AddComponent<TrafficCar>();
            tc.track = this;
            tc.distance = d;
            tc.lateral = lane;
            tc.speedKmh = Random.Range(35f, 65f);
        }
    }

    // ---------------- Material cadangan ----------------
    Material Fallback(Color c)
    {
        Shader s = ProceduralAssets.FindShader("Universal Render Pipeline/Lit", "Standard", "Sprites/Default");
        Material m = new Material(s);
        m.color = c;
        return m;
    }

    void EnsureMaterials()
    {
        if (roadMat == null) roadMat = Fallback(new Color(0.2f, 0.2f, 0.22f));
        if (lineMat == null) lineMat = Fallback(Color.white);
        if (groundMat == null) groundMat = Fallback(new Color(0.25f, 0.45f, 0.2f));
        if (buildingMat == null) buildingMat = Fallback(new Color(0.65f, 0.67f, 0.7f));
        if (trunkMat == null) trunkMat = Fallback(new Color(0.35f, 0.22f, 0.1f));
        if (leafMat == null) leafMat = Fallback(new Color(0.15f, 0.45f, 0.15f));
        if (poleMat == null) poleMat = Fallback(new Color(0.3f, 0.3f, 0.33f));
        if (lampHeadMat == null) lampHeadMat = Fallback(new Color(1f, 0.9f, 0.6f));
        if (gateMat == null) gateMat = Fallback(new Color(1f, 0.85f, 0.1f));
        if (trafficMat == null) trafficMat = Fallback(Color.white);
    }
}
