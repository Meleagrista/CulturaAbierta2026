using System;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

/// <summary>
/// Commander + speech bubble + typed text, shared by the tutorial and the win/lose screens.
/// The commander slides in from the side it stands on; the bubble fades; the text types itself out.
/// Not a component: the screen controllers create one and pass their own timings.
/// </summary>
public class DialogPresenter
{
    public float slideSeconds = 0.5f;
    public float fadeSeconds = 0.3f;
    public float charactersPerSecond = 40f;

    private const float OffScreenPercent = 110f;

    // A typing tick plays every this many letters (every letter would sound like a machine gun).
    private const int TypeSoundEvery = 3;
    // The Mano's typing tick is the same sound as the Tragantía's, but lower (1 = normal pitch).
    private const float ManoNegraTypePitch = 0.7f;

    private readonly VisualElement m_commander;
    private readonly VisualElement m_slot;
    private readonly VisualElement m_bubble;
    private readonly Label m_label;

    private bool m_onRight;
    private string m_text = "";
    private IVisualElementScheduledItem m_typing;
    private float m_typeStart;
    private Action m_onTyped;
    private int m_shownCharacters = -1;

    // Pre-centring: the label's own alignment and top padding, read once before we change them.
    private bool m_layoutCaptured;
    private TextAnchor m_baseAlign;
    private float m_basePaddingTop;

    public bool IsTyping => m_typing != null;

    public DialogPresenter(VisualElement commander, VisualElement bubble, Label label)
    {
        m_commander = commander;
        // The commander keeps its USS position/scale; only this full-screen wrapper slides.
        m_slot = UIAnim.WrapInFullSlot(commander, "commander-slot");
        m_bubble = bubble;
        m_label = label;
    }

    /// <summary>Commander off-screen on its side, bubble invisible, no text. No animation.</summary>
    public void HideNow(bool onRight)
    {
        StopTyping();
        m_onRight = onRight;
        UIAnim.SetX(m_slot, OffX(onRight));
        m_bubble.style.opacity = 0f;
        m_label.text = "";
    }

    /// <summary>Commander slides in from its side, then the bubble fades in.</summary>
    public void SlideIn(bool onRight, Action done)
    {
        m_onRight = onRight;
        m_label.text = "";
        m_bubble.style.opacity = 0f;
        UIAnim.SlideX(m_slot, OffX(onRight), 0f, slideSeconds,
            () => UIAnim.Fade(m_bubble, 0f, 1f, fadeSeconds, done), Easing.OutCubic);
    }

    /// <summary>Bubble fades out, then the commander slides out to its side.</summary>
    public void SlideOut(Action done)
    {
        StopTyping();
        UIAnim.Fade(m_bubble, m_bubble.resolvedStyle.opacity, 0f, fadeSeconds,
            () => UIAnim.SlideX(m_slot, 0f, OffX(m_onRight), slideSeconds, done, Easing.InCubic));
    }

    /// <summary>Types 'text' letter by letter; 'done' runs when it is fully shown (also after Skip).</summary>
    public void Type(string text, Action done)
    {
        StopTyping();
        m_text = text ?? "";
        m_onTyped = done;

        if (charactersPerSecond <= 0f || m_text.Length == 0)
        {
            FinishTyping();
            return;
        }

        m_typeStart = Time.realtimeSinceStartup;
        m_shownCharacters = -1;
        PreCenter();
        ShowCharacters(0);
        m_typing = m_label.schedule.Execute(TickTyping).Every(16);
    }

    /// <summary>Shows the whole line at once if it is still typing.</summary>
    public void Skip()
    {
        if (IsTyping)
        {
            FinishTyping();
        }
    }

    private void TickTyping()
    {
        int count = Mathf.FloorToInt((Time.realtimeSinceStartup - m_typeStart) * charactersPerSecond);
        if (count >= m_text.Length)
        {
            FinishTyping();
        }
        else
        {
            ShowCharacters(count);
        }
    }

    private void FinishTyping()
    {
        StopTyping();
        m_label.text = m_text;
        m_shownCharacters = m_text.Length;
        Action done = m_onTyped;
        m_onTyped = null;
        done?.Invoke();
    }

    private void StopTyping()
    {
        m_typing?.Pause();
        m_typing = null;
    }

    // Typewriter: the label only holds the part typed so far.
    private void ShowCharacters(int count)
    {
        count = Mathf.Clamp(count, 0, m_text.Length);
        if (count == m_shownCharacters)
        {
            return;
        }
        int previous = Mathf.Max(m_shownCharacters, 0);
        m_shownCharacters = count;
        m_label.text = m_text.Substring(0, count);

        // Typing tick each time we pass another group of letters (also if a slow frame typed several).
        if (count / TypeSoundEvery > previous / TypeSoundEvery && UIAudioManager.Instance != null)
        {
            UIAudioManager.Instance.PlaySFX("DialogType", TypePitch());
        }
    }

    // Lower voice for the Mano. The screens mark the commander image with the USS class
    // "tragantia" or "mano-negra" (WinLastMancha has both, and it's the Mano speaking there).
    private float TypePitch()
    {
        bool mano = m_commander != null && m_commander.ClassListContains("mano-negra");
        return mano ? ManoNegraTypePitch : 1f;
    }

    // The label is vertically centred (e.g. middle-center), so while typing the partial text would sit
    // in the middle and jump up once the whole line is shown. Instead: measure the finished text, align
    // the label to the top and pad it by half the free space. The finished text ends up exactly where
    // centring would put it, and the typed lines grow downward from a fixed start, so nothing moves.
    private void PreCenter()
    {
        if (!m_layoutCaptured)
        {
            m_baseAlign = m_label.resolvedStyle.unityTextAlign;
            m_basePaddingTop = m_label.resolvedStyle.paddingTop;
            m_layoutCaptured = true;
        }

        TextAnchor topAlign;
        float freeSpaceShare; // how much of the free vertical space goes above the text
        switch (m_baseAlign)
        {
            case TextAnchor.MiddleLeft: topAlign = TextAnchor.UpperLeft; freeSpaceShare = 0.5f; break;
            case TextAnchor.MiddleCenter: topAlign = TextAnchor.UpperCenter; freeSpaceShare = 0.5f; break;
            case TextAnchor.MiddleRight: topAlign = TextAnchor.UpperRight; freeSpaceShare = 0.5f; break;
            case TextAnchor.LowerLeft: topAlign = TextAnchor.UpperLeft; freeSpaceShare = 1f; break;
            case TextAnchor.LowerCenter: topAlign = TextAnchor.UpperCenter; freeSpaceShare = 1f; break;
            case TextAnchor.LowerRight: topAlign = TextAnchor.UpperRight; freeSpaceShare = 1f; break;
            default: return; // already top-aligned: typing never moves it
        }

        IResolvedStyle style = m_label.resolvedStyle;
        float width = style.width - style.paddingLeft - style.paddingRight;
        float height = style.height - m_basePaddingTop - style.paddingBottom;
        if (float.IsNaN(width) || float.IsNaN(height) || width <= 0f || height <= 0f)
        {
            return; // not laid out yet: keep the normal alignment
        }

        float textHeight = m_label.MeasureTextSize(m_text, width, VisualElement.MeasureMode.Exactly,
            height, VisualElement.MeasureMode.Undefined).y;

        m_label.style.unityTextAlign = topAlign;
        m_label.style.paddingTop = m_basePaddingTop + Mathf.Max(0f, height - textHeight) * freeSpaceShare;
    }

    private static float OffX(bool onRight) => onRight ? OffScreenPercent : -OffScreenPercent;
}