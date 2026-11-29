using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>
/// Tutorial overlay for the first (easy) level, shown once after picking a team in TeamSelection.
/// Same bubble and commander as the win/lose screens; each step can point arrows at HUD elements
/// or at the grid. Click anywhere to go to the next step.
/// </summary>
public class TutorialController : UIScreen
{
    public enum Target
    {
        None,
        Money,
        Cards,      
        Grid,
        FightButton
    }

    public enum BubblePosition
    {
        Bottom,     
        Top         
    }

    public enum CommanderSide
    {
        Left,
        Right
    }

    [Serializable]
    public class Step
    {
        [TextArea(2, 6)] public string text;
        public Target target;
        public BubblePosition bubble;
        public CommanderSide commander;
        [Tooltip("Use the bubble with the Morcho (owl) on top. Only looks right with the bubble at the Top (it isn't flipped upside down there).")]
        public bool owlBubble;
    }

    /// <summary>True while the tutorial is open; the grid ignores input meanwhile.</summary>
    public static bool IsActive { get; private set; }

    [Header("Look")]
    [Tooltip("USS class of the commander image, from WinLoseScreen.uss: tragantia or mano-negra.")]
    [SerializeField] private string commanderClass = "tragantia";

    [Header("Steps")]
    [SerializeField] private List<Step> steps = new List<Step>();

    [Header("Testing")]
    [Tooltip("Show the tutorial even when the level wasn't entered from TeamSelection.")]
    [SerializeField] private bool alwaysShow;

    [Header("Arrows")]
    [Tooltip("Gap in pixels between the arrow tip and what it points at.")]
    [SerializeField] private float arrowGap = 15f;
    [Tooltip("How far above the targets the arrows fan out from. Lower = more spread.")]
    [SerializeField] private float arrowFanHeight = 350f;

    [Header("Animation")]
    [Tooltip("Seconds after the level appears before the tutorial shows up. Meanwhile the tutorial is invisible but the HUD and grid already can't be used.")]
    [SerializeField] private float inputDelaySeconds = 0.5f;
    [Tooltip("Seconds for the dark overlay to fade in at the start and out at the end.")]
    [SerializeField] private float overlayFadeSeconds = 0.3f;
    [Tooltip("Seconds for the commander to slide in or out.")]
    [SerializeField] private float slideSeconds = 0.5f;
    [Tooltip("Seconds for the bubble to fade in or out.")]
    [SerializeField] private float bubbleFadeSeconds = 0.3f;
    [Tooltip("Typing speed of the text.")]
    [SerializeField] private float charactersPerSecond = 40f;

    private static readonly string[] s_commanderClasses = { "tragantia", "mano-negra" };

    private VisualElement m_root;
    private VisualElement m_commander;
    private Label m_label;
    private VisualElement m_arrowLayer;

    private VisualElement m_hudRoot;
    private GridManager m_playerGrid;

    private int m_step = -1;

    private DialogPresenter m_dialog;
    private bool m_busy;          // animating: clicks are ignored
    private bool m_arrowsShown;   // arrows only appear once the line has finished typing

    private void OnEnable()
    {
        m_root = Root.Q("tutorial");
        m_commander = Root.Q("commander");
        m_label = Root.Q<Label>("tutorial-label");
        m_arrowLayer = Root.Q("arrow-layer");

        foreach (var cls in s_commanderClasses)
        {
            m_commander.RemoveFromClassList(cls);
        }
        m_commander.AddToClassList(commanderClass);

        m_root.RegisterCallback<ClickEvent>(OnClicked);
        m_root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
    }

    private void OnDisable()
    {
        m_root.UnregisterCallback<ClickEvent>(OnClicked);
        m_root.UnregisterCallback<GeometryChangedEvent>(OnGeometryChanged);
        IsActive = false;
    }

    private void Start()
    {
        bool show = GameStateSO.Instance.ConsumeTutorial() || alwaysShow;
        if (!show || steps.Count == 0)
        {
            Hide();
            return;
        }

        FindSceneReferences();

        m_dialog = new DialogPresenter(m_commander, Root.Q("bubble"), m_label)
        {
            slideSeconds = slideSeconds,
            fadeSeconds = bubbleFadeSeconds,
            charactersPerSecond = charactersPerSecond,
        };

        // During the delay the tutorial is invisible (opacity 0) but already blocks the HUD and grid
        // (IsActive, and the transparent overlay still catches clicks). Then the overlay fades in
        // and the first step slides in.
        IsActive = true;
        m_busy = true;
        Show();
        ApplyLayout(steps[0]);
        m_dialog.HideNow(steps[0].commander == CommanderSide.Right);
        m_root.style.opacity = 0f;
        UIAnim.After(m_root, inputDelaySeconds,
            () => UIAnim.Fade(m_root, 0f, 1f, overlayFadeSeconds, () => EnterStep(0)));
    }

    // The HUD and the player grid are found in the scene, so the prefab needs no wiring.
    private void FindSceneReferences()
    {
        var hud = FindAnyObjectByType<BattleHUDController>();
        if (hud != null)
        {
            m_hudRoot = hud.GetComponent<UIDocument>().rootVisualElement;
        }

        foreach (var grid in FindObjectsByType<GridManager>(FindObjectsSortMode.None))
        {
            if (!grid.isEnemy)
            {
                m_playerGrid = grid;
                break;
            }
        }
    }

    // Click while typing: show the whole line. Click after: next line.
    private void OnClicked(ClickEvent evt)
    {
        if (m_busy || m_dialog == null)
        {
            return;
        }

        if (m_dialog.IsTyping)
        {
            m_dialog.Skip();
            return;
        }

        GoToStep(m_step + 1);
    }

