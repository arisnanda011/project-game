using UnityEngine;

/// <summary>Membuat tekstur/material/partikel lewat kode agar project tidak butuh aset eksternal.</summary>
public static class ProceduralAssets
{
    static Texture2D softTex;
    static Material particleMat;
    static Material solidMat;

    public static Shader FindShader(params string[] names)
    {
        foreach (string n in names)
        {
            Shader s = Shader.Find(n);
            if (s != null) return s;
        }
        return null;
    }

    public static Texture2D SoftCircle()
    {
        if (softTex != null) return softTex;
        const int s = 64;
        softTex = new Texture2D(s, s, TextureFormat.RGBA32, false);
        softTex.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float dx = (x + 0.5f) / s * 2f - 1f;
                float dy = (y + 0.5f) / s * 2f - 1f;
                float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                a = a * a * (3f - 2f * a);
                softTex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        softTex.Apply();
        return softTex;
    }

    public static Material ParticleMaterial()
    {
        if (particleMat != null) return particleMat;
        Shader sh = FindShader("Sprites/Default", "Universal Render Pipeline/Particles/Unlit", "Particles/Standard Unlit", "Standard");
        particleMat = new Material(sh);
        particleMat.mainTexture = SoftCircle();
        return particleMat;
    }

    public static Material SolidMaterial()
    {
        if (solidMat != null) return solidMat;
        Shader sh = FindShader("Sprites/Default", "Universal Render Pipeline/Unlit", "Unlit/Color", "Standard");
        solidMat = new Material(sh);
        return solidMat;
    }

    public static ParticleSystem CreateEffect(Transform parent, string name, Color color, float size,
        float lifetime, float speed, float rate, float spread, bool worldSpace, bool grow)
    {
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.playOnAwake = false;
        main.startLifetime = lifetime;
        main.startSpeed = speed;
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size);
        main.startColor = color;
        main.simulationSpace = worldSpace ? ParticleSystemSimulationSpace.World : ParticleSystemSimulationSpace.Local;
        main.maxParticles = 400;

        var em = ps.emission;
        em.rateOverTime = rate;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = spread;
        shape.radius = 0.05f;

        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        col.color = g;

        if (grow)
        {
            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.4f, 1f, 1.6f));
        }

        ParticleSystemRenderer r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = ParticleMaterial();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
        return ps;
    }

    public static void SetEmitting(ParticleSystem ps, bool on)
    {
        if (ps == null) return;
        var em = ps.emission;
        em.enabled = on;
    }
}
