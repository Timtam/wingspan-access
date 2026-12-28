using System.Collections.Generic;
using UnityEngine;
using WingspanAccess.Input;
using WingspanAccess.Localization;
using WingspanAccess.Speech;

namespace WingspanAccess.UI;

/// <summary>
/// Mod hotkeys that only read information: F1 lists the keys, F2 reads the whole top screen,
/// F11 announces the mod status, F12 writes the screen's texts to the log.
/// </summary>
internal static class ScreenReaderCommands
{
    public static void Tick()
    {
        if (!TextFieldHasFocus())
        {
            Zones.ZoneNavigator.Tick();
            MessageHistory.Tick();
            Game.UndoKey.Tick(Screens.Top());
            Game.BirdSounds.Tick();
            BirdInfoKeys.Tick();
            ConfirmPopupKeys.Tick(Screens.Top());
        }

        Game.OnlineInviteAnnouncer.Tick();
        Game.SpeechBubbleAnnouncer.Tick();
        Game.OnlineNotificationAnnouncer.Tick();

        if (Keys.Pressed(KeyCode.F1))
            ScreenReader.SayTransient(Loc.Get("help.keys"));
        if (Keys.Pressed(KeyCode.F2))
            ReadScreen();
        if (Keys.Pressed(KeyCode.F3))
            ReadTooltip();
        if (Keys.Pressed(KeyCode.F11))
        {
            bool control = UnityEngine.Input.GetKey(KeyCode.LeftControl) || UnityEngine.Input.GetKey(KeyCode.RightControl);
            if (control)
                Diagnostics.GamepadExperiment.Run();
            else
                AnnounceStatus();
        }
        if (Keys.Pressed(KeyCode.F12))
        {
            bool control = Modifier(KeyCode.LeftControl) || Modifier(KeyCode.RightControl);
            bool shift = Modifier(KeyCode.LeftShift) || Modifier(KeyCode.RightShift);
            if (control && shift)
                ScreenReader.SayTransient(Loc.Get("debug.terms", Diagnostics.UiDump.DumpAllTerms()));
            else if (control)
                Diagnostics.UiDump.DumpSpriteNames();
            else if (shift)
                ScreenReader.SayTransient(Loc.Get("debug.dumped", Diagnostics.UiDump.DumpAllVisibleTexts()));
            else
                DumpTopScreen();
        }
    }

    private static void ReadScreen()
    {
        GamepadScreen top = Screens.Top();
        if (top == null)
        {
            ScreenReader.SayTransient(Loc.Get("debug.no_screen"));
            return;
        }

        // The duet map's texts are icons and counters; its summary says what they show.
        string duet = DuetMapKeys.Opening(top);
        if (duet != null)
        {
            ScreenReader.SayTransient(duet);
            return;
        }

        var parts = new List<string> { UiText.ScreenName(top) };
        string board = GoalMatDescriber.Describe(top) ?? GameEndDescriber.Describe(top);
        if (board != null)
            parts.Add(board);
        if (top.TryCast<Decision>() != null)
        {
            foreach (string instruction in DecisionAnnouncer.InstructionTexts(top))
            {
                if (!parts.Contains(instruction))
                    parts.Add(instruction);
            }
        }
        foreach (string text in Screens.PlainTexts(top.gameObject))
        {
            if (!parts.Contains(text))
                parts.Add(text);
        }

        ScreenReader.SayTransient(UiText.JoinSentences(parts));
    }

    /// <summary>Number keys read the game state: 1-3 habitats, 4 birdfeeder, 5 tray, 6 supply, 7 hand, 8 round, 9 opponents.</summary>

    private static bool TextFieldHasFocus()
    {
        UnityEngine.EventSystems.EventSystem eventSystem = UnityEngine.EventSystems.EventSystem.current;
        GameObject selected = eventSystem == null ? null : eventSystem.currentSelectedGameObject;
        TMPro.TMP_InputField field = selected == null ? null : selected.GetComponent<TMPro.TMP_InputField>();
        return field != null && field.isFocused;
    }

