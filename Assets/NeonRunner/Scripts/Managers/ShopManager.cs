using System;
using UnityEngine;

/// <summary>
/// Boutique de 4 skins (couleurs). Les skins et la sélection sont
/// sauvegardés avec PlayerPrefs. Les achats utilisent les pièces
/// persistantes gérées par le GameManager.
/// </summary>
public sealed class ShopManager : MonoBehaviour
{
    [Serializable]
    public struct Skin
    {
        public string Name;
        public Color Color;
        public int Price;
    }

    public static ShopManager Instance { get; private set; }

    [SerializeField] private Skin[] skins;

    private const string SelectedKey = "NeonRunner.Skin.Selected";
    private const string UnlockPrefix = "NeonRunner.Skin.Unlocked.";

    public event Action Changed;

    public int SkinCount => skins != null ? skins.Length : 0;

    private PlayerController _player;
    private int _selectedIndex;

    private void Awake()
    {
        Instance = this;
        EnsureDefaults();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Appelé par le Bootstrap après création du joueur.</summary>
    public void Initialize(PlayerController player)
    {
        _player = player;
        _selectedIndex = Mathf.Clamp(
            PlayerPrefs.GetInt(SelectedKey, 0),
            0,
            Mathf.Max(0, skins.Length - 1));

        if (!IsUnlocked(_selectedIndex))
            _selectedIndex = 0;

        ApplySkin();
        Changed?.Invoke();
    }

    public Skin GetSkin(int index)
    {
        return skins[index];
    }

    public bool IsSelected(int index)
    {
        return index == _selectedIndex;
    }

    public bool IsUnlocked(int index)
    {
        if (index <= 0) return true;
        if (index >= skins.Length) return false;

        return PlayerPrefs.GetInt(UnlockPrefix + index, 0) == 1;
    }

    /// <summary>Sélectionne le skin s'il est débloqué, sinon tente de l'acheter.</summary>
    public void SelectOrBuy(int index)
    {
        if (skins == null || index < 0 || index >= skins.Length)
            return;

        if (IsUnlocked(index))
        {
            Select(index);
            AudioManager.Instance?.PlaySfx(SfxId.Button);
            return;
        }

        if (GameManager.Instance == null)
            return;

        if (GameManager.Instance.TrySpendCoins(skins[index].Price))
        {
            PlayerPrefs.SetInt(UnlockPrefix + index, 1);
            PlayerPrefs.Save();

            Select(index);
            AudioManager.Instance?.PlaySfx(SfxId.Purchase);
        }
        else
        {
            AudioManager.Instance?.PlaySfx(SfxId.Denied);
        }
    }

    private void Select(int index)
    {
        _selectedIndex = index;
        PlayerPrefs.SetInt(SelectedKey, index);
        PlayerPrefs.Save();

        ApplySkin();
        Changed?.Invoke();
    }

    private void ApplySkin()
    {
        if (_player == null) return;
        _player.SetSkinColor(skins[_selectedIndex].Color);
    }

    private void EnsureDefaults()
    {
        if (skins != null && skins.Length == 4)
            return;

        skins = new Skin[4];
        skins[0] = new Skin { Name = "CYAN", Color = new Color(0.1f, 1f, 1f), Price = 0 };
        skins[1] = new Skin { Name = "MAGENTA", Color = new Color(1f, 0.15f, 0.9f), Price = 75 };
        skins[2] = new Skin { Name = "LIME", Color = new Color(0.55f, 1f, 0.1f), Price = 150 };
        skins[3] = new Skin { Name = "OR", Color = new Color(1f, 0.8f, 0.1f), Price = 300 };
    }
}
