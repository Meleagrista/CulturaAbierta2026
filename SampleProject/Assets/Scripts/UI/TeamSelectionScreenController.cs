using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

public class TeamSelectionScreenController : UIScreen
{
    [Header("Entrance")]
    [Tooltip("Seconds to wait (once the screen is visible and running smoothly) before the characters slide in.")]
    [SerializeField] private float startDelaySeconds = 0.2f;
    [Tooltip("Seconds for Tragantía and the Mano to slide in from their sides.")]
    [SerializeField] private float slideSeconds = 0.6f;
    [Tooltip("Seconds for the title, VS, team names and 'Elige tu ejército' to fade in (after the slide).")]
    [SerializeField] private float textFadeSeconds = 0.4f;
    [Tooltip("Seconds after the characters arrive before they can be hovered or clicked.")]
    [SerializeField] private float selectableDelaySeconds = 0.4f;

    [Header("Sounds")]
    [Tooltip("Seconds after the title sound starts before the menu music begins.")]
    [SerializeField] private float musicDelaySeconds = 2f;

    [Header("Exit")]
    [Tooltip("Seconds for everything except the chosen side to fade to black.")]
    [SerializeField] private float exitFadeSeconds = 0.5f;
    [Tooltip("Extra seconds the chosen side stays visible before the scene fade covers it too.")]
    [SerializeField] private float chosenExtraSeconds = 0.3f;

    // The character images start this far off-screen (percent of their half of the screen).
    private const float OffScreenPercent = -130f;

    private Button m_leftOptionButton;
    private Button m_rightOptionButton;

    private VisualElement m_screen;
    private VisualElement m_blocker;
    private readonly List<VisualElement> m_characterSlots = new List<VisualElement>();
    private readonly List<VisualElement> m_texts = new List<VisualElement>();
    private bool m_choosing;

    private void OnEnable()
    {
        m_leftOptionButton = Root.Q<Button>("andalucia-half");
        m_rightOptionButton = Root.Q<Button>("mancha-half");

        m_leftOptionButton.clicked += OnLeftClicked;
        m_rightOptionButton.clicked += OnRightClicked;

        m_leftOptionButton.RegisterCallback<PointerEnterEvent>(OnPointerEnterButton);
        m_rightOptionButton.RegisterCallback<PointerEnterEvent>(OnPointerEnterButton);

        m_leftOptionButton.RegisterCallback<PointerLeaveEvent>(OnPointerLeaveButton);
        m_rightOptionButton.RegisterCallback<PointerLeaveEvent>(OnPointerLeaveButton);

        UIAudioManager.Instance.RegisterButton(m_leftOptionButton);
        UIAudioManager.Instance.RegisterButton(m_rightOptionButton);
    }

    private void OnDisable()
    {
        m_leftOptionButton.clicked -= OnLeftClicked;
        m_rightOptionButton.clicked -= OnRightClicked;

        m_leftOptionButton.UnregisterCallback<PointerEnterEvent>(OnPointerEnterButton);
        m_rightOptionButton.UnregisterCallback<PointerEnterEvent>(OnPointerEnterButton);

        m_leftOptionButton.UnregisterCallback<PointerLeaveEvent>(OnPointerLeaveButton);
        m_rightOptionButton.UnregisterCallback<PointerLeaveEvent>(OnPointerLeaveButton);

        UIAudioManager.Instance.UnregisterButton(m_leftOptionButton);
        UIAudioManager.Instance.UnregisterButton(m_rightOptionButton);
    }

    private void Start()
    {
        m_screen = m_leftOptionButton.parent;
        CollectAnimatedElements();
        PlayEntrance();
    }

    private void OnPointerEnterButton(PointerEnterEvent evt)
    {
        if (!m_choosing)
        {
            ((VisualElement)evt.currentTarget).BringToFront();
        }
    }

    private void OnPointerLeaveButton(PointerLeaveEvent evt)
    {
        if (!m_choosing)
        {
            ((VisualElement)evt.currentTarget).SendToBack();
        }
    }

    private void OnLeftClicked() => Choose(m_leftOptionButton, m_rightOptionButton, Side.Left);

    private void OnRightClicked() => Choose(m_rightOptionButton, m_leftOptionButton, Side.Right);

    // ---------- Entrance ----------

