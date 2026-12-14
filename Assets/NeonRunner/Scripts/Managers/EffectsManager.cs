using UnityEngine;

/// <summary>
/// Effets visuels : matériaux néon émissifs, particules de ramassage,
/// traînée du joueur et relais de la secousse caméra.
/// </summary>
public sealed class EffectsManager : MonoBehaviour
{
    public static EffectsManager Instance { get; private set; }

    private ParticleSystem _particles;
    private CameraFollow _cameraRig;

    private void Awake()
    {
        Instance = this;
        BuildParticleSystem();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Branche la traînée sur le joueur (appelé par le Bootstrap).</summary>
    public void Initialize(Transform player, CameraFollow cameraRig)
    {
        _cameraRig = cameraRig;

        if (player == null) return;

        TrailRenderer trail = player.GetComponent<TrailRenderer>();
        if (trail == null)
            trail = player.gameObject.AddComponent<TrailRenderer>();

        Color color = Color.cyan;
        PlayerController controller = player.GetComponent<PlayerController>();
        if (controller != null)
            color = controller.SkinColor;

        trail.time = 0.35f;
        trail.startWidth = 0.45f;
        trail.endWidth = 0f;
        trail.minVertexDistance = 0.15f;
        trail.material = CreateTrailMaterial();
        trail.startColor = color;
        trail.endColor = new Color(color.r, color.g, color.b, 0f);

        if (controller != null)
            controller.SetTrail(trail);
    }

    /// <summary>Secousse caméra (Game Over, bouclier...).</summary>
    public void Shake(float magnitude, float duration)
    {
        if (_cameraRig != null)
            _cameraRig.Shake(magnitude, duration);
    }

    /// <summary>Crée un matériau Standard émissif pour le style néon.</summary>
    public static Material CreateNeonMaterial(Color color, float emissionIntensity = 2f)
    {
        Shader shader = Shader.Find("Standard");
        Material material = new Material(shader);
        material.name = "Neon_" + ColorUtility.ToHtmlStringRGB(color);
        ApplyNeonColor(material, color, emissionIntensity);
        return material;
    }

    /// <summary>Met à jour la couleur et l'émission d'un matériau existant.</summary>
    public static void ApplyNeonColor(Material material, Color color, float emissionIntensity = 2f)
    {
        if (material == null) return;

        material.color = color;

        if (material.HasProperty("_EmissionColor"))
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * emissionIntensity);
        }

        material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
    }

    /// <summary>Burst de particules à une position donnée.</summary>
    public void PlayBurst(Vector3 position, Color color, int count)
    {
        if (_particles == null) return;

        for (int i = 0; i < count; i++)
        {
            ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams();
            emit.position = position;
            emit.velocity = Random.onUnitSphere * Random.Range(2f, 6f);
            emit.startColor = color;
            emit.startSize = Random.Range(0.1f, 0.22f);
            emit.startLifetime = Random.Range(0.25f, 0.55f);

            _particles.Emit(emit, 1);
        }
    }

    private void BuildParticleSystem()
    {
        GameObject go = new GameObject("BurstParticles");
        go.transform.SetParent(transform, false);

        _particles = go.AddComponent<ParticleSystem>();

        ParticleSystem.MainModule main = _particles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.startLifetime = 0.5f;
        main.startSpeed = 0f;
        main.startSize = 0.15f;
        main.startColor = Color.white;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 500;

        ParticleSystem.EmissionModule emission = _particles.emission;
        emission.enabled = false;

        ParticleSystem.ShapeModule shape = _particles.shape;
        shape.enabled = false;

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.material = CreateTrailMaterial();

        _particles.Play();
    }

    private static Material CreateTrailMaterial()
    {
        Shader shader = Shader.Find("Sprites/Default");
        Material material = new Material(shader);
        material.color = Color.white;
        return material;
    }
}
