using System.Collections.Generic;
using UnityEngine;

// Combat sounds: attacks, commander passives and commander death.
// Spawned once by the Bootstrapper and kept across scenes, like the UI and music managers.
[RequireComponent(typeof(AudioSource))]
public class UnitAudioManager : MonoBehaviour
{
    public static UnitAudioManager Instance;

    [Header("Commanders")]
    [SerializeField] private AudioClip manoNegraHeal;
    [SerializeField] private AudioClip tragantiaSteal;
    [SerializeField] private AudioClip commanderDeath;

    [Header("Attacks")]
    [Tooltip("How many attack sounds can play at the same time. Extra attacks stay silent.")]
    [SerializeField] private int maxAttackVoices = 6;
    [Range(0f, 1f)]
    [SerializeField] private float attackVolume = 0.5f;
    [Tooltip("Random pitch range, so the same sound doesn't repeat exactly.")]
    [SerializeField] private Vector2 pitchRange = new Vector2(0.9f, 1.1f);
    [Tooltip("Minimum seconds between two plays of the same clip.")]
    [SerializeField] private float sameClipCooldown = 0.08f;

    private AudioSource mainSource;
    private readonly List<AudioSource> attackSources = new List<AudioSource>();
    private readonly Dictionary<AudioClip, float> lastPlayTime = new Dictionary<AudioClip, float>();

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        mainSource = GetComponent<AudioSource>();
        mainSource.playOnAwake = false;

        // One source per attack voice, so each attack can have its own pitch
        for (int i = 0; i < maxAttackVoices; i++)
        {
            AudioSource s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.outputAudioMixerGroup = mainSource.outputAudioMixerGroup;
            attackSources.Add(s);
        }

        DontDestroyOnLoad(gameObject);
    }

    public void PlayAttack(UnitDataSO unit)
    {
        if (unit == null || unit.attackSounds == null || unit.attackSounds.Length == 0)
            return;

        AudioClip clip = unit.attackSounds[Random.Range(0, unit.attackSounds.Length)];
        if (clip == null || !CooldownOver(clip))
            return;

        AudioSource free = null;
        foreach (AudioSource s in attackSources)
        {
            if (!s.isPlaying)
            {
                free = s;
                break;
            }
        }

        // All voices busy: skip this one, the fight is loud enough already
        if (free == null)
            return;

        free.clip = clip;
        free.volume = attackVolume;
        free.pitch = Random.Range(pitchRange.x, pitchRange.y);
        free.Play();
    }

    public void PlayManoNegraHeal() => PlayImportant(manoNegraHeal);
    public void PlayTragantiaSteal() => PlayImportant(tragantiaSteal);
    public void PlayCommanderDeath() => PlayImportant(commanderDeath);

    // Passives and commander death always play (not limited like the attacks),
    // but if several squads trigger the same clip at once it only plays once.
    private void PlayImportant(AudioClip clip)
    {
        if (clip == null || !CooldownOver(clip))
            return;

        mainSource.PlayOneShot(clip);
    }

    private bool CooldownOver(AudioClip clip)
    {
        if (lastPlayTime.TryGetValue(clip, out float last) && Time.time - last < sameClipCooldown)
            return false;

        lastPlayTime[clip] = Time.time;
        return true;
    }
}