    private void CollectAnimatedElements()
    {
        // Each character image goes in a wrapper that slides, so its own hover scale keeps working.
        // Both slide by -110%: the La Mancha button is mirrored (scale -1), so for it that means "from the right".
        foreach (var button in new[] { m_leftOptionButton, m_rightOptionButton })
        {
            Image character = button.Q<Image>();
            if (character != null)
            {
                m_characterSlots.Add(UIAnim.WrapInFullSlot(character, "character-slot"));
            }

            Label teamName = button.Q<Label>();
            if (teamName != null)
            {
                m_texts.Add(teamName);
            }
        }

        // Title, VS and "Elige tu ejército": everything on the screen that isn't one of the two buttons.
        foreach (var child in m_screen.Children())
        {
            if (child != m_leftOptionButton && child != m_rightOptionButton)
            {
                m_texts.Add(child);
            }
        }
    }

    private void PlayEntrance()
    {
        foreach (var slot in m_characterSlots)
        {
            UIAnim.SetX(slot, OffScreenPercent);
        }
        foreach (var text in m_texts)
        {
            text.style.opacity = 0f;
        }

        // Nothing can be hovered or clicked until the characters have arrived (plus a short delay).
        m_blocker = UIAnim.CreateInputBlocker();
        m_screen.Add(m_blocker);

        // Wait until the slide can actually be seen from its start:
        //  - coming back from a level, the scene is still fading in from black;
        //  - right after pressing Play (or loading), the first frames can take very long, and the
        //    animation runs on real time, so it would be almost over by the first frame shown.
        // So: no scene fade, a few smooth frames in a row, then startDelaySeconds, then slide.
        const float smoothFrameSeconds = 1f / 20f;
        const int smoothFramesNeeded = 3;
        int smoothFrames = 0;
        bool waiting = true;
        m_screen.schedule.Execute(() =>
        {
            bool fading = GameManager.Instance != null && GameManager.Instance.IsTransitioning;
            smoothFrames = !fading && Time.unscaledDeltaTime < smoothFrameSeconds ? smoothFrames + 1 : 0;
            if (smoothFrames < smoothFramesNeeded)
            {
                return;
            }
            waiting = false;
            UIAnim.After(m_screen, startDelaySeconds, SlideCharactersIn);
        }).Every(16).Until(() => !waiting);
    }

    private void SlideCharactersIn()
    {
        UIAudioManager.Instance.PlaySFX("MenuSting");

        for (int i = 0; i < m_characterSlots.Count; i++)
        {
            bool last = i == m_characterSlots.Count - 1;
            UIAnim.SlideX(m_characterSlots[i], OffScreenPercent, 0f, slideSeconds,
                last ? OnCharactersArrived : null, Easing.OutCubic);
        }
        if (m_characterSlots.Count == 0)
        {
            OnCharactersArrived();
        }
    }

    private void OnCharactersArrived()
    {
        // Title sound, then the menu music once it has had time to play.
        UIAudioManager.Instance.PlaySFX("MenuTitle");
        UIAnim.After(m_screen, musicDelaySeconds, () =>
        {
            if (!m_choosing && MusicManager.Instance != null)
            {
                MusicManager.Instance.PlayMenuMusic();
            }
        });

        foreach (var text in m_texts)
        {
            UIAnim.Fade(text, 0f, 1f, textFadeSeconds);
        }

        UIAnim.After(m_screen, selectableDelaySeconds, () => m_blocker?.RemoveFromHierarchy());
    }

    // ---------- Exit ----------

    // Everything but the chosen side fades to black; the chosen side goes a bit later (with the scene fade).
    private void Choose(Button chosen, Button other, Side side)
    {
        if (m_choosing)
        {
            return;
        }
        m_choosing = true;
        other.pickingMode = PickingMode.Ignore;

        string scene = GameStateSO.Instance.StartRun(side);

        chosen.BringToFront();
        var black = new VisualElement { name = "exit-fade", pickingMode = PickingMode.Position };
        black.style.position = Position.Absolute;
        black.style.left = 0;
        black.style.top = 0;
        black.style.right = 0;
        black.style.bottom = 0;
        black.style.backgroundColor = Color.black;
        m_screen.Insert(m_screen.IndexOf(chosen), black);

        UIAnim.Fade(black, 0f, 1f, exitFadeSeconds,
            () => UIAnim.After(m_screen, chosenExtraSeconds, () => LoadScene(scene)));
    }
}