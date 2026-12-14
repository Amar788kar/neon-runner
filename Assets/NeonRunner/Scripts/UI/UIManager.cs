using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Construit toute l'interface par code : HUD, menu, pause, Game Over et
/// boutique. Aucune référence à glisser dans l'Inspector.
/// </summary>
public sealed class UIManager : MonoBehaviour
{
    [SerializeField] private Vector2 referenceResolution = new Vector2(1920f, 1080f);

    private Font _font;
    private ShopManager _shop;

    private Transform _canvasTransform;

    private GameObject _hudRoot;
    private Text _scoreText;
    private Text _distanceText;
    private Text _coinsText;

    private GameObject _powerUpRoot;
    private Image _powerUpFill;
    private Text _powerUpLabel;

    private GameObject _menuRoot;
    private Text _menuBestText;
    private Text _menuCoinsText;

    private GameObject _gameOverRoot;
    private Text _gameOverScore;
    private Text _gameOverBest;
    private Text _gameOverCoins;

    private GameObject _pauseRoot;

    private GameObject _shopRoot;
    private Text _shopTotalText;
    private Button[] _skinButtons;
    private Text[] _skinLabels;

    private bool _shopOpen;

    private void Awake()
    {
        _font = LoadFont();
        _shop = ShopManager.Instance;

        EnsureEventSystem();
        BuildCanvas();
        BuildHud();
        BuildMenu();
        BuildGameOver();
        BuildPause();
        BuildShop();

        Subscribe();
        RefreshMenuValues();

        GameState state = GameManager.Instance != null ? GameManager.Instance.State : GameState.Menu;
        OnStateChanged(state);
    }