    private void GoToStep(int index)
    {
        HideArrows();

        if (index >= steps.Count)
        {
            Finish();
            return;
        }

        // Same bubble position and commander side: just type the new line in place.
        if (SameLayout(steps[m_step], steps[index]))
        {
            m_step = index;
            TypeCurrentStep();
            return;
        }

        // Different place: bubble fades out, commander slides out, then both come back at the new place.
        m_busy = true;
        m_dialog.SlideOut(() => EnterStep(index));
    }

    // Moves the (hidden) bubble and commander to the step's place, then slides them in and types the line.
    private void EnterStep(int index)
    {
        m_step = index;
        Step step = steps[index];
        bool onRight = step.commander == CommanderSide.Right;

        ApplyLayout(step);
        m_dialog.HideNow(onRight);
        m_busy = true;
        m_dialog.SlideIn(onRight, () =>
        {
            m_busy = false;
            TypeCurrentStep();
        });
    }

    private void TypeCurrentStep()
    {
        m_dialog.Type(steps[m_step].text, () =>
        {
            m_arrowsShown = true;
            // Wait one frame so the HUD has its final layout before measuring it.
            m_root.schedule.Execute(PlaceArrows);
        });
    }

    private void ApplyLayout(Step step)
    {
        m_root.EnableInClassList("tutorial--bubble-top", step.bubble == BubblePosition.Top);
        m_root.EnableInClassList("tutorial--bubble-bottom", step.bubble == BubblePosition.Bottom);
        m_root.EnableInClassList("tutorial--commander-left", step.commander == CommanderSide.Left);
        m_root.EnableInClassList("tutorial--commander-right", step.commander == CommanderSide.Right);
        m_root.EnableInClassList("tutorial--owl", step.owlBubble);
    }

    private static bool SameLayout(Step a, Step b)
    {
        return a.bubble == b.bubble && a.commander == b.commander && a.owlBubble == b.owlBubble;
    }

    // Bubble fades, commander slides out, then the whole overlay fades and the HUD is back.
    private void Finish()
    {
        m_busy = true;
        m_dialog.SlideOut(() => UIAnim.Fade(m_root, 1f, 0f, overlayFadeSeconds, () =>
        {
            IsActive = false;
            Hide();
        }));
    }

    private void HideArrows()
    {
        m_arrowsShown = false;
        m_arrowLayer.Clear();
    }

    private void OnGeometryChanged(GeometryChangedEvent evt)
    {
        if (IsActive)
        {
            PlaceArrows();
        }
    }

    private void PlaceArrows()
    {
        m_arrowLayer.Clear();
        if (!m_arrowsShown || m_step < 0 || m_step >= steps.Count)
        {
            return;
        }

        List<Rect> targets = GetTargetRects(steps[m_step].target);
        if (targets.Count == 0)
        {
            return;
        }

        // Arrows fan out from a point above the middle of all targets, like in the mockup.
        float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue;
        foreach (var r in targets)
        {
            minX = Mathf.Min(minX, r.center.x);
            maxX = Mathf.Max(maxX, r.center.x);
            minY = Mathf.Min(minY, r.yMin);
        }
        Vector2 fanOrigin = new Vector2((minX + maxX) * 0.5f, minY - arrowFanHeight);

        foreach (var r in targets)
        {
            Vector2 tip = new Vector2(r.center.x, r.yMin);
            Vector2 dir = (tip - fanOrigin).normalized;
            AddArrow(tip - dir * arrowGap, dir);
        }
    }

    private void AddArrow(Vector2 tip, Vector2 dir)
    {
        var arrow = new VisualElement { pickingMode = PickingMode.Ignore };
        arrow.AddToClassList("tutorial-arrow");
        m_arrowLayer.Add(arrow);

        const float width = 180f;
        const float height = 112f;
        Vector2 center = tip - dir * (width * 0.5f);
        arrow.style.left = center.x - width * 0.5f;
        arrow.style.top = center.y - height * 0.5f;
        arrow.style.rotate = new Rotate(Angle.Degrees(Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg));
    }

    private List<Rect> GetTargetRects(Target target)
    {
        var rects = new List<Rect>();

        switch (target)
        {
            case Target.Money:
                AddElementRect(rects, m_hudRoot?.Q("money"));
                break;

            case Target.Cards:
                var row = m_hudRoot?.Q("card-row");
                if (row != null)
                {
                    foreach (var card in row.Children())
                    {
                        AddElementRect(rects, card);
                    }
                }
                break;

            case Target.FightButton:
                AddElementRect(rects, m_hudRoot?.Q("fight-button"));
                break;

            case Target.Grid:
                if (m_playerGrid != null && Camera.main != null && m_root.panel != null)
                {
                    Vector3 center = m_playerGrid.transform.position + new Vector3(m_playerGrid.cols * m_playerGrid.cellSize * 0.5f, 0f, m_playerGrid.rows * m_playerGrid.cellSize * 0.5f);
                    Vector2 panelPos = RuntimePanelUtils.CameraTransformWorldToPanel(m_root.panel, center, Camera.main);
                    Vector2 local = m_root.WorldToLocal(panelPos);
                    rects.Add(new Rect(local, Vector2.zero));
                }
                break;
        }

        return rects;
    }

    private void AddElementRect(List<Rect> rects, VisualElement element)
    {
        if (element == null || element.resolvedStyle.display == DisplayStyle.None)
        {
            return;
        }
        rects.Add(m_root.WorldToLocal(element.worldBound));
    }
}
