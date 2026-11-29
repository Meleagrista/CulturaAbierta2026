
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[RequireComponent(typeof(AudioSource))]
public class UIAudioManager : MonoBehaviour
{
    public static UIAudioManager Instance;

    [Serializable]
    public class Sound
    {
        public string id;
        public AudioClip clip;
    }

    [Header("Sounds")]
    [SerializeField] private List<Sound> sounds = new List<Sound>();

    [Header("UI Sounds")]
    [SerializeField] private AudioClip buttonHover;
    [SerializeField] private AudioClip buttonClick;

    private AudioSource audioSource;
    private Dictionary<string, AudioClip> soundDictionary;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        audioSource = GetComponent<AudioSource>();

        // Spawned once by the Bootstrapper and kept across scenes, so every scene has UI sounds.
        // Copies placed in a scene are destroyed above because this one already exists.
        DontDestroyOnLoad(gameObject);

        soundDictionary = new Dictionary<string, AudioClip>();

        foreach (Sound sound in sounds)
        {
            if (sound.clip != null && !string.IsNullOrEmpty(sound.id))
                soundDictionary[sound.id] = sound.clip;
        }
    }

    public void PlaySFX(string id)
    {
        if (soundDictionary.TryGetValue(id, out AudioClip clip))
            audioSource.PlayOneShot(clip);
        else
            Debug.LogWarning("Sound not found: " + id);
    }

    public void PlayHover()
    {
        if (buttonHover != null)
            audioSource.PlayOneShot(buttonHover);
    }

    public void PlayClick()
    {
        if (buttonClick != null)
            audioSource.PlayOneShot(buttonClick);
    }

    public void RegisterButton(Button button)
    {
        if (button == null) return;

        button.clicked += PlayClick;
        button.RegisterCallback<MouseEnterEvent>(PlayHoverEvent);
    }

    public void UnregisterButton(Button button)
    {
        if (button == null) return;

        button.clicked -= PlayClick;
        button.UnregisterCallback<MouseEnterEvent>(PlayHoverEvent);
    }

    private void PlayHoverEvent(MouseEnterEvent evt)
    {
        PlayHover();
    }
}
