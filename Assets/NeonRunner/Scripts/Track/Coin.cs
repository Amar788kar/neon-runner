using UnityEngine;

/// <summary>
/// Pièce à ramasser. Rotation visuelle, ramassage par trigger, son,
/// +1 pièce et attraction vers le joueur lorsque l'aimant est actif.
/// </summary>
public sealed class Coin : MonoBehaviour
{
    private static readonly Color CoinColor = new Color(1f, 0.85f, 0.1f);
    private static Material _sharedMaterial;

    [SerializeField] private float rotationSpeed = 180f;
    [SerializeField] private float magnetSpeed = 22f;

    private Transform _visual;
    private TrackSegment _segment;
    private bool _collected;

    /// <summary>Construit une pièce vide (pool).</summary>
    public static Coin Build(Transform parent)
    {
        GameObject root = new GameObject("Coin");
        root.transform.SetParent(parent, false);

        Coin coin = root.AddComponent<Coin>();

        // Trigger de ramassage + Rigidbody kinematic pour que les triggers
        // fonctionnent avec le CharacterController du joueur.
        SphereCollider trigger = root.AddComponent<SphereCollider>();
        trigger.isTrigger = true;
        trigger.radius = 0.55f;

        Rigidbody body = root.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        // Visuel : cylindre incliné pour ressembler à une pièce.
        GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        visual.name = "Visual";
        DisableCollider(visual);

        visual.transform.SetParent(root.transform, false);
        visual.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        visual.transform.localScale = new Vector3(0.9f, 0.08f, 0.9f);

        if (_sharedMaterial == null)
            _sharedMaterial = EffectsManager.CreateNeonMaterial(CoinColor, 3.5f);

        visual.GetComponent<Renderer>().sharedMaterial = _sharedMaterial;

        coin._visual = visual.transform;
        return coin;
    }

    private static void DisableCollider(GameObject go)
    {
        Collider collider = go.GetComponent<Collider>();
        if (collider != null) collider.enabled = false;
    }

    /// <summary>Réinitialise la pièce avant activation par le spawner.</summary>
    public void Prepare(TrackSegment segment)
    {
        _segment = segment;
        _collected = false;
    }

    private void Update()
    {
        if (_visual != null)
            _visual.Rotate(0f, rotationSpeed * Time.deltaTime, 0f, Space.World);

        PlayerController player = PlayerController.Instance;
        if (player == null) return;

        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            return;

        if (!player.IsMagnetActive) return;

        Vector3 target = player.transform.position + Vector3.up * 0.9f;
        Vector3 delta = target - transform.position;
        float radius = player.MagnetRadius;

        if (delta.sqrMagnitude > radius * radius) return;

        transform.position = Vector3.MoveTowards(
            transform.position,
            target,
            magnetSpeed * Time.deltaTime);

        if (delta.sqrMagnitude < 0.36f)
            Collect();
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_collected) return;
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            return;

        if (other.GetComponent<PlayerController>() == null)
            return;

        Collect();
    }

    private void Collect()
    {
        if (_collected) return;
        _collected = true;

        GameManager.Instance?.AddCoin();
        EffectsManager.Instance?.PlayBurst(transform.position, CoinColor, 14);
        AudioManager.Instance?.PlaySfx(SfxId.Coin);

        if (_segment != null)
            _segment.CollectCoin(this);
        else
            gameObject.SetActive(false);
    }
}
