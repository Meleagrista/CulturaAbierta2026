using System;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

/// <summary>
/// Small tween helpers for UI Toolkit, built on UI Toolkit's own animation system
/// (runs on unscaled time, so it isn't affected by Time.timeScale).
/// </summary>
public static class UIAnim
{
    /// <summary>Animates a float from 'from' to 'to' and applies it every frame. 'done' runs at the end.</summary>
    public static void Tween(VisualElement element, float from, float to, float seconds,
        Action<VisualElement, float> apply, Action done = null, Func<float, float> ease = null)
    {
        apply(element, from);
        if (seconds <= 0f)
        {
            apply(element, to);
            done?.Invoke();
            return;
        }

        var anim = element.experimental.animation
            .Start(from, to, Mathf.RoundToInt(seconds * 1000f), apply)
            .Ease(ease ?? Easing.OutCubic);
        if (done != null)
        {
            anim.OnCompleted(done);
        }
    }

    public static void Fade(VisualElement element, float from, float to, float seconds, Action done = null)
    {
        Tween(element, from, to, seconds, (e, v) => e.style.opacity = v, done, Easing.InOutQuad);
    }

    /// <summary>Slides horizontally using 'translate', in percent of the element's own width.</summary>
    public static void SlideX(VisualElement element, float fromPercent, float toPercent, float seconds,
        Action done = null, Func<float, float> ease = null)
    {
        Tween(element, fromPercent, toPercent, seconds,
            (e, v) => e.style.translate = new Translate(Length.Percent(v), 0), done, ease);
    }

    public static void SetX(VisualElement element, float percent)
    {
        element.style.translate = new Translate(Length.Percent(percent), 0);
    }

    /// <summary>Runs 'action' after 'seconds'.</summary>
    public static void After(VisualElement element, float seconds, Action action)
    {
        element.schedule.Execute(action).StartingIn((long)(Mathf.Max(0f, seconds) * 1000f));
    }

    /// <summary>
    /// Puts 'child' inside a new invisible element that fills the same parent, so the wrapper can be
    /// moved without touching the child's own position, translate or scale (or its USS rules).
    /// </summary>
    public static VisualElement WrapInFullSlot(VisualElement child, string name)
    {
        var slot = new VisualElement { name = name, pickingMode = PickingMode.Ignore };
        slot.style.position = Position.Absolute;
        slot.style.left = 0;
        slot.style.top = 0;
        slot.style.right = 0;
        slot.style.bottom = 0;

        VisualElement parent = child.parent;
        parent.Insert(parent.IndexOf(child), slot);
        slot.Add(child);
        return slot;
    }

    /// <summary>A transparent full-size element that swallows pointer input while it's in the tree.</summary>
    public static VisualElement CreateInputBlocker()
    {
        var blocker = new VisualElement { name = "input-blocker", pickingMode = PickingMode.Position };
        blocker.style.position = Position.Absolute;
        blocker.style.left = 0;
        blocker.style.top = 0;
        blocker.style.right = 0;
        blocker.style.bottom = 0;
        return blocker;
    }
}
