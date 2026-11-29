using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Scene fade")]
    [Tooltip("Panel settings for the black fade layer (same as the rest of the UI).")]
    [SerializeField] private PanelSettings fadePanelSettings;
    [Tooltip("Seconds to fade to black before loading a scene.")]
    [SerializeField] private float fadeOutSeconds = 0.4f;
    [Tooltip("Seconds to fade back in after the new scene has loaded.")]
    [SerializeField] private float fadeInSeconds = 0.4f;

    private VisualElement m_fade;
    private bool m_loading;

    /// <summary>True while fading out, loading or fading back in. Screens wait for it before their entrance.</summary>
    public bool IsTransitioning => m_loading;

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
        EventManager.StartListening(Event.LEVEL_LOAD_EVENT, OnLoadLevel);
        CreateFadeLayer();
    }

    void OnDestroy() => EventManager.StopListening(Event.LEVEL_LOAD_EVENT, OnLoadLevel);

    private void OnLoadLevel(Dictionary<string, object> msg)
    {
        if (m_loading)
        {
            return;
        }

        string sceneName = (string)msg["sceneName"];

        StartCoroutine(LoadScene(sceneName));
    }

    private IEnumerator LoadScene(string sceneName)
    {
        m_loading = true;

        // Fade to black (and swallow clicks meanwhile).
        if (m_fade != null)
        {
            m_fade.pickingMode = PickingMode.Position;
            UIAnim.Fade(m_fade, m_fade.resolvedStyle.opacity, 1f, fadeOutSeconds);
            yield return new WaitForSecondsRealtime(fadeOutSeconds);
        }

        AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
        yield return op;

        EventManager.TriggerEvent(Event.GAME_STARTED_EVENT, new Dictionary<string, object>
        {
            { "sceneName", sceneName }
        });

        // The first frames of a new scene can be very slow; the fade runs on real time, so it would be
        // over before it's seen. Wait for a few smooth frames in a row (at most 2 s), then fade back in.
        int smoothFrames = 0;
        float waited = 0f;
        while (smoothFrames < 3 && waited < 2f)
        {
            yield return null;
            waited += Time.unscaledDeltaTime;
            smoothFrames = Time.unscaledDeltaTime < 1f / 20f ? smoothFrames + 1 : 0;
        }

        if (m_fade != null)
        {
            UIAnim.Fade(m_fade, 1f, 0f, fadeInSeconds);
            yield return new WaitForSecondsRealtime(fadeInSeconds);
            m_fade.pickingMode = PickingMode.Ignore;
        }

        m_loading = false;
    }

    // A full-screen black element in its own UIDocument, drawn above every other UI (high sort order).
    // GameManager is kept across scenes, so the layer survives the load.
    private void CreateFadeLayer()
    {
        if (fadePanelSettings == null)
        {
            Debug.LogWarning("GameManager: no Fade Panel Settings assigned, scene changes won't fade.", this);
            return;
        }

        // Re-enabled after setting the panel so it builds its root on that panel.
        var document = gameObject.AddComponent<UIDocument>();
        document.enabled = false;
        document.panelSettings = fadePanelSettings;
        document.sortingOrder = 1000;
        document.enabled = true;

        // This document has no UXML, so its root has no content and no size of its own:
        // stretch it over the whole screen, or the black layer inside it would be 0 pixels tall.
        VisualElement root = document.rootVisualElement;
        root.pickingMode = PickingMode.Ignore;
        root.style.position = Position.Absolute;
        root.style.left = 0;
        root.style.top = 0;
        root.style.right = 0;
        root.style.bottom = 0;

        m_fade = new VisualElement { name = "scene-fade", pickingMode = PickingMode.Ignore };
        m_fade.style.position = Position.Absolute;
        m_fade.style.left = 0;
        m_fade.style.top = 0;
        m_fade.style.right = 0;
        m_fade.style.bottom = 0;
        m_fade.style.backgroundColor = Color.black;
        m_fade.style.opacity = 0f;
        root.Add(m_fade);
    }
}
