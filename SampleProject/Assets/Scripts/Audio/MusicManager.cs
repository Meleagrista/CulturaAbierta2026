using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(AudioSource))]
public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance;

    [Header("Music")]
    [SerializeField] private AudioClip andaluciaMusic;
    [SerializeField] private AudioClip manchaMusic;
    [SerializeField] private AudioClip menuMusic;

    [Header("Ambience")]
    [Tooltip("Background ambience that loops under the music in every level.")]
    [SerializeField] private AudioClip levelAmbience;
    [Range(0f, 1f)]
    [SerializeField] private float ambienceVolume = 0.3f;

    private AudioSource source;
    private AudioSource ambienceSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        source = GetComponent<AudioSource>();
        source.loop = true;

        // Second source just for the ambience, so it can play at the same time as the music
        ambienceSource = gameObject.AddComponent<AudioSource>();
        ambienceSource.loop = true;
        ambienceSource.playOnAwake = false;
        ambienceSource.spatialBlend = 0f;
        ambienceSource.outputAudioMixerGroup = source.outputAudioMixerGroup;

        DontDestroyOnLoad(gameObject);
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Outside the levels (team selection) music and ambience stop; the team selection screen starts the menu music
        if (!scene.name.StartsWith("Level"))
        {
            source.Stop();
            ambienceSource.Stop();
            return;
        }

        PlayAmbience();

        AudioClip clip = GameStateSO.Instance.Side == Side.Left ? andaluciaMusic : manchaMusic;
        if (source.clip == clip && source.isPlaying)
            return;

        source.clip = clip;
        source.Play();
    }

    public void PlayMenuMusic()
    {
        if (source.clip == menuMusic && source.isPlaying)
            return;

        source.clip = menuMusic;
        source.Play();
    }

    private void PlayAmbience()
    {
        if (levelAmbience == null)
            return;

        ambienceSource.volume = ambienceVolume;

        // Keep it going between levels instead of restarting it
        if (ambienceSource.clip == levelAmbience && ambienceSource.isPlaying)
            return;

        ambienceSource.clip = levelAmbience;
        ambienceSource.Play();
    }
}