
using UnityEngine;
using UnityEngine.UIElements;

public class UIAudioManager : MonoBehaviour
{
    public static UIAudioManager Instance;

    [Header("UI Sounds")]
    public AudioClip buttonHover;
    public AudioClip buttonClick;

    private AudioSource audioSource;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        audioSource = GetComponent<AudioSource>();

        // Spawned once by the Bootstrapper and kept across scenes, so every scene has button sounds.
        // Copies placed in a scene are destroyed above because this one already exists.
        DontDestroyOnLoad(gameObject);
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
