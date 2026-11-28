using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public sealed class MenuMusicController : MonoBehaviour
{
    [SerializeField] private AudioClip menuTrack;
    [SerializeField, Range(0f, 1f)] private float volume = 0.24f;

    private static MenuMusicController instance;
    private AudioSource musicSource;
    private Coroutine startupRoutine;
    private bool isStarting;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        musicSource = GetComponent<AudioSource>();
        ConfigureSource();
        SceneManager.sceneLoaded += HandleSceneLoaded;
        HandleMenuState(SceneManager.GetActiveScene());
    }

    private void OnDestroy()
    {
        if (instance != this)
            return;

        SceneManager.sceneLoaded -= HandleSceneLoaded;
        instance = null;
    }

    private void ConfigureSource()
    {
        if (musicSource == null)
            musicSource = GetComponent<AudioSource>();

        musicSource.clip = menuTrack;
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        musicSource.spatialBlend = 0f;
        musicSource.dopplerLevel = 0f;
        musicSource.volume = volume;
        musicSource.ignoreListenerPause = true;
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        HandleMenuState(scene);
    }

    private void HandleMenuState(Scene scene)
    {
        if (scene.name == "MainMenu" || scene.name == "LevelSelect")
            StartMenuMusic();
        else
            StopMenuMusic();
    }

    private void StartMenuMusic()
    {
        if (musicSource == null || menuTrack == null || musicSource.isPlaying || isStarting)
            return;

        ConfigureSource();
        if (menuTrack.loadState == AudioDataLoadState.Loaded)
        {
            musicSource.Play();
            return;
        }

        startupRoutine = StartCoroutine(LoadThenPlay());
    }

    private IEnumerator LoadThenPlay()
    {
        isStarting = true;
        if (menuTrack.loadState == AudioDataLoadState.Unloaded)
            menuTrack.LoadAudioData();

        while (menuTrack.loadState == AudioDataLoadState.Loading)
            yield return null;

        if (menuTrack.loadState == AudioDataLoadState.Loaded)
            musicSource.Play();
        else
            Debug.LogWarning("Menu music data could not be loaded; menu music will remain silent.");

        isStarting = false;
        startupRoutine = null;
    }

    private void StopMenuMusic()
    {
        if (startupRoutine != null)
        {
            StopCoroutine(startupRoutine);
            startupRoutine = null;
        }

        isStarting = false;
        if (musicSource != null && musicSource.isPlaying)
            musicSource.Stop();
    }
}
