using System;
using GeoStory.Core;
using GeoStory.Net;
using UnityEngine;
using UnityEngine.UIElements;

// The on-screen interface, drawn with Unity's built-in UI Toolkit. Everyone sees the
// "Explore here" button, the walk-mode switch and the scene card. A development build also shows a readout
// of the direction and the position inside the square, and the four step buttons, as
// the Flutter app does. It only shows state and passes taps on: the rules live in
// ExploreSession, StepControls and SquareMotion.
[RequireComponent(typeof(UIDocument))]
public class GameUi : MonoBehaviour
{
    private const float RefreshSeconds = 0.2f;
    private const float ButtonWidth = 230f;
    private const float ButtonHeight = 140f;

    // The settings the development picker steps through. Unknown is the plain
    // fallback view shown for an id the app does not know.
    private static readonly SceneSetting[] Settings =
    {
        SceneSetting.LakesideVillage, SceneSetting.PineForest, SceneSetting.StoneHarbour,
        SceneSetting.WindmillMeadow, SceneSetting.LookoutHill, SceneSetting.VillageSquare,
        SceneSetting.Unknown,
    };

    private static readonly Color PanelColour = new Color(0f, 0f, 0f, 0.6f);
    private static readonly Color ExploreColour = new Color32(0x2E, 0x7D, 0x32, 0xFF);
    private static readonly Color BusyColour = new Color32(0x61, 0x61, 0x61, 0xFF);
    private static readonly Color StepColour = new Color(0.1f, 0.2f, 0.3f, 0.8f);
    private static readonly Color WalkOnColour = new Color32(0x15, 0x65, 0xC0, 0xFF);

    private PhoneLook look;
    private StepControls steps;
    private GpsOffset gps;
    private ExploreController explore;
    private Speech speech;
    private SettingScene scenery;
    private Button settingButton;
    private Button walkButton;
    private Button arButton;
    private Label walkNote;

    private Font font;
    private Label readout;
    private Label position;
    private VisualElement card;
    private Label cardTitle;
    private Label cardText;
    private Label cardMeta;
    private Button exploreButton;
    private bool development;
    private float nextRefresh;