    private static void ReadTooltip()
    {
        if (Zones.ZoneNavigator.NothingChosen)
        {
            ScreenReader.SayTransient(Loc.Get("zone.choose_first"));
            return;
        }

        string description = Description();
        bool found = !string.IsNullOrWhiteSpace(description);
        ScreenReader.SayTransient(found ? description : Loc.Get("tooltip.none"));
        if (found)
            Game.TutorialAnnouncer.DescriptionRead();
    }

    /// <summary>
    /// The game's description of what the player is on: a round goal in zone 0 or on the goal board
    /// (the game's selection knows neither), else the control the game has selected. Null if there is
    /// none, or if a zone's cursor is on something the game has not selected.
    /// </summary>
    private static string Description()
    {
        string goal = Zones.ZoneNavigator.CurrentExplanation;
        if (goal != null)
            return goal;
        if (Zones.ZoneNavigator.IsActive && !Zones.ZoneNavigator.ItemIsSelected)
            return null;
        GamepadScreen top = Screens.Top();
        if (GoalMatDescriber.IsBoard(top) && !Zones.ZoneNavigator.IsActive)
            return GoalMatDescriber.Explanation(top);

        // During a game a button of the closed menu can still be selected; nobody sees that one.
        UnityEngine.EventSystems.EventSystem eventSystem = UnityEngine.EventSystems.EventSystem.current;
        GameObject selected = eventSystem == null ? null : eventSystem.currentSelectedGameObject;
        if (selected == null || !selected.activeInHierarchy || FocusAnnouncer.InClosedScreen(selected))
            return null;
        List<string> texts = Tooltips.TextsFor(selected);
        return texts.Count > 0 ? UiText.JoinSentences(texts) : null;
    }

    private static void AnnounceStatus()
    {
        GamepadScreen top = Screens.Top();
        string screen = top == null ? "-" : UiText.ScreenName(top);
        string mode = Loc.Get(VirtualGamepad.IsActive ? "status.gamepad" : "status.keyboard");
        ScreenReader.SayTransient(Loc.Get("status", ScreenReader.BackendName, Loc.Language, screen, mode));
    }

    private static void DumpTopScreen()
    {
        GamepadScreen top = Screens.Top();
        if (top == null)
        {
            ScreenReader.SayTransient(Loc.Get("debug.no_screen"));
            return;
        }

        Plugin.Logger.LogInfo($"[Dump] ---- {top.GetIl2CppType().FullName} ({UiText.PathOf(top.gameObject)})");
        int count = 0;
        foreach (TMPro.TMP_Text text in top.gameObject.GetComponentsInChildren<TMPro.TMP_Text>(false))
        {
            string clean = UiText.Clean(text.text);
            if (clean.Length == 0)
                continue;
            Plugin.Logger.LogInfo($"[Dump] {UiText.PathOf(text.gameObject)} => {clean}");
            count++;
        }

        foreach (UnityEngine.UI.Selectable selectable in top.gameObject.GetComponentsInChildren<UnityEngine.UI.Selectable>(false))
        {
            Plugin.Logger.LogInfo(
                $"[Dump] selectable {UiText.PathOf(selectable.gameObject)} type={selectable.GetIl2CppType().Name} " +
                $"interactable={selectable.interactable} => {UiText.Describe(selectable.gameObject)} [{UiText.ControlInternals(selectable.gameObject)}]");
        }

        // In the game, decisions are drawn by the shared HUD, so the visible texts of the whole canvas matter.
        Canvas canvas = top.GetComponentInParent<Canvas>();
        if (canvas != null && canvas.rootCanvas != null)
            count += Diagnostics.UiDump.DumpVisibleTexts(canvas.rootCanvas.gameObject);

        ScreenReader.SayTransient(Loc.Get("debug.dumped", count));
    }

    /// <summary>A modifier held, or pressed and released within the frame (fast or synthetic input).</summary>
    private static bool Modifier(KeyCode key) =>
        UnityEngine.Input.GetKey(key) || UnityEngine.Input.GetKeyDown(key) || UnityEngine.Input.GetKeyUp(key);
}
