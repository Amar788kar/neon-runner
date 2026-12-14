using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Génère une piste infinie devant le joueur avec object pooling.
/// Aucun Instantiate/Destroy pendant la partie : segments, obstacles,
/// pièces et power-ups sont recyclés. Un floating origin simple remet
/// régulièrement le monde près de l'origine pour éviter les imprécisions.
/// </summary>
public sealed class SegmentSpawner : MonoBehaviour
{
    [Header("Piste")]
    [Tooltip("Longueur d'un segment en unités.")]
    [SerializeField] private float segmentLength = 34f;
    [Tooltip("Doit correspondre au laneWidth du PlayerController.")]
    [SerializeField] private float laneWidth = 2.6f;
    [SerializeField] private float viewAhead = 190f;
    [SerializeField] private float recycleBehind = 45f;
    [SerializeField] private float safeStartDistance = 45f;

    [Header("Floating origin")]
    [SerializeField] private float originThreshold = 140f;
    [SerializeField] private float originResetZ = 10f;

    [Header("Pools")]
    [SerializeField] private int segmentPrewarm = 10;
    [SerializeField] private int obstaclePrewarm = 80;
    [SerializeField] private int coinPrewarm = 160;
    [SerializeField] private int powerUpPrewarm = 8;

    private Transform _player;
    private Transform _segmentPoolRoot;
    private Transform _obstaclePoolRoot;
    private Transform _coinPoolRoot;
    private Transform _powerUpPoolRoot;

    private ObjectPool<TrackSegment> _segmentPool;
    private ObjectPool<Obstacle> _obstaclePool;
    private ObjectPool<Coin> _coinPool;
    private ObjectPool<PowerUp> _powerUpPool;

    private readonly List<TrackSegment> _activeSegments = new List<TrackSegment>();

    private float _nextSpawnZ;
    private float _spawnedDistance;

    /// <summary>Créé par le Bootstrap après le joueur.</summary>
    public void Initialize(Transform player)
    {
        if (_segmentPool != null) return;

        _player = player;

        _segmentPoolRoot = CreatePoolRoot("Pool_Segments");
        _obstaclePoolRoot = CreatePoolRoot("Pool_Obstacles");
        _coinPoolRoot = CreatePoolRoot("Pool_Coins");
        _powerUpPoolRoot = CreatePoolRoot("Pool_PowerUps");

        _segmentPool = new ObjectPool<TrackSegment>(
            () => TrackSegment.Build(_segmentPoolRoot, segmentLength),
            _segmentPoolRoot,
            segmentPrewarm);

        _obstaclePool = new ObjectPool<Obstacle>(
            () => Obstacle.Build(_obstaclePoolRoot),
            _obstaclePoolRoot,
            obstaclePrewarm);

        _coinPool = new ObjectPool<Coin>(
            () => Coin.Build(_coinPoolRoot),
            _coinPoolRoot,
            coinPrewarm);

        _powerUpPool = new ObjectPool<PowerUp>(
            () => PowerUp.Build(_powerUpPoolRoot),
            _powerUpPoolRoot,
            powerUpPrewarm);
    }

    private Transform CreatePoolRoot(string poolName)
    {
        GameObject root = new GameObject(poolName);
        root.transform.SetParent(transform, false);
        return root.transform;
    }

    private void Update()
    {
        if (_player == null || _segmentPool == null) return;

        // Pendant la pause, Time.timeScale est à 0 : inutile de faire quoi que ce soit.
        if (GameManager.Instance != null && GameManager.Instance.State == GameState.Paused)
            return;

        ApplyFloatingOrigin();
        SpawnAhead();
        RecycleBehind();
    }

    /// <summary>Reconstruit entièrement la piste (menu / nouvelle partie).</summary>
    public void ResetTrack()
    {
        if (_segmentPool == null || _player == null) return;

        for (int i = 0; i < _activeSegments.Count; i++)
        {
            TrackSegment segment = _activeSegments[i];
            segment.Recycle();
            _segmentPool.Release(segment);
        }
        _activeSegments.Clear();

        _nextSpawnZ = _player.position.z - 10f;
        _spawnedDistance = 0f;

        SpawnAhead();
    }