    private void Start()
    {
        look = GetComponent<PhoneLook>();
        steps = GetComponent<StepControls>();
        gps = GetComponent<GpsOffset>();
        explore = GetComponent<ExploreController>();
        speech = GetComponent<Speech>();
        scenery = FindAnyObjectByType<SettingScene>();
        development = Debug.isDebugBuild;
        if (development)
        {
            // Unity's red error overlay would sit on top of the buttons. The errors
            // still go to the log.
            Debug.developerConsoleVisible = false;
        }
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var screen = new VisualElement();
        screen.pickingMode = PickingMode.Ignore;
        Fill(screen.style);
        GetComponent<UIDocument>().rootVisualElement.Add(screen);

        if (development)
        {
            readout = NewLabel(30, FontStyle.Normal);
            readout.style.position = Position.Absolute;
            readout.style.left = 24;
            readout.style.top = 70;
            Panel(readout.style, 14, 12);
            screen.Add(readout);

            settingButton = NewButton("", 30, StepColour, NextSetting);
            settingButton.style.position = Position.Absolute;
            settingButton.style.right = 24;
            settingButton.style.top = 70;
            settingButton.style.width = 340;
            settingButton.style.height = 140;
            screen.Add(settingButton);

            arButton = NewButton("AR view", 30, StepColour, () => explore.OpenAr());
            arButton.style.position = Position.Absolute;
            arButton.style.right = 24;
            arButton.style.top = 232;
            arButton.style.width = 340;
            arButton.style.height = 110;
            screen.Add(arButton);
        }

        card = new VisualElement();
        card.pickingMode = PickingMode.Ignore;
        card.style.position = Position.Absolute;
        card.style.left = Length.Percent(5);
        card.style.right = Length.Percent(5);
        card.style.top = Length.Percent(17);
        Panel(card.style, 24, 28);
        cardTitle = NewLabel(52, FontStyle.Bold);
        cardText = NewLabel(40, FontStyle.Normal);
        cardMeta = NewLabel(30, FontStyle.Italic);
        cardMeta.style.marginTop = 12;
        card.Add(cardTitle);
        card.Add(cardText);
        if (development)
        {
            card.Add(cardMeta);
        }
        screen.Add(card);

        // Everything at the bottom is stacked from the bottom edge up.
        var bottom = new VisualElement();
        bottom.pickingMode = PickingMode.Ignore;
        bottom.style.position = Position.Absolute;
        bottom.style.left = 0;
        bottom.style.right = 0;
        bottom.style.bottom = 0;
        bottom.style.paddingBottom = 56;
        bottom.style.alignItems = Align.Center;
        screen.Add(bottom);

        if (development)
        {
            position = NewLabel(32, FontStyle.Normal);
            position.style.unityTextAlign = TextAnchor.MiddleCenter;
            position.style.marginBottom = 12;
            Panel(position.style, 14, 10);
            bottom.Add(position);
            bottom.Add(StepCross());
        }

        // The walk-mode switch, with its note above it, is shown in every build.
        walkNote = NewLabel(30, FontStyle.Normal);
        walkNote.style.width = Length.Percent(84);
        walkNote.style.marginTop = 12;
        walkNote.style.unityTextAlign = TextAnchor.MiddleCenter;
        Panel(walkNote.style, 16, 10);
        bottom.Add(walkNote);

        walkButton = NewButton("", 44, StepColour, () => explore.ToggleWalking());
        walkButton.style.width = Length.Percent(84);
        walkButton.style.height = 120;
        bottom.Add(walkButton);

        exploreButton = NewButton("Explore here", 52, ExploreColour, () => explore.Explore());
        exploreButton.style.width = Length.Percent(84);
        exploreButton.style.height = 150;
        exploreButton.style.marginTop = 24;
        bottom.Add(exploreButton);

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

    // Development only: shows the next setting without walking or asking the backend.
    private void NextSetting()
    {
        var next = (Array.IndexOf(Settings, scenery.Setting) + 1) % Settings.Length;
        scenery.Show(Settings[next], scenery.Seed);
    }

    private VisualElement StepCross()
    {
        var cross = new VisualElement();
        cross.pickingMode = PickingMode.Ignore;
        cross.Add(Row(Spacer(), StepButton("North 10 m", Direction.North), Spacer()));
        cross.Add(Row(StepButton("West 10 m", Direction.West), Spacer(), StepButton("East 10 m", Direction.East)));
        var useGps = NewButton("Use GPS", 32, StepColour, () => steps.UseGps());
        Size(useGps.style);
        var middle = NewButton("Middle", 32, StepColour, () => steps.GoToMiddle());
        Size(middle.style);
        cross.Add(Row(middle, StepButton("South 10 m", Direction.South), useGps));

        // Crossing into new squares without walking, to test walk mode indoors.
        var moveNorth = NewButton("Move 150 m\nnorth", 32, StepColour, () => gps.MoveNorth());
        Size(moveNorth.style);
        var realPosition = NewButton("Real\nposition", 32, StepColour, () => gps.ResetShift());
        Size(realPosition.style);
        cross.Add(Row(moveNorth, Spacer(), realPosition));
        return cross;
    }

    private Button StepButton(string text, Direction direction)
    {
        var button = NewButton(text, 32, StepColour, () => steps.Step(direction));
        Size(button.style);
        return button;
    }

    private static VisualElement Spacer()
    {
        var spacer = new VisualElement();
        spacer.pickingMode = PickingMode.Ignore;
        Size(spacer.style);
        return spacer;
    }

    private static VisualElement Row(params VisualElement[] cells)
    {
        var row = new VisualElement();
        row.pickingMode = PickingMode.Ignore;
        row.style.flexDirection = FlexDirection.Row;
        foreach (var cell in cells)
        {
            row.Add(cell);
        }
        return row;
    }

    private void Refresh()
    {
        if (development)
        {
            readout.text = look != null && look.UsingSensors
                ? string.Format("Heading {0:0}°\nPhone compass {1:0}°\nGyroscope + compass\n{2:0} frames/s",
                    look.HeadingDegrees, look.PhoneCompassDegrees, look.FramesPerSecond)
                : "Drag to turn (no gyroscope)";

            settingButton.text = "Setting: " + scenery.Setting + "\n(tap for the next)";

            var source = steps.UsingGps ? "Moving with GPS" : "Moving with the step buttons";
            var moved = gps.ShiftNorthMeters > 0 ? string.Format("\nMoved {0:0} m north (test)", gps.ShiftNorthMeters) : "";
            position.text = string.Format("{0:0} m east, {1:0} m north of the middle\n{2}\n{3}\n{4}{5}",
                steps.Target.East, steps.Target.North, source, gps.StatusText, speech.StatusText, moved);
        }

        // The count is a number, never a square or a place.
        var walk = explore.Walk;
        walkButton.text = walk.IsWalking
            ? string.Format("Walk mode: on ({0} of {1} new scenes)", walk.Session.AutomaticRequests, WalkSession.DefaultMaxAutomaticRequests)
            : "Walk mode: off";
        walkButton.style.backgroundColor = walk.IsWalking ? WalkOnColour : StepColour;
        Show(walkNote, explore.WalkNote);

        var session = explore.Session;
        var busy = session.State == ExploreState.Loading;
        exploreButton.text = busy ? "Exploring..." : "Explore here";
        exploreButton.style.backgroundColor = busy ? BusyColour : ExploreColour;

        card.style.display = session.State == ExploreState.Idle ? DisplayStyle.None : DisplayStyle.Flex;
        switch (session.State)
        {
            case ExploreState.Loading:
                Show(cardTitle, null);
                Show(cardText, SceneMessages.Loading(explore.SecondsWaiting));
                Show(cardMeta, null);
                break;
            case ExploreState.Ready:
                Show(cardTitle, session.Scene.Title);
                Show(cardText, session.Scene.Text);
                Show(cardMeta, session.Scene.Mood + ", " + session.Scene.Setting);
                break;
            case ExploreState.Failed:
                Show(cardTitle, null);
                Show(cardText, session.Message);
                Show(cardMeta, null);
                break;
        }
    }

    private static void Show(Label label, string text)
    {
        label.text = text ?? "";
        label.style.display = string.IsNullOrEmpty(text) ? DisplayStyle.None : DisplayStyle.Flex;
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
        button.style.marginTop = 6;
        button.style.marginBottom = 6;
        button.style.marginLeft = 6;
        button.style.marginRight = 6;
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

    private static void Size(IStyle style)
    {
        style.width = ButtonWidth;
        style.height = ButtonHeight;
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
