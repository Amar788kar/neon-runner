using System;
using UnityEngine;

/// <summary>États possibles du jeu.</summary>
public enum GameState
{
    Menu,
    Playing,
    Paused,
    GameOver
}

/// <summary>
/// Gestionnaire central : état du jeu, score, distance, pièces, vitesse,
/// meilleur score et sauvegarde PlayerPrefs. Il expose des événements
/// auxquels l'interface s'abonne (aucune référence manuelle en Inspector).
/// </summary>
public sealed class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Vitesse")]
    [Tooltip("Vitesse de départ en mètres par seconde.")]
    [SerializeField] private float baseSpeed = 11f;
    [Tooltip("Vitesse maximale atteignable.")]
    [SerializeField] private float maxSpeed = 26f;
    [Tooltip("Accélération par mètre parcouru.")]
    [SerializeField] private float accelerationPerMeter = 0.012f;

    [Header("Score")]
    [Tooltip("Points accordés par pièce ramassée.")]
    [SerializeField] private int coinScoreValue = 10;

    private const string BestScoreKey = "NeonRunner.BestScore";
    private const string TotalCoinsKey = "NeonRunner.TotalCoins";

    public GameState State { get; private set; } = GameState.Menu;
    public int Score { get; private set; }
    public int Distance { get; private set; }
    public int Coins { get; private set; }
    public int TotalCoins { get; private set; }
    public int BestScore { get; private set; }
    public float CurrentSpeed { get; private set; }

    public event Action<GameState> StateChanged;
    public event Action<int> ScoreChanged;
    public event Action<int> DistanceChanged;
    public event Action<int> CoinsChanged;
    public event Action<int> TotalCoinsChanged;
    public event Action<int> BestScoreChanged;

    private PlayerController _player;
    private SegmentSpawner _spawner;
    private CameraFollow _cameraRig;

    private float _runDistance;
    private int _lastMeter;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        BestScore = PlayerPrefs.GetInt(BestScoreKey, 0);
        TotalCoins = PlayerPrefs.GetInt(TotalCoinsKey, 0);
        CurrentSpeed = baseSpeed;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Branche les références créées par le Bootstrap.</summary>
    public void Bind(PlayerController player, SegmentSpawner spawner, CameraFollow cameraRig)
    {
        _player = player;
        _spawner = spawner;
        _cameraRig = cameraRig;
    }

    private void Update()
    {
        if (State != GameState.Playing) return;

        float multiplier = _player != null ? _player.SpeedMultiplier : 1f;
        _runDistance += CurrentSpeed * multiplier * Time.deltaTime;
        CurrentSpeed = Mathf.Min(maxSpeed, baseSpeed + _runDistance * accelerationPerMeter);

        int meters = Mathf.FloorToInt(_runDistance);
        if (meters == _lastMeter) return;

        _lastMeter = meters;
        Distance = meters;
        DistanceChanged?.Invoke(Distance);
        RecomputeScore();
    }

    /// <summary>Lance une nouvelle partie depuis le menu ou le Game Over.</summary>
    public void StartGame()
    {
        Time.timeScale = 1f;
        ResetRun();

        if (_player != null) _player.ResetPlayer();
        if (_spawner != null) _spawner.ResetTrack();
        if (_cameraRig != null) _cameraRig.SnapToTarget();

        SetState(GameState.Playing);
    }

    /// <summary>Alias utilisé par le bouton REJOUER.</summary>
    public void Restart()
    {
        StartGame();
    }

    /// <summary>Retour au menu principal.</summary>
    public void ReturnToMenu()
    {
        Time.timeScale = 1f;
        ResetRun();

        if (_player != null) _player.ResetPlayer();
        if (_spawner != null) _spawner.ResetTrack();
        if (_cameraRig != null) _cameraRig.SnapToTarget();

        SetState(GameState.Menu);
    }

    /// <summary>Appelé par le Bootstrap pour afficher le menu au démarrage.</summary>
    public void EnterMenu()
    {
        ReturnToMenu();
    }

    /// <summary>Met le jeu en pause ou le reprend.</summary>
    public void TogglePause()
    {
        if (State == GameState.Playing)
        {
            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }
        else if (State == GameState.Paused)
        {
            Time.timeScale = 1f;
            SetState(GameState.Playing);
        }
    }

    /// <summary>Termine la partie : sauvegarde pièces et meilleur score.</summary>
    public void EndRun()
    {
        if (State != GameState.Playing) return;

        TotalCoins += Coins;
        PlayerPrefs.SetInt(TotalCoinsKey, TotalCoins);
        TotalCoinsChanged?.Invoke(TotalCoins);

        if (Score > BestScore)
        {
            BestScore = Score;
            PlayerPrefs.SetInt(BestScoreKey, BestScore);
            BestScoreChanged?.Invoke(BestScore);
        }

        PlayerPrefs.Save();
        SetState(GameState.GameOver);
    }

    /// <summary>Ajoute une pièce à la partie en cours.</summary>
    public void AddCoin()
    {
        if (State != GameState.Playing) return;

        Coins++;
        CoinsChanged?.Invoke(Coins);
        RecomputeScore();
    }

    /// <summary>Tente de dépenser des pièces persistantes (boutique).</summary>
    public bool TrySpendCoins(int price)
    {
        if (price <= 0) return true;
        if (TotalCoins < price) return false;

        TotalCoins -= price;
        PlayerPrefs.SetInt(TotalCoinsKey, TotalCoins);
        PlayerPrefs.Save();
        TotalCoinsChanged?.Invoke(TotalCoins);
        return true;
    }

    private void RecomputeScore()
    {
        Score = Distance + Coins * coinScoreValue;
        ScoreChanged?.Invoke(Score);
    }

    private void ResetRun()
    {
        _runDistance = 0f;
        _lastMeter = 0;
        Distance = 0;
        Coins = 0;
        Score = 0;
        CurrentSpeed = baseSpeed;

        DistanceChanged?.Invoke(Distance);
        CoinsChanged?.Invoke(Coins);
        ScoreChanged?.Invoke(Score);
    }

    private void SetState(GameState state)
    {
        State = state;
        StateChanged?.Invoke(State);
    }
}
