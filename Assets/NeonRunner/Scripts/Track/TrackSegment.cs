using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Un segment de piste. Construit son décor une seule fois (pooling),
/// puis place aléatoirement obstacles, pièces et power-ups à chaque
/// réutilisation. Les 3 voies ne sont jamais bloquées simultanément.
/// </summary>
public sealed class TrackSegment : MonoBehaviour
{
    [SerializeField] private float length = 34f;

    private static Material _floorMaterial;
    private static Material _railMaterial;
    private static Material _lineMaterial;

    private readonly List<Obstacle> _obstacles = new List<Obstacle>();
    private readonly List<Coin> _coins = new List<Coin>();
    private readonly List<PowerUp> _powerUps = new List<PowerUp>();

    private SegmentSpawner _owner;

    /// <summary>Construit un segment vierge (appelé uniquement au préchauffage du pool).</summary>
    public static TrackSegment Build(Transform parent, float segmentLength)
    {
        GameObject root = new GameObject("TrackSegment");
        root.transform.SetParent(parent, false);

        TrackSegment segment = root.AddComponent<TrackSegment>();
        segment.length = segmentLength;
        segment.BuildVisuals();
        return segment;
    }

    private void BuildVisuals()
    {
        EnsureMaterials();

        // Sol (le seul collider du segment).
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "Floor";
        floor.transform.SetParent(transform, false);
        floor.transform.localPosition = new Vector3(0f, -0.25f, length * 0.5f);
        floor.transform.localScale = new Vector3(9f, 0.5f, length);
        floor.GetComponent<Renderer>().sharedMaterial = _floorMaterial;

        // Rails néon.
        CreateRail(-1);
        CreateRail(1);

        // Séparateurs de voies.
        CreateLongLine(-1.3f);
        CreateLongLine(1.3f);

        // Lignes transversales décoratives.
        for (float z = 2.5f; z < length; z += 5f)
        {
            GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
            line.name = "CrossLine";
            DisableCollider(line);
            line.transform.SetParent(transform, false);
            line.transform.localPosition = new Vector3(0f, 0.01f, z);
            line.transform.localScale = new Vector3(9f, 0.02f, 0.06f);
            line.GetComponent<Renderer>().sharedMaterial = _lineMaterial;
        }
    }

    private void CreateRail(int side)
    {
        GameObject rail = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rail.name = "Rail";
        DisableCollider(rail);
        rail.transform.SetParent(transform, false);
        rail.transform.localPosition = new Vector3(side * 4.55f, 0.05f, length * 0.5f);
        rail.transform.localScale = new Vector3(0.12f, 0.12f, length);
        rail.GetComponent<Renderer>().sharedMaterial = _railMaterial;
    }

    private void CreateLongLine(float x)
    {
        GameObject line = GameObject.CreatePrimitive(PrimitiveType.Cube);
        line.name = "LaneLine";
        DisableCollider(line);
        line.transform.SetParent(transform, false);
        line.transform.localPosition = new Vector3(x, 0.01f, length * 0.5f);
        line.transform.localScale = new Vector3(0.06f, 0.02f, length);
        line.GetComponent<Renderer>().sharedMaterial = _lineMaterial;
    }

    private static void DisableCollider(GameObject go)
    {
        Collider collider = go.GetComponent<Collider>();
        if (collider != null) collider.enabled = false;
    }

    private static void EnsureMaterials()
    {
        if (_floorMaterial != null) return;

        _floorMaterial = EffectsManager.CreateNeonMaterial(new Color(0.025f, 0.035f, 0.07f), 1f);
        _railMaterial = EffectsManager.CreateNeonMaterial(new Color(0.1f, 0.85f, 1f), 3f);
        _lineMaterial = EffectsManager.CreateNeonMaterial(new Color(0.1f, 0.45f, 0.65f), 2f);
    }