    private void SpawnAhead()
    {
        float limit = _player.position.z + viewAhead;
        int guard = 0;

        while (_nextSpawnZ < limit && guard < 64)
        {
            guard++;

            TrackSegment segment = _segmentPool.Get();
            segment.transform.SetParent(transform, false);
            segment.transform.position = new Vector3(0f, 0f, _nextSpawnZ);
            segment.transform.rotation = Quaternion.identity;

            // Les premiers mètres sont sans obstacle.
            bool safe = _spawnedDistance < safeStartDistance;
            segment.Populate(this, safe);

            _activeSegments.Add(segment);
            _nextSpawnZ += segmentLength;
            _spawnedDistance += segmentLength;
        }
    }

    private void RecycleBehind()
    {
        float limit = _player.position.z - recycleBehind;

        for (int i = _activeSegments.Count - 1; i >= 0; i--)
        {
            TrackSegment segment = _activeSegments[i];

            if (segment.transform.position.z + segmentLength < limit)
            {
                segment.Recycle();
                _segmentPool.Release(segment);
                _activeSegments.RemoveAt(i);
            }
        }
    }

    /// <summary>
    /// Déplace joueur + piste vers l'origine quand le joueur avance trop.
    /// La distance de jeu est calculée dans GameManager, donc elle n'est pas affectée.
    /// </summary>
    private void ApplyFloatingOrigin()
    {
        if (_player.position.z < originThreshold) return;

        float shift = _player.position.z - originResetZ;
        if (shift <= 0f) return;

        CharacterController controller = _player.GetComponent<CharacterController>();
        if (controller != null) controller.enabled = false;
        _player.position -= new Vector3(0f, 0f, shift);
        if (controller != null) controller.enabled = true;

        for (int i = 0; i < _activeSegments.Count; i++)
            _activeSegments[i].transform.position -= new Vector3(0f, 0f, shift);

        _nextSpawnZ -= shift;

        TrailRenderer trail = _player.GetComponent<TrailRenderer>();
        if (trail != null) trail.Clear();

        CameraFollow.Instance?.SnapToTarget();
    }

    /// <summary>Position X d'une voie (0 = gauche, 1 = centre, 2 = droite).</summary>
    public float LaneX(int lane)
    {
        return (lane - 1) * laneWidth;
    }

    /// <summary>Récupère et configure un obstacle depuis le pool.</summary>
    public Obstacle SpawnObstacle(ObstacleType type, int lane, float localZ, Transform parent)
    {
        Obstacle obstacle = _obstaclePool.Get();
        obstacle.transform.SetParent(parent, false);
        obstacle.transform.localPosition = new Vector3(LaneX(lane), 0f, localZ);
        obstacle.transform.localRotation = Quaternion.identity;
        obstacle.Configure(type);
        return obstacle;
    }

    /// <summary>Récupère une pièce depuis le pool.</summary>
    public Coin SpawnCoin(int lane, float localZ, Transform parent)
    {
        Coin coin = _coinPool.Get();
        coin.transform.SetParent(parent, false);
        coin.transform.localPosition = new Vector3(LaneX(lane), 0.9f, localZ);
        coin.transform.localRotation = Quaternion.identity;
        return coin;
    }

    /// <summary>Récupère et configure un power-up depuis le pool.</summary>
    public PowerUp SpawnPowerUp(PowerUpType type, int lane, float localZ, Transform parent)
    {
        PowerUp powerUp = _powerUpPool.Get();
        powerUp.transform.SetParent(parent, false);
        powerUp.transform.localPosition = new Vector3(LaneX(lane), 1.1f, localZ);
        powerUp.transform.localRotation = Quaternion.identity;
        powerUp.Configure(type);
        return powerUp;
    }

    public void ReleaseObstacle(Obstacle obstacle)
    {
        _obstaclePool.Release(obstacle);
    }

    public void ReleaseCoin(Coin coin)
    {
        _coinPool.Release(coin);
    }

    public void ReleasePowerUp(PowerUp powerUp)
    {
        _powerUpPool.Release(powerUp);
    }
}
