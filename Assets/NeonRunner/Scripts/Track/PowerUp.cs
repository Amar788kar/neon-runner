using System.Collections.Generic;
using UnityEngine;

/// <summary>Les trois types de power-ups.</summary>
public enum PowerUpType
{
    Magnet, // attire les pièces
    Shield, // absorbe un impact
    Slow    // ralentit la course
}

/// <summary>
/// Power-up à ramasser : cube tournant et flottant, ramassage par trigger.
/// La durée et l'effet réel sont gérés par le PlayerController.
/// </summary>
public sealed class PowerUp : MonoBehaviour
{
    private static readonly Dictionary<PowerUpType, Material> Materials =
        new Dictionary<PowerUpType, Material>();

    private static readonly Dictionary<PowerUpType, Color> Colors =
        new Dictionary<PowerUpType, Color>
        {
            { PowerUpType.Magnet, new Color(1f, 0.2f, 1f) },
            { PowerUpType.Shield, new Color(0.1f, 0.9f, 1f) },
            { PowerUpType.Slow, new Color(0.6f, 1f, 0.1f) }
        };

    [SerializeField] private PowerUpType type;
    [SerializeField] private float rotationSpeed = 120f;
    [SerializeField] private float bobAmplitude = 0.15f;
    [SerializeField] private float bobSpeed = 2.5f;

    private Transform _visual;
    private TrackSegment _segment;
    private bool _collected;
    private float _baseLocalY;

    /// <summary>Construit un power-up vide (pool).</summary>
    public static PowerUp Build(Transform parent)
    {
        GameObject root = new GameObject("PowerUp");
        root.transform.SetParent(parent, false);

        PowerUp powerUp = root.AddComponent<PowerUp>();

        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.8f;

        Rigidbody body = root.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visual.name = "Visual";
        DisableCollider(visual);

        visual.transform.SetParent(root.transform, false);
        visual.transform.localScale = Vector3.one * 0.75f;

        powerUp._visual = visual.transform;
        return powerUp;
    }

    private static void DisableCollider(GameObject go)
    {
        Collider collider = go.GetComponent<Collider>();
        if (collider != null) collider.enabled = false;
    }

    /// <summary>Configure le type, la couleur et la position de flottement.</summary>
    public void Configure(PowerUpType powerUpType)
    {
        type = powerUpType;
        _collected = false;
        _baseLocalY = transform.localPosition.y;

        if (_visual != null)
            _visual.GetComponent<Renderer>().sharedMaterial = GetMaterial(type);
    }

    /// <summary>Réinitialise le lien avec le segment avant activation.</summary>
    public void Prepare(TrackSegment segment)
    {
        _segment = segment;
        _collected = false;
    }

    private void Update()
    {
        if (_visual != null)
            _visual.Rotate(45f * Time.deltaTime, rotationSpeed * Time.deltaTime, 0f, Space.World);

        // Flottement vertical doux.
        Vector3 local = transform.localPosition;
        local.y = _baseLocalY + Mathf.Sin(Time.time * bobSpeed) * bobAmplitude;
        transform.localPosition = local;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_collected) return;
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            return;

        PlayerController player = other.GetComponent<PlayerController>();
        if (player == null) return;

        _collected = true;
        player.ActivatePowerUp(type);

        EffectsManager.Instance?.PlayBurst(transform.position, Colors[type], 24);
        AudioManager.Instance?.PlaySfx(SfxId.PowerUp);

        if (_segment != null)
            _segment.CollectPowerUp(this);
        else
            gameObject.SetActive(false);
    }

    private static Material GetMaterial(PowerUpType powerUpType)
    {
        if (Materials.TryGetValue(powerUpType, out Material material))
            return material;

        material = EffectsManager.CreateNeonMaterial(Colors[powerUpType], 3f);
        Materials[powerUpType] = material;
        return material;
    }
}