    /// <summary>Remplit le segment avec du contenu aléatoire.</summary>
    public void Populate(SegmentSpawner owner, bool safe)
    {
        ClearItems();
        _owner = owner;

        if (safe)
        {
            PopulateSafeStart();
            return;
        }

        BuildRow(6f);
        BuildRow(16f);
        BuildRow(26f);

        // Power-up rare, placé entre deux rangées pour ne jamais chevaucher un obstacle.
        if (Random.value < 0.1f)
        {
            PowerUpType type = (PowerUpType)Random.Range(0, 3);
            int lane = Random.Range(0, 3);
            float z = Random.value < 0.5f ? 12f : 22f;

            PowerUp powerUp = _owner.SpawnPowerUp(type, lane, z, transform);
            powerUp.Prepare(this);
            _powerUps.Add(powerUp);
        }
    }

    private void PopulateSafeStart()
    {
        if (Random.value > 0.75f) return;

        int lane = Random.Range(0, 3);
        float z = Random.Range(12f, 20f);

        for (int i = 0; i < 5; i++)
        {
            Coin coin = _owner.SpawnCoin(lane, z + i * 1.3f, transform);
            coin.Prepare(this);
            _coins.Add(coin);
        }
    }

    private void BuildRow(float z)
    {
        // Certaines rangées sont volontairement vides pour respirer.
        if (Random.value > 0.8f) return;

        int laneA = Random.Range(0, 3);
        int laneB = (laneA + Random.Range(1, 3)) % 3;
        int obstacleCount = Random.value < 0.65f ? 1 : 2;

        SpawnObstacleAt(laneA, z);
        if (obstacleCount == 2)
            SpawnObstacleAt(laneB, z);

        // Pièces sur une voie libre.
        if (Random.value < 0.7f)
        {
            int freeLane = FindFreeLane(laneA, obstacleCount == 2 ? laneB : -1);

            if (freeLane >= 0)
            {
                for (int i = 0; i < 3; i++)
                {
                    Coin coin = _owner.SpawnCoin(freeLane, z + i * 1.2f, transform);
                    coin.Prepare(this);
                    _coins.Add(coin);
                }
            }
        }
    }

    private void SpawnObstacleAt(int lane, float z)
    {
        ObstacleType type;
        float roll = Random.value;

        if (roll < 0.34f)
            type = ObstacleType.Low;
        else if (roll < 0.67f)
            type = ObstacleType.High;
        else
            type = ObstacleType.Full;

        Obstacle obstacle = _owner.SpawnObstacle(type, lane, z, transform);
        _obstacles.Add(obstacle);
    }

    private int FindFreeLane(int blockedA, int blockedB)
    {
        int start = Random.Range(0, 3);

        for (int i = 0; i < 3; i++)
        {
            int lane = (start + i) % 3;
            if (lane != blockedA && lane != blockedB)
                return lane;
        }

        return -1;
    }

    /// <summary>Rend tout le contenu au pool avant de recycler le segment.</summary>
    public void Recycle()
    {
        ClearItems();
    }

    private void ClearItems()
    {
        if (_owner != null)
        {
            for (int i = 0; i < _obstacles.Count; i++)
                _owner.ReleaseObstacle(_obstacles[i]);

            for (int i = 0; i < _coins.Count; i++)
                _owner.ReleaseCoin(_coins[i]);

            for (int i = 0; i < _powerUps.Count; i++)
                _owner.ReleasePowerUp(_powerUps[i]);
        }

        _obstacles.Clear();
        _coins.Clear();
        _powerUps.Clear();
    }

    /// <summary>Appelé par une pièce ramassée.</summary>
    public void CollectCoin(Coin coin)
    {
        if (_owner == null) return;

        if (_coins.Remove(coin))
            _owner.ReleaseCoin(coin);
    }

    /// <summary>Appelé par un power-up ramassé.</summary>
    public void CollectPowerUp(PowerUp powerUp)
    {
        if (_owner == null) return;

        if (_powerUps.Remove(powerUp))
            _owner.ReleasePowerUp(powerUp);
    }
}
