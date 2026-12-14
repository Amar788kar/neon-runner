using UnityEngine;

/// <summary>
/// Contrôleur du joueur : avance automatiquement, change de voie, saute,
/// glisse, ramasse les pièces et gère les power-ups, le bouclier et la mort.
/// Utilise le CharacterController et l'ancien Input Manager.
/// </summary>
public sealed class PlayerController : MonoBehaviour
{
    public static PlayerController Instance { get; private set; }

    [Header("Voies")]
    [SerializeField] private float laneWidth = 2.6f;
    [SerializeField] private float laneChangeSpeed = 15f;

    [Header("Saut")]
    [SerializeField] private float jumpSpeed = 11.5f;
    [SerializeField] private float gravity = -32f;

    [Header("Glissade")]
    [SerializeField] private float slideDuration = 0.65f;

    [Header("Power-ups")]
    [SerializeField] private float magnetDuration = 8f;
    [SerializeField] private float shieldDuration = 15f;
    [SerializeField] private float slowDuration = 6f;
    [SerializeField] private float magnetRadius = 9f;
    [SerializeField] private float slowMultiplier = 0.6f;

    public float MagnetRadius => magnetRadius;
    public bool IsMagnetActive => _hasPowerUp && _activePowerUp == PowerUpType.Magnet;
    public bool HasShield => _shieldActive;
    public bool HasPowerUp => _hasPowerUp;
    public PowerUpType ActivePowerUp => _activePowerUp;
    public float PowerUpRemaining => _powerUpRemaining;
    public float PowerUpDuration => _powerUpDuration;
    public float SpeedMultiplier => _hasPowerUp && _activePowerUp == PowerUpType.Slow ? slowMultiplier : 1f;
    public Color SkinColor => _skinColor;
    public int CurrentLane => _targetLane;

    private CharacterController _controller;
    private Transform _visual;
    private Renderer _bodyRenderer;
    private Material _skinMaterial;
    private TrailRenderer _trail;
    private Color _skinColor = Color.cyan;

    private int _targetLane = 1;
    private float _verticalVelocity;
    private bool _isSliding;
    private float _slideTimer;

    private bool _hasPowerUp;
    private PowerUpType _activePowerUp;
    private float _powerUpRemaining;
    private float _powerUpDuration;
    private bool _shieldActive;

    private bool _dead;

