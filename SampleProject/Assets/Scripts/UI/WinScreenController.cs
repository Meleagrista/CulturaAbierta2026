using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public class WinScreenController : UIScreen
{
    [Tooltip("One line per difficulty tier: element 0 = first tier, 1 = second, 2 = third.")]
    [TextArea(1, 3)]
    [SerializeField] private List<string> messages = new List<string>();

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

    private Button m_nextButton;
    private Button m_homeButton;
    private Label m_messageLabel;

    private void OnEnable()
    {
        m_nextButton = Root.Q<Button>("next-button");
        m_homeButton = Root.Q<Button>("home-button");
        m_messageLabel = Root.Q<Label>("message-label");

        m_nextButton.clicked += OnNextClicked;
        m_homeButton.clicked += OnHomeClicked;

        UIAudioManager.Instance.RegisterButton(m_nextButton);
        UIAudioManager.Instance.RegisterButton(m_homeButton);
    }

    private void OnDisable()
    {
        m_nextButton.clicked -= OnNextClicked;
        m_homeButton.clicked -= OnHomeClicked;

        UIAudioManager.Instance.UnregisterButton(m_nextButton);
        UIAudioManager.Instance.UnregisterButton(m_homeButton);
    }

    private void Start()
    {
        m_sequence = CreateSequence();
        Hide();
        EventManager.StartListening(Event.GAME_WIN_EVENT, OnGameWin);
    }

    private void OnDestroy() => EventManager.StopListening(Event.GAME_WIN_EVENT, OnGameWin);

    private void OnGameWin(Dictionary<string, object> message)
    {
        SetTierMessage(m_messageLabel, messages);
        string line = m_messageLabel.text;

        // Darken, banner, commander + typed line, then the buttons.
        Show();
        UIAudioManager.Instance.PlaySFX("Victory");
        m_sequence.Play(line);
    }

    private EndScreenSequence CreateSequence() => new EndScreenSequence(Root, slideSeconds, bubbleFadeSeconds, charactersPerSecond)
    {
        darkenSeconds = darkenSeconds,
        bannerSeconds = bannerSeconds,
        buttonsFadeSeconds = buttonsFadeSeconds,
    };

    // Random level from the next tier (back to the start if there is none).
    // The WinLast screens hide this button in their UXML.
    private void OnNextClicked()
    {
        string next = GameStateSO.Instance.AdvanceTier();
        LoadScene(next ?? LevelListSO.Instance.titleScene);
    }

    private void OnHomeClicked() => LoadScene(LevelListSO.Instance.titleScene);
}
