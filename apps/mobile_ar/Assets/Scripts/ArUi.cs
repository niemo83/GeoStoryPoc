using System;
using GeoStory.Core;
using UnityEngine;
using UnityEngine.UIElements;

// The on-screen interface of the AR view, drawn with UI Toolkit like GameUi. It only shows
// what ArController and ArViewSession say and passes taps on. The readout of the AR state is
// for development builds, which are the only ones that can open this view.
[RequireComponent(typeof(UIDocument))]
public class ArUi : MonoBehaviour
{
    private const float RefreshSeconds = 0.2f;

    private static readonly Color PanelColour = new Color(0f, 0f, 0f, 0.6f);
    private static readonly Color ActionColour = new Color32(0x2E, 0x7D, 0x32, 0xFF);
    private static readonly Color BackColour = new Color(0.1f, 0.2f, 0.3f, 0.8f);

    private ArController ar;
    private Font font;
    private Label message;
    private Label readout;
    private Button backButton;
    private Button actionButton;
    private Action action;
    private float nextRefresh;

    private void Start()
    {
        ar = GetComponent<ArController>();
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var screen = new VisualElement();
        screen.pickingMode = PickingMode.Ignore;
        Fill(screen.style);
        GetComponent<UIDocument>().rootVisualElement.Add(screen);

        backButton = NewButton("Back", 44, BackColour, () => ar.Leave());
        backButton.style.position = Position.Absolute;
        backButton.style.left = 24;
        backButton.style.top = 70;
        backButton.style.width = 300;
        backButton.style.height = 130;
        screen.Add(backButton);

        readout = NewLabel(30, FontStyle.Normal);
        readout.style.position = Position.Absolute;
        readout.style.right = 24;
        readout.style.top = 70;
        Panel(readout.style, 14, 12);
        screen.Add(readout);

        message = NewLabel(40, FontStyle.Normal);
        message.style.position = Position.Absolute;
        message.style.left = Length.Percent(5);
        message.style.right = Length.Percent(5);
        message.style.top = Length.Percent(17);
        Panel(message.style, 24, 28);
        screen.Add(message);

        var bottom = new VisualElement();
        bottom.pickingMode = PickingMode.Ignore;
        bottom.style.position = Position.Absolute;
        bottom.style.left = 0;
        bottom.style.right = 0;
        bottom.style.bottom = 0;
        bottom.style.paddingBottom = 90;
        bottom.style.alignItems = Align.Center;
        screen.Add(bottom);

        actionButton = NewButton("", 52, ActionColour, () => { if (action != null) action(); });
        actionButton.style.width = Length.Percent(84);
        actionButton.style.height = 150;
        bottom.Add(actionButton);

        Refresh();
    }

    private void Update()
    {
        if (Time.unscaledTime < nextRefresh)
        {
            return;
        }
        nextRefresh = Time.unscaledTime + RefreshSeconds;
        Refresh();
    }

    // True when a touch is on one of the buttons, so a tap on a button does not also place an object.
    public bool IsOverButton(Vector2 screenPosition)
    {
        var panel = GetComponent<UIDocument>().rootVisualElement.panel;
        var onPanel = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(screenPosition.x, Screen.height - screenPosition.y));
        var picked = panel.Pick(onPanel);
        return picked != null && (picked is Button || picked.GetFirstAncestorOfType<Button>() != null);
    }

    private void Refresh()
    {
        var session = ar.Session;
        message.text = ArMessages.For(session);

        switch (session.Stage)
        {
            case ArStage.Explaining:
                SetAction("Continue", () => ar.Continue());
                break;
            case ArStage.Stopped:
                SetAction(session.CanRestart ? "Try again" : null, () => ar.TryAgain());
                break;
            case ArStage.Ready:
                SetAction(session.HasObject ? "Clear" : null, () => ar.Clear());
                break;
            default:
                SetAction(null, null);
                break;
        }

        readout.text = string.Format("AR: {0}\nSurfaces {1}\n{2:0} frames/s", session.Stage, ar.PlaneCount, ar.FramesPerSecond);
    }

    private void SetAction(string text, Action onClick)
    {
        action = onClick;
        actionButton.style.display = text == null ? DisplayStyle.None : DisplayStyle.Flex;
        actionButton.text = text ?? "";
    }

    private Label NewLabel(int size, FontStyle fontStyle)
    {
        var label = new Label();
        label.pickingMode = PickingMode.Ignore;
        label.style.fontSize = size;
        label.style.color = Color.white;
        label.style.whiteSpace = WhiteSpace.Normal;
        label.style.unityFontStyleAndWeight = fontStyle;
        UseFont(label.style);
        return label;
    }

    private Button NewButton(string text, int size, Color colour, Action onClick)
    {
        var button = new Button(onClick);
        button.text = text;
        button.style.fontSize = size;
        button.style.color = Color.white;
        button.style.backgroundColor = colour;
        button.style.borderTopWidth = 0;
        button.style.borderBottomWidth = 0;
        button.style.borderLeftWidth = 0;
        button.style.borderRightWidth = 0;
        Round(button.style, 28);
        UseFont(button.style);
        return button;
    }

    private void UseFont(IStyle style)
    {
        if (font != null)
        {
            style.unityFontDefinition = FontDefinition.FromFont(font);
        }
    }

    private static void Fill(IStyle style)
    {
        style.position = Position.Absolute;
        style.left = 0;
        style.right = 0;
        style.top = 0;
        style.bottom = 0;
    }

    private static void Panel(IStyle style, float radius, float padding)
    {
        style.backgroundColor = PanelColour;
        Round(style, radius);
        style.paddingTop = padding;
        style.paddingBottom = padding;
        style.paddingLeft = padding;
        style.paddingRight = padding;
    }

    private static void Round(IStyle style, float radius)
    {
        style.borderTopLeftRadius = radius;
        style.borderTopRightRadius = radius;
        style.borderBottomLeftRadius = radius;
        style.borderBottomRightRadius = radius;
    }
}
