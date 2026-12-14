using System;
using UnityEngine;

/// <summary>Identifiants des effets sonores.</summary>
public enum SfxId
{
    Coin,
    Jump,
    Slide,
    Hit,
    PowerUp,
    ShieldBreak,
    Lane,
    Button,
    Purchase,
    Denied
}

/// <summary>
/// Musique et effets générés entièrement par code via AudioClip.Create.
/// Aucun fichier audio externe nécessaire. Volumes persistés via PlayerPrefs.
/// </summary>
public sealed class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Volumes (0 à 1)")]
    [SerializeField, Range(0f, 1f)] private float masterVolume = 0.8f;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 0.45f;
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.9f;

    private const string MasterKey = "NeonRunner.Volume.Master";
    private const string MusicKey = "NeonRunner.Volume.Music";
    private const string SfxKey = "NeonRunner.Volume.Sfx";

    private const int SampleRate = 44100;

    public float MasterVolume => masterVolume;
    public float MusicVolume => musicVolume;
    public float SfxVolume => sfxVolume;

    private AudioSource _musicSource;
    private AudioSource _sfxSource;
    private AudioClip[] _sfxClips;

    private void Awake()
    {
        Instance = this;

        LoadVolumes();
        BuildSources();
        BuildSfx();
        BuildMusic();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Joue un effet sonore par son identifiant.</summary>
    public void PlaySfx(SfxId id)
    {
        if (_sfxSource == null || _sfxClips == null) return;

        int index = (int)id;
        if (index < 0 || index >= _sfxClips.Length) return;

        AudioClip clip = _sfxClips[index];
        if (clip != null)
            _sfxSource.PlayOneShot(clip);
    }

    public void SetMasterVolume(float value)
    {
        masterVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MasterKey, masterVolume);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicKey, musicVolume);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxKey, sfxVolume);
        PlayerPrefs.Save();
        ApplyVolumes();
    }

    private void LoadVolumes()
    {
        masterVolume = PlayerPrefs.GetFloat(MasterKey, masterVolume);
        musicVolume = PlayerPrefs.GetFloat(MusicKey, musicVolume);
        sfxVolume = PlayerPrefs.GetFloat(SfxKey, sfxVolume);
    }

    private void BuildSources()
    {
        _musicSource = gameObject.AddComponent<AudioSource>();
        _musicSource.loop = true;
        _musicSource.playOnAwake = false;
        _musicSource.spatialBlend = 0f;

        _sfxSource = gameObject.AddComponent<AudioSource>();
        _sfxSource.playOnAwake = false;
        _sfxSource.spatialBlend = 0f;

        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        if (_musicSource != null)
            _musicSource.volume = masterVolume * musicVolume;

        if (_sfxSource != null)
            _sfxSource.volume = masterVolume * sfxVolume;
    }

    private void BuildSfx()
    {
        _sfxClips = new AudioClip[Enum.GetValues(typeof(SfxId)).Length];

        _sfxClips[(int)SfxId.Coin] = BuildClip("Coin", 0.16f, t =>
        {
            float freq = t < 0.06f ? 880f : 1320f;
            return Mathf.Sin(2f * Mathf.PI * freq * t)
                   * Envelope(t, 0.16f, 0.004f, 0.08f) * 0.35f;
        });

        _sfxClips[(int)SfxId.Jump] = BuildClip("Jump", 0.2f, t =>
        {
            float freq = Mathf.Lerp(280f, 820f, t / 0.2f);
            return Mathf.Sin(2f * Mathf.PI * freq * t)
                   * Envelope(t, 0.2f, 0.005f, 0.1f) * 0.4f;
        });

        _sfxClips[(int)SfxId.Slide] = BuildClip("Slide", 0.22f, t =>
            Noise(t, 3f) * Envelope(t, 0.22f, 0.01f, 0.18f) * 0.18f);

        _sfxClips[(int)SfxId.Hit] = BuildClip("Hit", 0.4f, t =>
        {
            float freq = Mathf.Lerp(140f, 50f, t / 0.4f);
            float tone = Mathf.Sin(2f * Mathf.PI * freq * t) * 0.5f;
            float noise = Noise(t, 11f) * 0.35f;
            return (tone + noise) * Envelope(t, 0.4f, 0.002f, 0.3f);
        });

        _sfxClips[(int)SfxId.PowerUp] = BuildClip("PowerUp", 0.4f, t =>
        {
            float[] notes = { 523.25f, 659.25f, 783.99f, 1046.5f };
            int index = Mathf.Clamp(Mathf.FloorToInt(t / 0.1f), 0, notes.Length - 1);
            float local = t - index * 0.1f;
            return Mathf.Sin(2f * Mathf.PI * notes[index] * t)
                   * Envelope(local, 0.1f, 0.005f, 0.06f) * 0.3f;
        });

        _sfxClips[(int)SfxId.ShieldBreak] = BuildClip("ShieldBreak", 0.3f, t =>
        {
            float noise = Noise(t, 21f) * 0.4f;
            float ping = Mathf.Sin(2f * Mathf.PI * 1200f * t) * 0.25f;
            return (noise + ping) * Envelope(t, 0.3f, 0.005f, 0.22f);
        });

        _sfxClips[(int)SfxId.Lane] = BuildClip("Lane", 0.09f, t =>
        {
            float freq = Mathf.Lerp(900f, 500f, t / 0.09f);
            return Mathf.Sin(2f * Mathf.PI * freq * t)
                   * Envelope(t, 0.09f, 0.003f, 0.05f) * 0.12f;
        });

        _sfxClips[(int)SfxId.Button] = BuildClip("Button", 0.07f, t =>
            Mathf.Sin(2f * Mathf.PI * 660f * t)
            * Envelope(t, 0.07f, 0.003f, 0.04f) * 0.22f);

        _sfxClips[(int)SfxId.Purchase] = BuildClip("Purchase", 0.28f, t =>
        {
            float freq = t < 0.14f ? 660f : 990f;
            return Mathf.Sin(2f * Mathf.PI * freq * t)
                   * Envelope(t, 0.28f, 0.004f, 0.12f) * 0.3f;
        });

        _sfxClips[(int)SfxId.Denied] = BuildClip("Denied", 0.22f, t =>
        {
            float freq = Mathf.Lerp(240f, 150f, t / 0.22f);
            return Mathf.Sin(2f * Mathf.PI * freq * t)
                   * Envelope(t, 0.22f, 0.005f, 0.15f) * 0.3f;
        });
    }

    private void BuildMusic()
    {
        const float bpm = 120f;
        const int beatCount = 16;
        float beatDuration = 60f / bpm;
        float duration = beatCount * beatDuration;
        int sampleCount = Mathf.CeilToInt(duration * SampleRate);
        float[] data = new float[sampleCount];

        // Gammes en multiples de 2 Hz pour une boucle propre.
        float[] scale = { 220f, 264f, 296f, 330f, 396f, 440f, 528f, 594f };
        int[] pattern = { 0, 2, 4, 2, 1, 3, 5, 3, 0, 2, 4, 6, 4, 2, 1, 0 };

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)SampleRate;
            int absoluteBeat = Mathf.FloorToInt(t / beatDuration);
            int beat = absoluteBeat % beatCount;
            float localT = t - absoluteBeat * beatDuration;

            int noteIndex = pattern[beat];
            float leadEnvelope = Envelope(localT, beatDuration, 0.008f, beatDuration * 0.55f);
            float lead = Mathf.Sin(2f * Mathf.PI * scale[noteIndex] * t) * leadEnvelope * 0.14f;

            float bass = 0f;
            if (beat % 4 == 0)
            {
                float bassEnvelope = Envelope(localT, beatDuration, 0.005f, beatDuration * 0.7f);
                bass = Mathf.Sin(2f * Mathf.PI * 55f * t) * bassEnvelope * 0.18f;
            }

            float hat = 0f;
            if (beat % 2 == 1)
                hat = Noise(localT, 7f) * Mathf.Exp(-localT * 40f) * 0.05f;

            data[i] = Mathf.Clamp(lead + bass + hat, -1f, 1f);
        }

        AudioClip music = AudioClip.Create("NeonRunnerMusic", sampleCount, 1, SampleRate, false);
        music.SetData(data, 0);

        _musicSource.clip = music;
        _musicSource.Play();
    }

    private static AudioClip BuildClip(string name, float duration, Func<float, float> generator)
    {
        int sampleCount = Mathf.CeilToInt(duration * SampleRate);
        float[] data = new float[sampleCount];

        for (int i = 0; i < sampleCount; i++)
        {
            float t = i / (float)SampleRate;
            data[i] = Mathf.Clamp(generator(t), -1f, 1f);
        }

        AudioClip clip = AudioClip.Create(name, sampleCount, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private static float Envelope(float t, float duration, float attack, float release)
    {
        float a = attack <= 0f ? 1f : Mathf.Clamp01(t / attack);
        float r = release <= 0f ? 1f : Mathf.Clamp01((duration - t) / release);
        return a * r;
    }

    private static float Noise(float t, float seed)
    {
        return Mathf.PerlinNoise(t * 4000f + seed, seed * 1.7f) * 2f - 1f;
    }
}
