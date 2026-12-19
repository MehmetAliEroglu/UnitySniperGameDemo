using UnityEngine;

/// <summary>Kameranın etrafında hava efekti: kar yağışı, çöl tozu, yağmur benzeri sis zerreleri.</summary>
public class WeatherFX : MonoBehaviour
{
    public enum Kind { None, Snow, Dust, Embers }

    public Kind kind;
    Transform follow;
    ParticleSystem ps;
    static Material particleMaterial;

    public static WeatherFX Create(Kind kind, Transform follow)
    {
        if (kind == Kind.None) return null;
        var go = new GameObject("Weather_" + kind);
        var fx = go.AddComponent<WeatherFX>();
        fx.kind = kind;
        fx.follow = follow;
        fx.Build();
        return fx;
    }

    void Build()
    {
        ps = gameObject.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.loop = true;
        main.playOnAwake = false;
        main.maxParticles = 3000;

        var emission = ps.emission;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        var velocity = ps.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        var noise = ps.noise;
        noise.enabled = true;

        switch (kind)
        {
            case Kind.Snow:
                main.startLifetime = 9f;
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.12f);
                main.startColor = new Color(1f, 1f, 1f, 0.9f);
                emission.rateOverTime = 600f;
                shape.scale = new Vector3(70f, 1f, 70f);
                transformOffset = new Vector3(0f, 16f, 0f);
                velocity.x = new ParticleSystem.MinMaxCurve(0.4f, 1.2f);
                velocity.y = new ParticleSystem.MinMaxCurve(-2.2f, -1.4f);
                velocity.z = new ParticleSystem.MinMaxCurve(-0.4f, 0.4f);
                noise.strength = 0.6f;
                noise.frequency = 0.3f;
                break;

            case Kind.Dust:
                main.startLifetime = 6f;
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.1f);
                main.startColor = new Color(0.9f, 0.78f, 0.55f, 0.5f);
                emission.rateOverTime = 350f;
                shape.scale = new Vector3(60f, 14f, 60f);
                transformOffset = new Vector3(0f, 3f, 0f);
                velocity.x = new ParticleSystem.MinMaxCurve(3f, 6f);
                velocity.y = new ParticleSystem.MinMaxCurve(-0.2f, 0.3f);
                velocity.z = new ParticleSystem.MinMaxCurve(-1f, 1f);
                noise.strength = 1.2f;
                noise.frequency = 0.5f;
                break;

            case Kind.Embers:
                main.startLifetime = 7f;
                main.startSpeed = 0f;
                main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
                main.startColor = new Color(1f, 0.6f, 0.3f, 0.8f);
                emission.rateOverTime = 60f;
                shape.scale = new Vector3(60f, 10f, 60f);
                transformOffset = new Vector3(0f, 2f, 0f);
                velocity.x = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
                velocity.y = new ParticleSystem.MinMaxCurve(0.2f, 0.8f);
                velocity.z = new ParticleSystem.MinMaxCurve(-0.5f, 0.5f);
                noise.strength = 0.8f;
                break;
        }

        var renderer = GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sharedMaterial = GetMaterial();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;

        ps.Play();
    }

    Vector3 transformOffset;

    void LateUpdate()
    {
        if (!follow)
        {
            Camera cam = Camera.main;
            if (cam) follow = cam.transform;
            if (!follow) return;
        }
        transform.position = follow.position + transformOffset;

        // Parçacıklar rüzgârla savrulur: rüzgârı gözle okumanın en doğal yolu
        if (ps)
        {
            var force = ps.forceOverLifetime;
            force.enabled = true;
            force.space = ParticleSystemSimulationSpace.World;
            float k = kind == Kind.Snow ? 0.35f : kind == Kind.Dust ? 0.6f : 0.2f;
            force.x = Wind.Current.x * k;
            force.y = 0f;
            force.z = Wind.Current.z * k;
        }
    }

    /// <summary>Yumuşak, alfa karışımlı parçacık malzemesi (duman vb. için de kullanılır).</summary>
    public static Material GetMaterial()
    {
        if (particleMaterial) return particleMaterial;
        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (!shader) shader = Shader.Find("Sprites/Default");
        particleMaterial = new Material(shader) { name = "WeatherParticle" };
        particleMaterial.mainTexture = UIKit.SoftDotSprite.texture;
        particleMaterial.SetTexture("_BaseMap", UIKit.SoftDotSprite.texture);
        // URP Particles/Unlit: şeffaf, alfa karışımlı
        particleMaterial.SetFloat("_Surface", 1f);
        particleMaterial.SetFloat("_Blend", 0f);
        particleMaterial.SetOverrideTag("RenderType", "Transparent");
        particleMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        particleMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        particleMaterial.SetInt("_ZWrite", 0);
        particleMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        particleMaterial.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return particleMaterial;
    }
}
