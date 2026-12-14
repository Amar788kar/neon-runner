using UnityEngine;

/// <summary>
/// Caméra de poursuite en troisième personne. Suit le joueur avec un
/// lissage, regarde devant lui et gère les secousses (impacts, Game Over).
/// </summary>
public sealed class CameraFollow : MonoBehaviour
{
    public static CameraFollow Instance { get; private set; }

    [Header("Placement")]
    [Tooltip("Décalage de la caméra par rapport au joueur.")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 5.2f, -9f);
    [Tooltip("Point regardé, en avant du joueur.")]
    [SerializeField] private Vector3 lookOffset = new Vector3(0f, 1.5f, 7f);
    [SerializeField] private float positionSmoothTime = 0.12f;

    private Transform _target;
    private Vector3 _positionVelocity;

    private float _shakeRemaining;
    private float _shakeDuration;
    private float _shakeMagnitude;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Définit la cible suivie et recadre immédiatement la caméra.</summary>
    public void SetTarget(Transform target)
    {
        _target = target;
        SnapToTarget();
    }

    /// <summary>Recadre instantanément (téléportation, floating origin).</summary>
    public void SnapToTarget()
    {
        if (_target == null) return;

        Vector3 desired = _target.position + offset;
        transform.position = desired;

        Vector3 lookAt = _target.position + lookOffset;
        if ((lookAt - desired).sqrMagnitude > 0.0001f)
            transform.rotation = Quaternion.LookRotation(lookAt - desired);

        _positionVelocity = Vector3.zero;
        _shakeRemaining = 0f;
    }

    /// <summary>Déclenche une secousse de la caméra.</summary>
    public void Shake(float magnitude, float duration)
    {
        if (magnitude <= 0f || duration <= 0f) return;

        _shakeMagnitude = Mathf.Max(_shakeMagnitude, magnitude);
        _shakeDuration = Mathf.Max(0.01f, duration);
        _shakeRemaining = _shakeDuration;
    }

    private void LateUpdate()
    {
        if (_target == null) return;

        Vector3 desired = _target.position + offset;
        Vector3 position = Vector3.SmoothDamp(
            transform.position,
            desired,
            ref _positionVelocity,
            positionSmoothTime);

        Vector3 lookAt = _target.position + lookOffset;
        Quaternion rotation = transform.rotation;

        if ((lookAt - position).sqrMagnitude > 0.0001f)
            rotation = Quaternion.LookRotation(lookAt - position);

        if (_shakeRemaining > 0f)
        {
            _shakeRemaining -= Time.deltaTime;

            float falloff = Mathf.Clamp01(_shakeRemaining / _shakeDuration);
            float strength = _shakeMagnitude * falloff;

            position += Random.insideUnitSphere * strength;
            rotation = Quaternion.Euler(
                rotation.eulerAngles + new Vector3(
                    Random.Range(-strength * 18f, strength * 18f),
                    Random.Range(-strength * 18f, strength * 18f),
                    0f));
        }

        transform.position = position;
        transform.rotation = rotation;
    }
}