    private void OnDestroy()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null)
        {
            gm.StateChanged -= OnStateChanged;
            gm.ScoreChanged -= OnScoreChanged;
            gm.DistanceChanged -= OnDistanceChanged;
            gm.CoinsChanged -= OnCoinsChanged;
            gm.TotalCoinsChanged -= OnTotalCoinsChanged;
            gm.BestScoreChanged -= OnBestScoreChanged;
        }

        if (_shop != null)
            _shop.Changed -= RefreshShop;
    }

    private void Update()
    {
        if (_powerUpRoot == null) return;

        PlayerController player = PlayerController.Instance;
        GameManager gm = GameManager.Instance;

        bool visible = player != null && player.HasPowerUp && gm != null &&
                       (gm.State == GameState.Playing || gm.State == GameState.Paused);

        _powerUpRoot.SetActive(visible);
        if (!visible) return;

        float duration = Mathf.Max(0.01f, player.PowerUpDuration);
        _powerUpFill.fillAmount = Mathf.Clamp01(player.PowerUpRemaining / duration);
        _powerUpFill.color = PowerUpColor(player.ActivePowerUp);
        _powerUpLabel.text = PowerUpName(player.ActivePowerUp) + "  " +
                             player.PowerUpRemaining.ToString("0.0") + " s";
    }

    private void Subscribe()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null)
        {
            gm.StateChanged += OnStateChanged;
            gm.ScoreChanged += OnScoreChanged;
            gm.DistanceChanged += OnDistanceChanged;
            gm.CoinsChanged += OnCoinsChanged;
            gm.TotalCoinsChanged += OnTotalCoinsChanged;
            gm.BestScoreChanged += OnBestScoreChanged;
        }

        if (_shop != null)
            _shop.Changed += RefreshShop;
    }

    private void OnStateChanged(GameState state)
    {
        if (state != GameState.Menu)
            _shopOpen = false;

        UpdatePanels(state);

        if (state == GameState.GameOver)
        {
            GameManager gm = GameManager.Instance;
            if (gm != null)
            {
                _gameOverScore.text = "SCORE : " + gm.Score;
                _gameOverBest.text = "MEILLEUR : " + gm.BestScore;
                _gameOverCoins.text = "PIÈCES GAGNÉES : +" + gm.Coins;
            }
        }
        else if (state == GameState.Menu)
        {
            RefreshMenuValues();
            RefreshShop();
        }
    }

    private void UpdatePanels(GameState state)
    {
        bool menu = state == GameState.Menu;
        bool playing = state == GameState.Playing;
        bool paused = state == GameState.Paused;
        bool gameOver = state == GameState.GameOver;

        _hudRoot.SetActive(playing || paused);
        _menuRoot.SetActive(menu && !_shopOpen);
        _shopRoot.SetActive(menu && _shopOpen);
        _pauseRoot.SetActive(paused);
        _gameOverRoot.SetActive(gameOver);
    }

    private void ShowShop(bool show)
    {
        _shopOpen = show;

        if (show)
            RefreshShop();

        if (GameManager.Instance != null)
            UpdatePanels(GameManager.Instance.State);
    }

    private void RefreshShop()
    {
        if (_shop == null) return;

        GameManager gm = GameManager.Instance;
        if (_shopTotalText != null && gm != null)
            _shopTotalText.text = "PIÈCES DISPONIBLES : " + gm.TotalCoins;

        if (_skinButtons == null) return;

        for (int i = 0; i < _skinButtons.Length && i < _shop.SkinCount; i++)
        {
            ShopManager.Skin skin = _shop.GetSkin(i);
            bool unlocked = _shop.IsUnlocked(i);
            bool selected = _shop.IsSelected(i);

            string status = selected ? "ÉQUIPÉ" : (unlocked ? "DÉBLOQUÉ" : skin.Price + " PIÈCES");
            _skinLabels[i].text = skin.Name + "\n" + status;

            Image image = _skinButtons[i].GetComponent<Image>();
            Color color = skin.Color;
            color.a = unlocked ? 1f : 0.35f;
            image.color = color;

            _skinLabels[i].color = unlocked ? Color.white : new Color(1f, 1f, 1f, 0.65f);
        }
    }

    private void OnSkinClicked(int index)
    {
        if (_shop != null)
            _shop.SelectOrBuy(index);
    }

    private void RefreshMenuValues()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (_menuBestText != null)
            _menuBestText.text = "MEILLEUR SCORE : " + gm.BestScore;

        if (_menuCoinsText != null)
            _menuCoinsText.text = "PIÈCES : " + gm.TotalCoins;

        if (_shopTotalText != null)
            _shopTotalText.text = "PIÈCES DISPONIBLES : " + gm.TotalCoins;
    }

    private void OnScoreChanged(int score)
    {
        if (_scoreText != null) _scoreText.text = "SCORE " + score;
    }

    private void OnDistanceChanged(int distance)
    {
        if (_distanceText != null) _distanceText.text = distance + " m";
    }

    private void OnCoinsChanged(int coins)
    {
        if (_coinsText != null) _coinsText.text = "PIÈCES " + coins;
    }

    private void OnTotalCoinsChanged(int total)
    {
        if (_menuCoinsText != null) _menuCoinsText.text = "PIÈCES : " + total;
        if (_shopTotalText != null) _shopTotalText.text = "PIÈCES DISPONIBLES : " + total;
    }

    private void OnBestScoreChanged(int best)
    {
        if (_menuBestText != null) _menuBestText.text = "MEILLEUR SCORE : " + best;
    }

    // ------------------------------------------------------------------
    // Construction de l'UI
    // ------------------------------------------------------------------

    private void BuildCanvas()
    {
        GameObject go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = referenceResolution;
        scaler.matchWidthOrHeight = 0.5f;

        _canvasTransform = go.transform;
    }

    private void BuildHud()
    {
        _hudRoot = CreatePanel("HUD", _canvasTransform, Color.clear, false);

        _scoreText = CreateText(_hudRoot.transform, "Score", "SCORE 0", 42, TextAnchor.MiddleLeft, new Color(0.2f, 1f, 1f));
        Place(_scoreText.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(600f, 70f));

        _distanceText = CreateText(_hudRoot.transform, "Distance", "0 m", 34, TextAnchor.MiddleCenter, Color.white);
        Place(_distanceText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(400f, 70f));

        _coinsText = CreateText(_hudRoot.transform, "Coins", "PIÈCES 0", 38, TextAnchor.MiddleRight, new Color(1f, 0.85f, 0.15f));
        Place(_coinsText.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -30f), new Vector2(500f, 70f));

        _powerUpRoot = CreatePanel("PowerUpBar", _hudRoot.transform, new Color(0f, 0f, 0f, 0.55f), false);
        Place(_powerUpRoot.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(520f, 64f));

        GameObject fillGo = new GameObject("Fill", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        fillGo.transform.SetParent(_powerUpRoot.transform, false);

        RectTransform fillRect = fillGo.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = new Vector2(4f, 4f);
        fillRect.offsetMax = new Vector2(-4f, -4f);

        _powerUpFill = fillGo.GetComponent<Image>();
        _powerUpFill.type = Image.Type.Filled;
        _powerUpFill.fillMethod = Image.FillMethod.Horizontal;
        _powerUpFill.fillOrigin = (int)Image.OriginHorizontal.Left;
        _powerUpFill.raycastTarget = false;
        _powerUpFill.color = new Color(0.2f, 1f, 1f);

        _powerUpLabel = CreateText(_powerUpRoot.transform, "Label", "", 26, TextAnchor.MiddleCenter, Color.white);
        Place(_powerUpLabel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(500f, 64f));

        _powerUpRoot.SetActive(false);
    }

    private void BuildMenu()
    {
        _menuRoot = CreatePanel("Menu", _canvasTransform, new Color(0.01f, 0.01f, 0.04f, 0.94f), true);

        Text title = CreateText(_menuRoot.transform, "Title", "NEON RUNNER", 110, TextAnchor.MiddleCenter, new Color(0.1f, 0.95f, 1f));
        Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 240f), new Vector2(1400f, 160f));

        Outline outline = title.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0f, 0.7f, 1f, 0.8f);
        outline.effectDistance = new Vector2(5f, -5f);

        Text subtitle = CreateText(_menuRoot.transform, "Subtitle", "COUREZ. ESQUIVEZ. SURVIVEZ.", 32, TextAnchor.MiddleCenter, new Color(0.7f, 0.8f, 1f));
        Place(subtitle.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(1000f, 60f));

        _menuBestText = CreateText(_menuRoot.transform, "Best", "MEILLEUR SCORE : 0", 36, TextAnchor.MiddleCenter, Color.white);
        Place(_menuBestText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(800f, 60f));

        _menuCoinsText = CreateText(_menuRoot.transform, "Coins", "PIÈCES : 0", 34, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.15f));
        Place(_menuCoinsText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(800f, 60f));

        CreateButton(_menuRoot.transform, "PlayButton", "JOUER", new Vector2(0f, -130f), new Vector2(380f, 92f), new Color(0.05f, 0.7f, 0.8f), () => GameManager.Instance?.StartGame());
        CreateButton(_menuRoot.transform, "ShopButton", "BOUTIQUE", new Vector2(0f, -245f), new Vector2(380f, 92f), new Color(0.6f, 0.1f, 0.7f), () => ShowShop(true));

        Text hint = CreateText(_menuRoot.transform, "Hint", "A / D ou flèches : changer de voie   •   Espace : sauter   •   S / ↓ : glisser", 24, TextAnchor.MiddleCenter, new Color(0.6f, 0.7f, 0.9f));
        Place(hint.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 50f), new Vector2(1400f, 50f));
    }

    private void BuildGameOver()
    {
        _gameOverRoot = CreatePanel("GameOver", _canvasTransform, new Color(0.04f, 0.01f, 0.02f, 0.94f), true);

        Text title = CreateText(_gameOverRoot.transform, "Title", "GAME OVER", 100, TextAnchor.MiddleCenter, new Color(1f, 0.15f, 0.3f));
        Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(1200f, 150f));

        Outline outline = title.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 0f, 0.2f, 0.5f);
        outline.effectDistance = new Vector2(5f, -5f);

        _gameOverScore = CreateText(_gameOverRoot.transform, "Score", "SCORE : 0", 48, TextAnchor.MiddleCenter, Color.white);
        Place(_gameOverScore.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(800f, 70f));

        _gameOverBest = CreateText(_gameOverRoot.transform, "Best", "MEILLEUR : 0", 34, TextAnchor.MiddleCenter, new Color(0.6f, 0.9f, 1f));
        Place(_gameOverBest.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(800f, 60f));

        _gameOverCoins = CreateText(_gameOverRoot.transform, "Coins", "PIÈCES GAGNÉES : +0", 32, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.15f));
        Place(_gameOverCoins.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -55f), new Vector2(800f, 60f));

        CreateButton(_gameOverRoot.transform, "ReplayButton", "REJOUER", new Vector2(0f, -170f), new Vector2(380f, 92f), new Color(0.05f, 0.7f, 0.8f), () => GameManager.Instance?.Restart());
        CreateButton(_gameOverRoot.transform, "MenuButton", "MENU", new Vector2(0f, -285f), new Vector2(380f, 92f), new Color(0.35f, 0.15f, 0.55f), () => GameManager.Instance?.ReturnToMenu());
    }

    private void BuildPause()
    {
        _pauseRoot = CreatePanel("Pause", _canvasTransform, new Color(0f, 0.01f, 0.04f, 0.85f), true);

        Text title = CreateText(_pauseRoot.transform, "Title", "PAUSE", 96, TextAnchor.MiddleCenter, new Color(0.1f, 0.9f, 1f));
        Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 180f), new Vector2(900f, 140f));

        CreateButton(_pauseRoot.transform, "ResumeButton", "REPRENDRE", new Vector2(0f, -40f), new Vector2(380f, 92f), new Color(0.05f, 0.7f, 0.8f), () => GameManager.Instance?.TogglePause());
        CreateButton(_pauseRoot.transform, "MenuButton", "MENU", new Vector2(0f, -160f), new Vector2(380f, 92f), new Color(0.35f, 0.15f, 0.55f), () => GameManager.Instance?.ReturnToMenu());
    }

    private void BuildShop()
    {
        _shopRoot = CreatePanel("Shop", _canvasTransform, new Color(0.02f, 0.01f, 0.06f, 0.96f), true);

        Text title = CreateText(_shopRoot.transform, "Title", "BOUTIQUE", 88, TextAnchor.MiddleCenter, new Color(1f, 0.4f, 0.9f));
        Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 300f), new Vector2(1000f, 130f));

        _shopTotalText = CreateText(_shopRoot.transform, "TotalCoins", "PIÈCES DISPONIBLES : 0", 34, TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.15f));
        Place(_shopTotalText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(1000f, 60f));

        int count = _shop != null ? _shop.SkinCount : 4;
        _skinButtons = new Button[count];
        _skinLabels = new Text[count];

        const float spacing = 340f;
        float startX = -(count - 1) * spacing * 0.5f;

        for (int i = 0; i < count; i++)
        {
            int index = i;
            Button button = CreateButton(
                _shopRoot.transform,
                "Skin" + i,
                "",
                new Vector2(startX + i * spacing, 20f),
                new Vector2(300f, 240f),
                Color.white,
                () => OnSkinClicked(index));

            Text label = button.GetComponentInChildren<Text>();
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.fontSize = 28;

            _skinButtons[i] = button;
            _skinLabels[i] = label;
        }

        CreateButton(_shopRoot.transform, "CloseButton", "FERMER", new Vector2(0f, -310f), new Vector2(380f, 92f), new Color(0.35f, 0.15f, 0.55f), () => ShowShop(false));
    }

    // ------------------------------------------------------------------
    // Helpers UI
    // ------------------------------------------------------------------

    private GameObject CreatePanel(string name, Transform parent, Color color, bool interactive)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = interactive;

        return go;
    }

    private Text CreateText(Transform parent, string name, string content, int size, TextAnchor anchor, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        go.transform.SetParent(parent, false);

        Text text = go.GetComponent<Text>();
        text.font = _font;
        text.text = content;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = anchor;
        text.color = color;
        text.raycastTarget = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;

        return text;
    }

    private Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size, Color color, Action onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), position, size);

        Image image = go.GetComponent<Image>();
        image.color = color;

        Button button = go.GetComponent<Button>();
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.85f, 0.95f, 1f, 1f);
        colors.pressedColor = new Color(0.7f, 0.85f, 1f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(1f, 1f, 1f, 0.3f);
        button.colors = colors;

        button.onClick.AddListener(() =>
        {
            AudioManager.Instance?.PlaySfx(SfxId.Button);
            onClick?.Invoke();
        });

        Text text = CreateText(go.transform, "Label", label, 34, TextAnchor.MiddleCenter, Color.white);
        Place(text.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, size);

        return button;
    }

    private static void Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 position, Vector2 size)
    {
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = position;
        rt.sizeDelta = size;
    }

    private void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;

        GameObject go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        go.transform.SetParent(transform, false);
    }

    private static Font LoadFont()
    {
        Font font = null;

        try
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }
        catch
        {
            // Version antérieure d'Unity.
        }

        if (font == null)
        {
            try
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            catch
            {
                // Aucun font intégré trouvé.
            }
        }

        return font;
    }

    private static string PowerUpName(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.Magnet: return "AIMANT";
            case PowerUpType.Shield: return "BOUCLIER";
            case PowerUpType.Slow: return "RALENTI";
            default: return "";
        }
    }

    private static Color PowerUpColor(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.Magnet: return new Color(1f, 0.2f, 1f);
            case PowerUpType.Shield: return new Color(0.1f, 0.9f, 1f);
            case PowerUpType.Slow: return new Color(0.6f, 1f, 0.1f);
            default: return Color.white;
        }
    }
}
