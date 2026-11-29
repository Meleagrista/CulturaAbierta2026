using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

/// <summary>
/// Entrance of the win / lose screens, shared by both controllers:
/// 1. the screen darkens, 2. the banner appears, 3. the commander slides in and the line types out
/// (click to show it all), 4. the buttons appear. The elements are found in the screen's UXML,
/// so the six win/lose layouts need no changes.
/// </summary>
public class EndScreenSequence
{
    public float darkenSeconds = 0.4f;
    public float bannerSeconds = 0.4f;
    public float buttonsFadeSeconds = 0.3f;

    private readonly VisualElement m_overlay;
    private readonly VisualElement m_banner;
    private readonly DialogPresenter m_dialog;
    private readonly List<Button> m_buttons;

    public EndScreenSequence(VisualElement root, float slideSeconds, float bubbleFadeSeconds, float charactersPerSecond)
    {
        m_overlay = root.Q(className: "overlay") ?? root;

        Label label = root.Q<Label>("message-label");
        VisualElement commander = root.Q(className: "tragantia") ?? root.Q(className: "mano-negra");
        m_dialog = new DialogPresenter(commander, label.parent, label)
        {
            slideSeconds = slideSeconds,
            fadeSeconds = bubbleFadeSeconds,
            charactersPerSecond = charactersPerSecond,
        };

        // The Lose screens name their banner; on the Win screens it's the first element.
        m_banner = root.Q("banner") ?? (m_overlay.childCount > 0 ? m_overlay[0] : null);
        m_buttons = root.Query<Button>().ToList();

        // Click while the line is typing: show it all.
        m_overlay.RegisterCallback<ClickEvent>(_ => m_dialog.Skip());
    }

    /// <summary>Plays the whole entrance with 'line' as the commander's text. Call after Show().</summary>
    public void Play(string line)
    {
        // Start state: nothing visible, buttons not clickable.
        m_overlay.style.opacity = 0f;
        if (m_banner != null)
        {
            m_banner.style.opacity = 0f;
        }
        m_dialog.HideNow(false);
        foreach (var button in m_buttons)
        {
            button.style.opacity = 0f;
            button.pickingMode = PickingMode.Ignore;
        }

        UIAnim.Fade(m_overlay, 0f, 1f, darkenSeconds, ShowBanner);

        void ShowBanner()
        {
            if (m_banner == null)
            {
                ShowDialog();
                return;
            }
            UIAnim.Fade(m_banner, 0f, 1f, bannerSeconds);
            UIAnim.Tween(m_banner, 0.85f, 1f, bannerSeconds,
                (e, v) => e.style.scale = new Scale(new Vector3(v, v, 1f)), ShowDialog, Easing.OutBack);
        }

        void ShowDialog() => m_dialog.SlideIn(false, () => m_dialog.Type(line, ShowButtons));

        void ShowButtons()
        {
            // Buttons hidden by the screen (display: none, e.g. Retry on game over) stay hidden.
            foreach (var button in m_buttons)
            {
                if (IsHidden(button))
                {
                    continue;
                }
                button.pickingMode = PickingMode.Position;
                UIAnim.Fade(button, 0f, 1f, buttonsFadeSeconds);
            }
        }
    }

    // Hidden either inline (UXML or code, e.g. Retry on game over) or by USS.
    private static bool IsHidden(VisualElement element)
    {
        StyleEnum<DisplayStyle> inline = element.style.display;
        if (inline.keyword == StyleKeyword.Undefined && inline.value == DisplayStyle.None)
        {
            return true;
        }
        return element.resolvedStyle.display == DisplayStyle.None;
    }
}
