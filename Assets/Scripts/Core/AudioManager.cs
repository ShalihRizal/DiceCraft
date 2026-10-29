using System.Collections.Generic;
using UnityEngine;

public enum SFXType
{
    ButtonClick,
    DiceRoll,
    DiceDrag,
    DiceDrop,
    DiceMerge,
    DiceSwap,
    HitNormal,
    HitCrit,
    ShieldGain,
    Heal,
    CoinGain,
    ShopBuy,
    EnemyDie,
    BossAlert,
    Victory,
    GameOver,
    Achievement
}

/// <summary>
/// Procedural synthesized SFX & ambient BGM manager requiring zero external audio files.
/// Persists Master, SFX, and BGM volume settings in PlayerPrefs.
/// </summary>
public class AudioManager : MonoBehaviour
{
    private static AudioManager _instance;
    private static bool _isShuttingDown;

    public static bool HasInstance => _instance != null && !_isShuttingDown;

    public static AudioManager Instance
    {
        get
        {
            if (_isShuttingDown || !Application.isPlaying) return _instance;
            if (_instance == null)
            {
                _instance = FindAnyObjectByType<AudioManager>();
                if (_instance == null)
                {
                    GameObject go = new GameObject("AudioManager");
                    _instance = go.AddComponent<AudioManager>();
                    DontDestroyOnLoad(go);
                }
            }
            return _instance;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState()
    {
        _isShuttingDown = false;
    }

    private const int SampleRate = 44100;
    private const string PrefMaster = "DC_MasterVol";
    private const string PrefSFX = "DC_SFXVol";
    private const string PrefBGM = "DC_BGMVol";

    public float MasterVolume { get; private set; } = 0.85f;
    public float SFXVolume { get; private set; } = 0.80f;
    public float BGMVolume { get; private set; } = 0.30f;

    private AudioSource sfxSource;
    private AudioSource pitchSfxSource;
    private AudioSource bgmSource;

    private readonly Dictionary<SFXType, AudioClip> _clips = new Dictionary<SFXType, AudioClip>();
    private readonly Dictionary<SFXType, float> _lastPlayTimes = new Dictionary<SFXType, float>();
    private int _lastKnownGold = -1;

    private void Awake()
    {
        _isShuttingDown = false;
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        if (Application.isPlaying)
        {
            DontDestroyOnLoad(gameObject);
        }

        LoadVolumePrefs();
        SetupSources();
        SynthesizeAllClips();
        StartAmbientBGM();
        SubscribeEvents();
    }

    private void OnApplicationQuit()
    {
        _isShuttingDown = true;
    }

    private void OnDestroy()
    {
        if (_instance == this)
        {
            UnsubscribeEvents();
            _instance = null;
        }
    }

    private void LoadVolumePrefs()
    {
        MasterVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefMaster, 0.85f));
        SFXVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefSFX, 0.80f));
        BGMVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(PrefBGM, 0.30f));
    }

    public void SetMasterVolume(float val)
    {
        MasterVolume = Mathf.Clamp01(val);
        PlayerPrefs.SetFloat(PrefMaster, MasterVolume);
        ApplyVolumes();
    }

    public void SetSFXVolume(float val)
    {
        SFXVolume = Mathf.Clamp01(val);
        PlayerPrefs.SetFloat(PrefSFX, SFXVolume);
        ApplyVolumes();
    }

    public void SetBGMVolume(float val)
    {
        BGMVolume = Mathf.Clamp01(val);
        PlayerPrefs.SetFloat(PrefBGM, BGMVolume);
        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        if (bgmSource != null)
        {
            bgmSource.volume = MasterVolume * BGMVolume * 0.45f;
        }
    }

    private void SetupSources()
    {
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.spatialBlend = 0f;

        pitchSfxSource = gameObject.AddComponent<AudioSource>();
        pitchSfxSource.playOnAwake = false;
        pitchSfxSource.spatialBlend = 0f;

        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.spatialBlend = 0f;
        ApplyVolumes();
    }

    private void SubscribeEvents()
    {
        GameEvents.OnDiceMerged += HandleDiceMerged;
        GameEvents.OnEnemyKilled += HandleEnemyKilled;
        GameEvents.OnGainShield += HandleGainShield;
        GameEvents.OnPlayerDied += HandlePlayerDied;
        GameEvents.OnCurrencyChanged += HandleCurrencyChanged;
    }

    private void UnsubscribeEvents()
    {
        GameEvents.OnDiceMerged -= HandleDiceMerged;
        GameEvents.OnEnemyKilled -= HandleEnemyKilled;
        GameEvents.OnGainShield -= HandleGainShield;
        GameEvents.OnPlayerDied -= HandlePlayerDied;
        GameEvents.OnCurrencyChanged -= HandleCurrencyChanged;
    }

    private void HandleDiceMerged(Dice a, Dice b) => Play(SFXType.DiceMerge, 0.02f);
    private void HandleEnemyKilled() => Play(SFXType.EnemyDie, 0.06f);
    private void HandleGainShield(float amt) { if (amt > 0f) Play(SFXType.ShieldGain, 0.03f); }
    private void HandlePlayerDied() => Play(SFXType.GameOver, 0f);
    private void HandleCurrencyChanged(int newGold)
    {
        if (_lastKnownGold >= 0 && newGold > _lastKnownGold)
        {
            Play(SFXType.CoinGain, 0.03f);
        }
        _lastKnownGold = newGold;
    }

    public static void Play(SFXType type, float pitchJitter = 0.03f)
    {
        if (_isShuttingDown || !Application.isPlaying) return;
        Instance?.PlayInternal(type, pitchJitter);
    }

    private void PlayInternal(SFXType type, float pitchJitter)
    {
        float vol = MasterVolume * SFXVolume;
        if (vol <= 0.005f) return;

        float minCooldown = GetMinCooldown(type);
        float now = Time.unscaledTime;
        if (_lastPlayTimes.TryGetValue(type, out float last) && (now - last) < minCooldown)
        {
            return;
        }
        _lastPlayTimes[type] = now;

        if (!_clips.TryGetValue(type, out AudioClip clip) || clip == null) return;

        float scale = GetVolumeScale(type) * vol;
        if (pitchJitter > 0.001f && pitchSfxSource != null)
        {
            pitchSfxSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            pitchSfxSource.PlayOneShot(clip, scale);
        }
        else if (sfxSource != null)
        {
            sfxSource.pitch = 1f;
            sfxSource.PlayOneShot(clip, scale);
        }
    }

    private float GetMinCooldown(SFXType type)
    {
        return type switch
        {
            SFXType.DiceRoll => 0.055f,
            SFXType.HitNormal => 0.045f,
            SFXType.HitCrit => 0.05f,
            SFXType.CoinGain => 0.06f,
            SFXType.EnemyDie => 0.05f,
            SFXType.ShieldGain => 0.07f,
            SFXType.Heal => 0.07f,
            _ => 0.02f
        };
    }

    private float GetVolumeScale(SFXType type)
    {
        return type switch
        {
            SFXType.DiceRoll => 0.35f,
            SFXType.HitNormal => 0.42f,
            SFXType.HitCrit => 0.65f,
            SFXType.DiceDrag => 0.45f,
            SFXType.DiceDrop => 0.50f,
            SFXType.ButtonClick => 0.55f,
            _ => 0.72f
        };
    }

    // =========================================================
    // PROCEDURAL AUDIO SYNTHESIS
    // =========================================================
    private void SynthesizeAllClips()
    {
        _clips[SFXType.ButtonClick] = CreateToneSweep("SFX_Click", 0.055f, 680f, 920f, 0.7f, 0.05f);
        _clips[SFXType.DiceRoll] = CreateToneSweep("SFX_Roll", 0.065f, 340f, 520f, 0.5f, 0.25f);
        _clips[SFXType.DiceDrag] = CreateToneSweep("SFX_Drag", 0.075f, 390f, 620f, 0.6f, 0.04f);
        _clips[SFXType.DiceDrop] = CreateToneSweep("SFX_Drop", 0.085f, 440f, 240f, 0.65f, 0.12f);
        _clips[SFXType.DiceSwap] = CreateArpeggio("SFX_Swap", new float[] { 440f, 587.33f }, 0.06f, 0.65f);
        _clips[SFXType.DiceMerge] = CreateArpeggio("SFX_Merge", new float[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.065f, 0.8f);
        _clips[SFXType.HitNormal] = CreateToneSweep("SFX_Hit", 0.07f, 260f, 110f, 0.65f, 0.30f);
        _clips[SFXType.HitCrit] = CreateArpeggio("SFX_Crit", new float[] { 320f, 880f }, 0.055f, 0.85f, 0.22f);
        _clips[SFXType.ShieldGain] = CreateArpeggio("SFX_Shield", new float[] { 392f, 587.33f }, 0.08f, 0.6f);
        _clips[SFXType.Heal] = CreateArpeggio("SFX_Heal", new float[] { 523.25f, 659.25f, 783.99f }, 0.075f, 0.6f);
        _clips[SFXType.CoinGain] = CreateArpeggio("SFX_Coin", new float[] { 987.77f, 1318.51f }, 0.06f, 0.65f);
        _clips[SFXType.ShopBuy] = CreateArpeggio("SFX_ShopBuy", new float[] { 587.33f, 739.99f, 880f, 1174.66f }, 0.06f, 0.72f);
        _clips[SFXType.EnemyDie] = CreateToneSweep("SFX_EnemyDie", 0.14f, 300f, 85f, 0.7f, 0.28f);
        _clips[SFXType.BossAlert] = CreateArpeggio("SFX_Boss", new float[] { 196f, 185f, 146.83f }, 0.16f, 0.85f, 0.08f);
        _clips[SFXType.Victory] = CreateArpeggio("SFX_Victory", new float[] { 523.25f, 659.25f, 783.99f, 1046.50f, 1318.51f }, 0.11f, 0.85f);
        _clips[SFXType.GameOver] = CreateArpeggio("SFX_GameOver", new float[] { 392f, 349.23f, 311.13f, 261.63f }, 0.16f, 0.75f);
        _clips[SFXType.Achievement] = CreateArpeggio("SFX_Achieve", new float[] { 659.25f, 830.61f, 987.77f, 1318.51f }, 0.085f, 0.8f);
    }

    private AudioClip CreateToneSweep(string clipName, float duration, float freqStart, float freqEnd, float amp, float noiseMix)
    {
        int samples = Mathf.Max(64, Mathf.RoundToInt(SampleRate * duration));
        float[] data = new float[samples];
        float phase = 0f;
        System.Random rng = new System.Random(clipName.GetHashCode());

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = Mathf.Sin(Mathf.Min(1f, t * 14f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.85f);
            float freq = Mathf.Lerp(freqStart, freqEnd, t);
            phase += (2f * Mathf.PI * freq) / SampleRate;

            float wave = Mathf.Sin(phase) * 0.75f + Mathf.Sin(phase * 2f) * 0.25f;
            if (noiseMix > 0.001f)
            {
                float noise = ((float)rng.NextDouble() * 2f - 1f);
                wave = Mathf.Lerp(wave, noise, noiseMix);
            }

            data[i] = Mathf.Clamp(wave * env * amp, -1f, 1f);
        }

        AudioClip clip = AudioClip.Create(clipName, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateArpeggio(string clipName, float[] notes, float noteDuration, float amp, float noiseMix = 0f)
    {
        float tail = 0.08f;
        float totalDuration = notes.Length * noteDuration + tail;
        int samples = Mathf.Max(128, Mathf.RoundToInt(SampleRate * totalDuration));
        float[] data = new float[samples];
        System.Random rng = new System.Random(clipName.GetHashCode());

        for (int n = 0; n < notes.Length; n++)
        {
            float freq = notes[n];
            int startSample = Mathf.RoundToInt(n * noteDuration * SampleRate);
            int noteLen = Mathf.RoundToInt((noteDuration + tail) * SampleRate);
            float phase = 0f;

            for (int j = 0; j < noteLen && (startSample + j) < samples; j++)
            {
                float nt = (float)j / noteLen;
                float env = Mathf.Min(1f, j / (SampleRate * 0.006f)) * Mathf.Pow(1f - nt, 1.6f);
                phase += (2f * Mathf.PI * freq) / SampleRate;

                float sample = (Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 2f) * 0.20f + Mathf.Sin(phase * 3f) * 0.08f);
                if (noiseMix > 0.001f)
                {
                    float noise = ((float)rng.NextDouble() * 2f - 1f);
                    sample = Mathf.Lerp(sample, noise, noiseMix * (1f - nt));
                }

                int idx = startSample + j;
                data[idx] = Mathf.Clamp(data[idx] + sample * env * amp * 0.65f, -1f, 1f);
            }
        }

        AudioClip clip = AudioClip.Create(clipName, samples, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private void StartAmbientBGM()
    {
        if (bgmSource == null) return;

        // Warm 8-second seamless ambient fantasy pad loop (D minor9 -> Bb maj7 gentle harmonic drone)
        float duration = 8.0f;
        int samples = Mathf.RoundToInt(SampleRate * duration);
        float[] data = new float[samples];

        // Frequencies that complete an exact integer number of cycles over 8.0s for zero-click looping
        float[] chordA = { 146.75f, 220.0f, 261.625f, 329.625f };
        float[] chordB = { 116.5f, 174.625f, 220.0f, 293.625f };

        for (int i = 0; i < samples; i++)
        {
            float time = (float)i / SampleRate;
            float blend = 0.5f - 0.5f * Mathf.Cos((time / duration) * 2f * Mathf.PI); // 0 -> 1 -> 0 smoothly
            float lfo = 0.85f + 0.15f * Mathf.Sin((time / duration) * 4f * Mathf.PI);

            float sA = 0f;
            float sB = 0f;
            for (int c = 0; c < chordA.Length; c++)
            {
                sA += Mathf.Sin(2f * Mathf.PI * chordA[c] * time) * (0.28f / (1f + c * 0.35f));
                sB += Mathf.Sin(2f * Mathf.PI * chordB[c] * time) * (0.28f / (1f + c * 0.35f));
            }

            data[i] = Mathf.Clamp(Mathf.Lerp(sA, sB, blend) * lfo * 0.45f, -1f, 1f);
        }

        AudioClip bgmClip = AudioClip.Create("BGM_AmbientPad", samples, 1, SampleRate, false);
        bgmClip.SetData(data, 0);
        bgmSource.clip = bgmClip;
        ApplyVolumes();
        bgmSource.Play();
    }
}
