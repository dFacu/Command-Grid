using UnityEngine;

/// <summary>
/// Administra música en loop y efectos de sonido (SFX) con persistencia de volumen en PlayerPrefs.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public enum SfxType
    {
        Hover,
        Draw,
        CardPlay,
        Error,
        TurnEnd,
        TimerWarn,
        Move,
        Hit,
        Heal,
        Shield,
        Summon,
        Death,
        Victory,
        Defeat
    }

    public static AudioManager Instance { get; private set; }

    private const string MusicPrefKey = "CommandGrid_MusicVol";
    private const string SfxPrefKey = "CommandGrid_SfxVol";

    [Header("Canales")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Clips")]
    [SerializeField] private AudioClip musicTheme;
    [SerializeField] private AudioClip sfxHover;
    [SerializeField] private AudioClip sfxDraw;
    [SerializeField] private AudioClip sfxCardPlay;
    [SerializeField] private AudioClip sfxError;
    [SerializeField] private AudioClip sfxTurnEnd;
    [SerializeField] private AudioClip sfxTimerWarn;
    [SerializeField] private AudioClip sfxMove;
    [SerializeField] private AudioClip sfxHit;
    [SerializeField] private AudioClip sfxHeal;
    [SerializeField] private AudioClip sfxShield;
    [SerializeField] private AudioClip sfxSummon;
    [SerializeField] private AudioClip sfxDeath;
    [SerializeField] private AudioClip sfxVictory;
    [SerializeField] private AudioClip sfxDefeat;

    private float musicVolume = 0.60f;
    private float sfxVolume = 0.85f;

    public float MusicVolume => musicVolume;
    public float SfxVolume => sfxVolume;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        Application.targetFrameRate = 60;

        EnsureSources();

        musicVolume = PlayerPrefs.GetFloat(MusicPrefKey, 0.60f);
        sfxVolume = PlayerPrefs.GetFloat(SfxPrefKey, 0.85f);

        EnsureAudioListenerExists();
        ApplyVolumes();

        if (musicTheme != null && musicSource != null && !musicSource.isPlaying)
        {
            musicSource.clip = musicTheme;
            musicSource.loop = true;
            musicSource.Play();
        }
    }

    private void OnEnable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        EnsureAudioListenerExists();
        if (musicTheme != null && musicSource != null && !musicSource.isPlaying)
        {
            musicSource.clip = musicTheme;
            musicSource.loop = true;
            musicSource.Play();
        }
    }

    private static void EnsureAudioListenerExists()
    {
        if (FindAnyObjectByType<AudioListener>() != null)
            return;

        Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
        if (cam != null)
            cam.gameObject.AddComponent<AudioListener>();
    }

    private void EnsureSources()
    {
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
        }

        if (sfxSource == null)
        {
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.loop = false;
        }
    }

    public static void Play(SfxType type, float volumeScale = 1f)
    {
        if (Instance == null)
            return;

        Instance.PlaySfx(type, volumeScale);
    }

    public void PlaySfx(SfxType type, float volumeScale = 1f)
    {
        if (sfxSource == null || sfxVolume <= 0.001f)
            return;

        AudioClip clip = GetClip(type);
        if (clip == null)
            return;

        sfxSource.PlayOneShot(clip, Mathf.Clamp01(sfxVolume * volumeScale));
    }

    public void SetMusicVolume(float value)
    {
        musicVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(MusicPrefKey, musicVolume);
        ApplyVolumes();
    }

    public void SetSfxVolume(float value)
    {
        sfxVolume = Mathf.Clamp01(value);
        PlayerPrefs.SetFloat(SfxPrefKey, sfxVolume);
        ApplyVolumes();
    }

    private void ApplyVolumes()
    {
        if (musicSource != null)
            musicSource.volume = musicVolume;

        if (sfxSource != null)
            sfxSource.volume = sfxVolume;
    }

    private AudioClip GetClip(SfxType type)
    {
        switch (type)
        {
            case SfxType.Hover: return sfxHover;
            case SfxType.Draw: return sfxDraw;
            case SfxType.CardPlay: return sfxCardPlay;
            case SfxType.Error: return sfxError;
            case SfxType.TurnEnd: return sfxTurnEnd;
            case SfxType.TimerWarn: return sfxTimerWarn;
            case SfxType.Move: return sfxMove;
            case SfxType.Hit: return sfxHit;
            case SfxType.Heal: return sfxHeal;
            case SfxType.Shield: return sfxShield;
            case SfxType.Summon: return sfxSummon;
            case SfxType.Death: return sfxDeath;
            case SfxType.Victory: return sfxVictory;
            case SfxType.Defeat: return sfxDefeat;
            default: return null;
        }
    }
}
