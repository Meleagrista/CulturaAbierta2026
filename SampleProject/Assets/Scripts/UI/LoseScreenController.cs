using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

public class LoseScreenController : UIScreen
{
    [Tooltip("One line per defeat: element 0 = first defeat, 1 = second, ... The last one (no lives left) is the end screen line.")]
    [TextArea(1, 3)]
    [SerializeField] private List<string> messages = new List<string>();

    [Header("End screen (no lives left)")]
    [Tooltip("Banner shown instead of Derrota when the last life is lost.")]
    [SerializeField] private Texture2D gameOverBanner;

    [Header("Animation")]
    [Tooltip("Seconds for the screen to darken.")]
    [SerializeField] private float darkenSeconds = 0.4f;
    [Tooltip("Seconds for the banner to appear.")]
    [SerializeField] private float bannerSeconds = 0.4f;
    [Tooltip("Seconds for the commander to slide in.")]
    [SerializeField] private float slideSeconds = 0.5f;
    [Tooltip("Seconds for the bubble to fade in.")]
    [SerializeField] private float bubbleFadeSeconds = 0.3f;
    [Tooltip("Typing speed of the text. Clicking shows it all.")]
    [SerializeField] private float charactersPerSecond = 40f;
    [Tooltip("Seconds for the buttons to appear once the text has finished.")]
    [SerializeField] private float buttonsFadeSeconds = 0.3f;

    private EndScreenSequence m_sequence;

    private Label m_messageLabel;
    private VisualElement m_banner;
    private Button m_retryButton;
    private Button m_homeButton;

    private void OnEnable()
    {
        m_retryButton = Root.Q<Button>("retry-button");
        m_homeButton = Root.Q<Button>("home-button");
        m_messageLabel = Root.Q<Label>("message-label");
        m_banner = Root.Q("banner");

        m_retryButton.clicked += OnRetryClicked;
        m_homeButton.clicked += OnHomeClicked;

        UIAudioManager.Instance.RegisterButton(m_retryButton);
        UIAudioManager.Instance.RegisterButton(m_homeButton);

    }

    private void OnDisable()
    {
        m_retryButton.clicked -= OnRetryClicked;
        m_homeButton.clicked -= OnHomeClicked;

        UIAudioManager.Instance.UnregisterButton(m_retryButton);
        UIAudioManager.Instance.UnregisterButton(m_homeButton);

    }

    private void Start()
    {
        m_sequence = CreateSequence();
        Hide();
        EventManager.StartListening(Event.GAME_LOSE_EVENT, OnGameLose);
    }

    private void OnDestroy() => EventManager.StopListening(Event.GAME_LOSE_EVENT, OnGameLose);

    private void OnGameLose(Dictionary<string, object> message)
    {
        UIAudioManager.Instance.PlaySFX("DefeatDrum");
        UIAudioManager.Instance.PlaySFX("DefeatMelody");
        // CombatManager has already registered this defeat (GameStateSO.RegisterRoundResult)
        // before the lose event, so EnemyWins includes it.
        int defeats = GameStateSO.Instance.EnemyWins;

        // The line depends on how many lives are gone: 1st defeat = element 0, and so on.
        if (m_messageLabel != null && messages.Count > 0)
        {
            m_messageLabel.text = messages[Mathf.Clamp(defeats - 1, 0, messages.Count - 1)];
        }

        // No lives left (GameStateSO.Lives defeats): this becomes the end screen.
        if (GameStateSO.Instance.IsMatchLost())
        {
            ShowEndScreen();
        }

        // Darken, banner, commander + typed line, then the buttons.
        Show();
        m_sequence.Play(m_messageLabel != null ? m_messageLabel.text : "");
    }

    private EndScreenSequence CreateSequence() => new EndScreenSequence(Root, slideSeconds, bubbleFadeSeconds, charactersPerSecond)
    {
        darkenSeconds = darkenSeconds,
        bannerSeconds = bannerSeconds,
        buttonsFadeSeconds = buttonsFadeSeconds,
    };

    // Game Over banner, no Retry: the only way out is back to the start.
    private void ShowEndScreen()
    {
        if (m_banner != null && gameOverBanner != null)
        {
            m_banner.style.backgroundImage = new StyleBackground(gameOverBanner);
        }

        m_retryButton.style.display = DisplayStyle.None;
    }

    // Replays the same level (same tier, same scene).
    private void OnRetryClicked() => LoadScene(SceneManager.GetActiveScene().name);

    private void OnHomeClicked() => LoadScene(LevelListSO.Instance.titleScene);
}
