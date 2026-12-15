
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource sfxSource;

    [Header("Music")]
    [SerializeField] private AudioClip mainMenuMusic;
    [SerializeField] private AudioClip leaderboardMusic;
    [SerializeField] private AudioClip zombieMusic;
    [SerializeField] private AudioClip bombAndMazeMusic;
    [SerializeField] private AudioClip snowballMusic;

    [Header("UI Sounds")]
    [SerializeField] private AudioClip hoverSound;
    [SerializeField] private AudioClip clickSound;

    [Header("Settings")]
    [Range(0f, 1f)]
    [SerializeField] private float musicVolume = 0.5f;

    [Range(0f, 1f)]
    [SerializeField] private float sfxVolume = 1f;

    [SerializeField] private float fadeDuration = 2f;

    private Coroutine musicCoroutine;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        musicSource.loop = true;
        musicSource.volume = musicVolume;

        sfxSource.volume = sfxVolume;
    }

    private void Start()
    {
        UpdateMusicForScene(SceneManager.GetActiveScene().name);

        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            Instance = null;
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        UpdateMusicForScene(scene.name);
    }

    private void UpdateMusicForScene(string sceneName)
    {
        AudioClip newMusic = sceneName switch
        {
            "MultiplayerScene" => mainMenuMusic,
            "LeaderBoardScene" => leaderboardMusic,
            "Zombie" => zombieMusic,
            "BombAndMazeGame" => bombAndMazeMusic,
            "PostItGame" => snowballMusic,
            _ => null
        };

        if (newMusic != null)
            PlayMusic(newMusic, fadeDuration);
    }

    public void PlayMusic(AudioClip clip, float duration = 0f)
    {
        if (clip == null)
            return;

        if (musicSource.clip == clip && musicSource.isPlaying)
            return;

        if (musicCoroutine != null)
            StopCoroutine(musicCoroutine);

        musicCoroutine = StartCoroutine(
            ChangeMusic(clip, duration)
        );
    }

    private IEnumerator ChangeMusic(AudioClip newClip, float duration)
    {
        if (duration > 0f && musicSource.isPlaying)
        {
            float initialVolume = musicSource.volume;

            while (musicSource.volume > 0f)
            {
                musicSource.volume = Mathf.MoveTowards(
                    musicSource.volume,
                    0f,
                    initialVolume * Time.deltaTime / duration
                );

                yield return null;
            }
        }

        musicSource.Stop();
        musicSource.clip = newClip;
        musicSource.Play();

        if (duration > 0f)
        {
            musicSource.volume = 0f;

            while (musicSource.volume < musicVolume)
            {
                musicSource.volume = Mathf.MoveTowards(
                    musicSource.volume,
                    musicVolume,
                    musicVolume * Time.deltaTime / duration
                );

                yield return null;
            }
        }

        musicSource.volume = musicVolume;
        musicCoroutine = null;
    }

    public void PlayHover()
    {
        PlaySFX(hoverSound);
    }

    public void PlayClick()
    {
        PlaySFX(clickSound);
    }

    public void PlaySFX(AudioClip clip)
    {
        if (clip != null)
            sfxSource.PlayOneShot(clip, sfxVolume);
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        musicSource.volume = musicVolume;
    }

    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
    }
}