    private void Awake()
    {
        Instance = this;

        _controller = GetComponent<CharacterController>();
        if (_controller == null)
            _controller = gameObject.AddComponent<CharacterController>();

        ConfigureController(false);

        try
        {
            gameObject.tag = "Player";
        }
        catch
        {
            // Le tag Player existe par défaut dans tout projet Unity.
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Crée le joueur et son visuel (appelé par le Bootstrap).</summary>
    public static PlayerController Create(Color color)
    {
        GameObject root = new GameObject("Player");
        PlayerController player = root.AddComponent<PlayerController>();
        player.BuildVisual(color);
        return player;
    }

    private void BuildVisual(Color color)
    {
        _skinColor = color;
        _skinMaterial = EffectsManager.CreateNeonMaterial(color, 3.2f);

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(transform, false);
        visual.transform.localPosition = new Vector3(0f, 1f, 0f);

        _visual = visual.transform;

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body";
        RemoveCollider(body);
        body.transform.SetParent(_visual, false);
        body.transform.localRotation = Quaternion.identity;
        body.transform.localScale = new Vector3(0.8f, 1f, 0.8f);

        _bodyRenderer = body.GetComponent<Renderer>();
        _bodyRenderer.sharedMaterial = _skinMaterial;

        GameObject visor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        visor.name = "Visor";
        RemoveCollider(visor);
        visor.transform.SetParent(_visual, false);
        visor.transform.localPosition = new Vector3(0f, 0.3f, 0.42f);
        visor.transform.localScale = new Vector3(0.55f, 0.16f, 0.18f);
        visor.GetComponent<Renderer>().sharedMaterial =
            EffectsManager.CreateNeonMaterial(Color.white, 4f);
    }

    private static void RemoveCollider(GameObject go)
    {
        Collider collider = go.GetComponent<Collider>();
        if (collider == null) return;

        collider.enabled = false;
        Object.Destroy(collider);
    }

    private void Update()
    {
        if (GameManager.Instance == null) return;

        if (GameManager.Instance.State != GameState.Playing)
        {
            UpdateDeathAnimation();
            return;
        }

        HandleInput();
        UpdateSlide();
        UpdatePowerUp();
        MovePlayer();
    }

    // ------------------------------------------------------------------
    // Entrées
    // ------------------------------------------------------------------

    private void HandleInput()
    {
        if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
            ChangeLane(-1);

        if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
            ChangeLane(1);

        if (Input.GetKeyDown(KeyCode.Space) ||
            Input.GetKeyDown(KeyCode.W) ||
            Input.GetKeyDown(KeyCode.UpArrow))
            Jump();

        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
            StartSlide();
    }

    private void ChangeLane(int direction)
    {
        int lane = Mathf.Clamp(_targetLane + direction, 0, 2);
        if (lane == _targetLane) return;

        _targetLane = lane;
        AudioManager.Instance?.PlaySfx(SfxId.Lane);
    }

    private void Jump()
    {
        if (!_controller.isGrounded) return;
        if (_isSliding) EndSlide();

        _verticalVelocity = jumpSpeed;
        AudioManager.Instance?.PlaySfx(SfxId.Jump);
    }

    private void StartSlide()
    {
        if (!_controller.isGrounded || _isSliding) return;

        _isSliding = true;
        _slideTimer = slideDuration;
        _verticalVelocity = -2f;
        ConfigureController(true);
        AudioManager.Instance?.PlaySfx(SfxId.Slide);
    }

    private void UpdateSlide()
    {
        if (!_isSliding) return;

        _slideTimer -= Time.deltaTime;
        if (_slideTimer <= 0f)
            EndSlide();
    }

    private void EndSlide()
    {
        if (!_isSliding) return;

        _isSliding = false;
        _slideTimer = 0f;
        ConfigureController(false);
    }

    /// <summary>Adapte la capsule et le visuel à la position debout ou glissée.</summary>
    private void ConfigureController(bool sliding)
    {
        if (_controller != null)
        {
            _controller.height = sliding ? 0.95f : 2f;
            _controller.radius = 0.42f;
            _controller.center = sliding
                ? new Vector3(0f, 0.475f, 0f)
                : new Vector3(0f, 1f, 0f);
            _controller.slopeLimit = 45f;
            _controller.stepOffset = 0.35f;
            _controller.skinWidth = 0.04f;
        }

        if (_visual == null) return;

        _visual.localPosition = sliding
            ? new Vector3(0f, 0.5f, 0f)
            : new Vector3(0f, 1f, 0f);
        _visual.localScale = sliding
            ? new Vector3(1f, 0.5f, 1f)
            : Vector3.one;
    }

    // ------------------------------------------------------------------
    // Déplacement
    // ------------------------------------------------------------------

    private void MovePlayer()
    {
        float targetX = (_targetLane - 1) * laneWidth;
        float newX = Mathf.MoveTowards(
            transform.position.x,
            targetX,
            laneChangeSpeed * Time.deltaTime);

        if (_controller.isGrounded && _verticalVelocity < 0f)
            _verticalVelocity = -2f;

        _verticalVelocity += gravity * Time.deltaTime;
        _verticalVelocity = Mathf.Max(_verticalVelocity, -45f);

        float forward = GameManager.Instance.CurrentSpeed * SpeedMultiplier * Time.deltaTime;

        Vector3 motion = new Vector3(
            newX - transform.position.x,
            _verticalVelocity * Time.deltaTime,
            forward);

        _controller.Move(motion);
    }

    // ------------------------------------------------------------------
    // Power-ups
    // ------------------------------------------------------------------

    public void ActivatePowerUp(PowerUpType type)
    {
        _activePowerUp = type;
        _hasPowerUp = true;

        switch (type)
        {
            case PowerUpType.Magnet:
                _powerUpDuration = magnetDuration;
                break;

            case PowerUpType.Shield:
                _powerUpDuration = shieldDuration;
                _shieldActive = true;
                break;

            default:
                _powerUpDuration = slowDuration;
                break;
        }

        _powerUpRemaining = _powerUpDuration;
    }

    private void UpdatePowerUp()
    {
        if (!_hasPowerUp) return;

        _powerUpRemaining -= Time.deltaTime;
        if (_powerUpRemaining > 0f) return;

        ClearPowerUp();
    }

    private void ClearPowerUp()
    {
        _hasPowerUp = false;
        _shieldActive = false;
        _powerUpRemaining = 0f;
    }

    // ------------------------------------------------------------------
    // Collisions et mort
    // ------------------------------------------------------------------

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            return;

        Obstacle obstacle = hit.collider.GetComponent<Obstacle>();
        if (obstacle != null)
            obstacle.HitPlayer(this);
    }

    /// <summary>Appelé par un obstacle touché.</summary>
    public void HandleObstacleHit(Obstacle obstacle)
    {
        if (_dead) return;
        if (GameManager.Instance == null || GameManager.Instance.State != GameState.Playing)
            return;

        if (_shieldActive)
        {
            _shieldActive = false;
            ClearPowerUp();

            if (obstacle != null) obstacle.Break();

            Vector3 position = obstacle != null ? obstacle.transform.position : transform.position;
            EffectsManager.Instance?.PlayBurst(position + Vector3.up, new Color(0.1f, 0.9f, 1f), 30);
            EffectsManager.Instance?.Shake(0.3f, 0.3f);
            AudioManager.Instance?.PlaySfx(SfxId.ShieldBreak);
            return;
        }

        Die();
    }

    private void Die()
    {
        if (_dead) return;
        _dead = true;

        EffectsManager.Instance?.PlayBurst(transform.position + Vector3.up, new Color(1f, 0.1f, 0.2f), 40);
        EffectsManager.Instance?.Shake(0.6f, 0.5f);
        AudioManager.Instance?.PlaySfx(SfxId.Hit);

        if (_trail != null) _trail.emitting = false;

        GameManager.Instance?.EndRun();
    }

    private void UpdateDeathAnimation()
    {
        if (!_dead || _visual == null) return;

        // Chute visuelle purement décorative.
        _visual.Rotate(0f, 0f, 260f * Time.deltaTime, Space.Self);
        _visual.localPosition = Vector3.Lerp(
            _visual.localPosition,
            new Vector3(0f, 0.35f, 0f),
            6f * Time.deltaTime);
    }

    // ------------------------------------------------------------------
    // Réinitialisation et skin
    // ------------------------------------------------------------------

    /// <summary>Remet le joueur à l'état initial (menu / nouvelle partie).</summary>
    public void ResetPlayer()
    {
        _dead = false;
        _isSliding = false;
        _slideTimer = 0f;
        _verticalVelocity = 0f;
        _targetLane = 1;
        _hasPowerUp = false;
        _shieldActive = false;
        _powerUpRemaining = 0f;

        if (_controller != null) _controller.enabled = false;
        transform.position = new Vector3(0f, 0.02f, 0f);
        transform.rotation = Quaternion.identity;
        if (_controller != null) _controller.enabled = true;

        ConfigureController(false);

        if (_visual != null)
        {
            _visual.localRotation = Quaternion.identity;
            _visual.localPosition = new Vector3(0f, 1f, 0f);
            _visual.localScale = Vector3.one;
        }

        if (_trail != null)
        {
            _trail.Clear();
            _trail.emitting = true;
        }
    }

    /// <summary>Change la couleur du skin (boutique).</summary>
    public void SetSkinColor(Color color)
    {
        _skinColor = color;

        if (_skinMaterial != null)
            EffectsManager.ApplyNeonColor(_skinMaterial, color, 3.2f);

        if (_trail != null)
        {
            _trail.startColor = color;
            _trail.endColor = new Color(color.r, color.g, color.b, 0f);
        }
    }

    /// <summary>Fourni par l'EffectsManager pour teinter la traînée.</summary>
    public void SetTrail(TrailRenderer trail)
    {
        _trail = trail;

        if (_trail == null) return;

        _trail.startColor = _skinColor;
        _trail.endColor = new Color(_skinColor.r, _skinColor.g, _skinColor.b, 0f);
    }
}
