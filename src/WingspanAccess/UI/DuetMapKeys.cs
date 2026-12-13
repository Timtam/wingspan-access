using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using WingspanAccess.Game;
using WingspanAccess.Localization;
using WingspanAccess.Speech;
using GoalBoard = View.UI.Game.Windows.Goals.GoalAndNectarMat_Screen;

namespace WingspanAccess.UI;

/// <summary>
/// The duet map (duet mode, Asia expansion) on the goal board. Its spaces are buttons without text,
/// the game's own navigation only reaches the spaces a token can go on now, and Left and Right
/// switch between the map and the goals beside it. Here the arrow keys move over the whole map
/// instead: Left and Right along a row, Up and Down to the space nearest above or below (the
/// refresh space lies above the first row); Home and End go to the ends of the row; Tab and
/// Shift+Tab jump to the next space a token can go on, or else to your next token. Each space is
/// read with its symbols, its token and its place. While a token is placed, a space it can go on is
/// also selected in the game, so Enter chooses it (Enter again takes the choice back) and Space
/// confirms; on other spaces Enter is held back.
/// </summary>
internal static class DuetMapKeys
{
    /// <summary>The refresh space's id; the map's spaces count from 0.</summary>
    private const int RefreshSpace = -1;

    /// <summary>Frames after the board opens before the space under the cursor is read (the board animates in).</summary>
    private const int SettleFrames = 15;

    private sealed class Space
    {
        public int Id;
        public UnityEngine.UI.Selectable Control;
        public Transform Parent;
        public float X, Y;

        /// <summary>1-based; the refresh space is in row 0.</summary>
        public int Row, Column;
    }

    /// <summary>The keys <see cref="TryKey"/> handles; the keyboard bridge keeps them from the game when it does.</summary>
    public static readonly KeyCode[] Keys =
    {
        KeyCode.LeftArrow, KeyCode.RightArrow, KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.Home, KeyCode.End, KeyCode.Tab,
        KeyCode.Return, KeyCode.KeypadEnter,
    };

    /// <summary>The refresh space (if any) as row 0, then the map's rows from top to bottom.</summary>
    private static List<List<Space>> _rows = new();

    /// <summary>Row and column of each map space, for announcements away from the map.</summary>
    private static readonly Dictionary<int, (int Row, int Column)> Places = new();

    /// <summary>The space under the cursor; null before the first one is read.</summary>
    private static int? _cursor;

    /// <summary>The horizontal position Up and Down keep to, so going down and up again returns to the same space.</summary>
    private static float _columnX;

    private static int _screenId;
    private static int _announceFrame = -1;

    /// <summary>
    /// The space Enter went to the game on, whether it was chosen then and the tokens on the refresh
    /// space then: some frames later the map says what Enter did (the game toggles the choice).
    /// </summary>
    private static int _pressedSpace;
    private static bool _wasChosen;
    private static int _spareBefore;
    private static int _pressedFrame = -1;

    /// <summary>Whether the goal board shows the duet map (the goal board of a duet game).</summary>
    public static bool IsDuetBoard(GamepadScreen screen) =>
        screen != null && screen.GetIl2CppType().Name == GoalMatDescriber.ScreenType && DuetMapReader.IsDuet;

    /// <summary>Whether the arrow keys move over the duet map (not while a zone over it has them).</summary>
    public static bool TakesArrows(GamepadScreen top) => IsDuetBoard(top) && !Zones.ZoneNavigator.IsActive;

    /// <summary>When the board opens: the map, the task of placing a token, the players' tokens and the keys.</summary>
    public static string Opening(GamepadScreen screen)
    {
        if (!IsDuetBoard(screen))
            return null;

        var parts = new List<string> { Loc.Get("duet.map") };
        PlaceTokenOnDuetMap_Decision decision = Screens.Find<PlaceTokenOnDuetMap_Decision>();
        if (decision != null)
            parts.Add(Placement(decision));
        string result = decision == null ? RoundResult() : null;
        if (result != null)
            parts.Add(result);
        string standings = DuetMapReader.Standings();
        if (standings != null)
            parts.Add(standings);
        parts.Add(Loc.Get(decision != null ? "duet.hint_place" : "duet.hint_view"));
        return UiText.JoinSentences(parts);
    }

    /// <summary>"Setze 1 Duellmarker, 2 Felder wählbar".</summary>
    private static string Placement(PlaceTokenOnDuetMap_Decision decision)
    {
        var parts = new List<string>();
        int left = decision._numberOfTokens - decision.PlacedTokensCount;
        if (left > 0)
            parts.Add(Loc.Count("duet.to_place", left));
        int available = decision._availableSlots?.Count ?? 0;
        parts.Add(available == 0 ? Loc.Get("duet.none_choosable") : Loc.Count("duet.choosable_count", available));
        return string.Join(", ", parts);
    }

    /// <summary>
    /// At a round's end the board opens on its own, with no decision under it: the finished round's
    /// goal with each player's count and points ("Runde 1: Marker im Grasland: du 2, Automa 1 (4 Punkte)").
    /// </summary>
    private static string RoundResult()
    {
        if (Screens.Count() != 1)
            return null;
        Rules.GameState state = GameStateCache.State;
        int round = state == null ? 0 : Mathf.Min(state.P_RoundsCounter, 4);
        string goal = round < 1 ? null : GameReader.GoalText(round);
        string standings = goal == null ? null : GoalMatDescriber.ModelStandings(round);
        return standings == null ? null : $"{Loc.Get("game.goal", round, goal)}: {standings}";
    }

    /// <summary>Reads the space under the cursor once the board has opened.</summary>
    public static void Tick(GamepadScreen top)
    {
        if (!TakesArrows(top))
        {
            if (!IsDuetBoard(top))
                _screenId = 0;
            _pressedFrame = -1;
            return;
        }

        if (top.GetInstanceID() != _screenId)
        {
            _screenId = top.GetInstanceID();
            _announceFrame = Time.frameCount + SettleFrames;
            _pressedFrame = -1;
            return;
        }

        PlaceTokenOnDuetMap_Decision decision = Screens.Find<PlaceTokenOnDuetMap_Decision>();
        if (_pressedFrame >= 0 && Time.frameCount >= _pressedFrame)
        {
            _pressedFrame = -1;
            if (decision != null)
                SayChoice(decision, Find(_pressedSpace));
        }

        if (_announceFrame < 0 || Time.frameCount < _announceFrame)
            return;
        _announceFrame = -1;
        if (!Build(top.TryCast<GoalBoard>()))
        {
            Plugin.Logger.LogInfo("[Duet] no map spaces found");
            return;
        }

        _cursor = StartSpace(decision);
        Show(decision, interrupt: false);
    }

    /// <summary>Handles a key on the duet map; true if the game must not get it.</summary>
    public static bool TryKey(GamepadScreen top, KeyCode key)
    {
        if (!TakesArrows(top) || !Build(top.TryCast<GoalBoard>()))
            return false;

        PlaceTokenOnDuetMap_Decision decision = Screens.Find<PlaceTokenOnDuetMap_Decision>();
        if (key is KeyCode.Return or KeyCode.KeypadEnter)
            return HoldEnter(decision);

        _announceFrame = -1;
        if (Current() == null)
        {
            _cursor = StartSpace(decision);
            Show(decision);
            return true;
        }

        bool shift = UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift);
        switch (key)
        {
            case KeyCode.LeftArrow:
                Step(-1);
                break;
            case KeyCode.RightArrow:
                Step(1);
                break;
            case KeyCode.Home:
                Step(int.MinValue);
                break;
            case KeyCode.End:
                Step(int.MaxValue);
                break;
            case KeyCode.UpArrow:
                ChangeRow(-1);
                break;
            case KeyCode.DownArrow:
                ChangeRow(1);
                break;
            case KeyCode.Tab:
                if (!Jump(decision, shift ? -1 : 1))
                    return true;
                break;
            default:
                return false;
        }

        Show(decision);
        return true;
    }

    /// <summary>
    /// Enter while a token is placed: on a space it can go on, the game gets it (the cursor selected
    /// that space) and chooses the space or takes the choice back; elsewhere it is held back, or the
    /// game would choose its own selection instead.
    /// </summary>
    private static bool HoldEnter(PlaceTokenOnDuetMap_Decision decision)
    {
        Space space = Current();
        if (decision == null || space == null)
            return false;
        if (Choosable(space, decision))
        {
            Select(space);
            _pressedSpace = space.Id;
            _wasChosen = IsChosen(space, decision);
            _spareBefore = decision._spareTokensCount;
            _pressedFrame = Time.frameCount + SettleFrames;
            return false;
        }

        // With every token chosen, the other spaces stop taking one until a choice is taken back.
        bool allChosen = decision._numberOfTokens - decision.PlacedTokensCount <= 0;
        bool couldGo = space.Id == RefreshSpace || Contains(decision._availableSlots, space.Id);
        ScreenReader.SayTransient(Loc.Get(allChosen && couldGo ? "duet.all_chosen" : "duet.not_here"));
        return true;
    }

    /// <summary>Whether the token being placed goes on the space (for the refresh space: on it at least once).</summary>
    private static bool IsChosen(Space space, PlaceTokenOnDuetMap_Decision decision) =>
        space.Id == RefreshSpace ? decision._spareTokensCount > 0 : Contains(decision._chosenSlots, space.Id);

    /// <summary>
    /// What Enter did: "Reihe 2, Feld 3 gewählt. Leertaste bestätigt." or "... abgewählt. Setze 1
    /// Duellmarker." The game only places the tokens when Space confirms.
    /// </summary>
    private static void SayChoice(PlaceTokenOnDuetMap_Decision decision, Space space)
    {
        if (space == null)
            return;

        string name = space.Id == RefreshSpace ? Loc.Get("duet.refresh_space") : Loc.Get("duet.place", space.Row, space.Column);
        bool chosen = space.Id == RefreshSpace
            ? decision._spareTokensCount > _spareBefore || (decision._spareTokensCount == _spareBefore && _wasChosen)
            : Contains(decision._chosenSlots, space.Id);
        var parts = new List<string>();
        if (chosen != _wasChosen || (space.Id == RefreshSpace && decision._spareTokensCount != _spareBefore))
            parts.Add(Loc.Get(chosen ? "duet.picked" : "duet.unpicked", name));
        int left = decision._numberOfTokens - decision.PlacedTokensCount;
        parts.Add(left > 0 ? Loc.Count("duet.to_place", left) : Loc.Get("duet.confirm"));

        string text = UiText.JoinSentences(parts);
        Plugin.Logger.LogInfo($"[Duet] after Enter: {text} (chosen {chosen}, before {_wasChosen}, spare {_spareBefore} -> {decision._spareTokensCount})");
        ScreenReader.SayTransient(text);
    }

    /// <summary>The space the board is described as when a control of it is selected (F3).</summary>
    public static string Describe(GameObject target)
    {
        GamepadScreen top = Screens.Top();
        if (target == null || !IsDuetBoard(top) || !Build(top.TryCast<GoalBoard>()))
            return null;

        DuetSlot_UI view = target.GetComponentInParent<DuetSlot_UI>();
        Space space = view != null
            ? Find(view.Id)
            : AllSpaces().FirstOrDefault(each => each.Id == RefreshSpace && each.Control != null &&
                each.Control.gameObject.GetInstanceID() == target.GetInstanceID());
        return space == null ? null : Describe(space, Screens.Find<PlaceTokenOnDuetMap_Decision>());
    }

    /// <summary>"Reihe 2, Feld 3" for a map space, if the map has been laid out; else null.</summary>
    public static string PlaceOf(int id)
    {
        if (Places.Count == 0)
        {
            try
            {
                Build(Object.FindObjectOfType<GoalBoard>());
            }
            catch (System.Exception e)
            {
                Plugin.Logger.LogWarning($"Duet map layout: {e.Message}");
            }
        }

        return Places.TryGetValue(id, out var place) ? Loc.Get("duet.place", place.Row, place.Column) : null;
    }

    private static bool Build(GoalBoard board)
    {
        DuetMap_Screen map = board == null ? null : board.DuetMapScreen;
        var slots = map == null ? null : map._slots;
        if (slots == null || slots.Count == 0)
            return false;

        var spaces = new List<Space>();
        for (int i = 0; i < slots.Count; i++)
        {
            DuetSlot_UI view = slots[i];
            if (view == null)
                continue;
            Vector3 position = view.transform.position;
            spaces.Add(new Space { Id = view.Id, Control = view._button, Parent = view.transform.parent, X = position.x, Y = position.y });
        }

        // The map's row objects ("Row1" ...) from top to bottom, each from left to right.
        List<List<Space>> rows = spaces
            .GroupBy(space => space.Parent == null ? 0 : space.Parent.GetInstanceID())
            .Select(group => group.OrderBy(space => space.X).ToList())
            .OrderByDescending(row => row.Average(space => space.Y))
            .ToList();
        Places.Clear();
        for (int r = 0; r < rows.Count; r++)
        {
            for (int c = 0; c < rows[r].Count; c++)
            {
                rows[r][c].Row = r + 1;
                rows[r][c].Column = c + 1;
                Places[rows[r][c].Id] = (r + 1, c + 1);
            }
        }

        // The refresh space beside the map, where a token can go instead.
        DuetSpareTokensButton spare = map._spareTokensButton;
        UnityEngine.UI.Selectable refresh = spare == null ? null : spare._rerollTokenButton;
        if (refresh != null)
        {
            Vector3 position = refresh.transform.position;
            rows.Insert(0, new List<Space> { new Space { Id = RefreshSpace, Control = refresh, X = position.x, Y = position.y } });
        }

        _rows = rows;
        return true;
    }

    private static IEnumerable<Space> AllSpaces() => _rows.SelectMany(row => row);

    /// <summary>The map's spaces row by row, then the refresh space: the order Tab goes in.</summary>
    private static List<Space> ReadingOrder() =>
        AllSpaces().Where(space => space.Id != RefreshSpace).Concat(AllSpaces().Where(space => space.Id == RefreshSpace)).ToList();

    private static Space Find(int id) => AllSpaces().FirstOrDefault(space => space.Id == id);

    private static Space Current() => _cursor.HasValue ? Find(_cursor.Value) : null;

    private static (int Row, int Column) IndexOf(Space space)
    {
        for (int r = 0; r < _rows.Count; r++)
        {
            int c = _rows[r].IndexOf(space);
            if (c >= 0)
                return (r, c);
        }

        return (-1, -1);
    }

    /// <summary>
    /// Where the cursor starts: the space the game selected (while placing, the first one a token
    /// can go on), else the first such space, else where it was, else the map's first space.
    /// </summary>
    private static int? StartSpace(PlaceTokenOnDuetMap_Decision decision)
    {
        GameObject selected = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
        DuetSlot_UI view = selected == null ? null : selected.GetComponentInParent<DuetSlot_UI>();
        Space start = view == null ? null : Find(view.Id);
        if (start == null && decision != null)
            start = ReadingOrder().FirstOrDefault(space => Choosable(space, decision));
        if (start == null && _cursor.HasValue)
            start = Find(_cursor.Value);
        start ??= ReadingOrder().FirstOrDefault();
        if (start != null && start.Id != RefreshSpace)
            _columnX = start.X;
        return start?.Id;
    }

    /// <summary>Along the row; int.MinValue and int.MaxValue go to its ends.</summary>
    private static void Step(int step)
    {
        var (row, column) = IndexOf(Current());
        if (row < 0)
            return;
        List<Space> spaces = _rows[row];
        int target = step == int.MinValue ? 0 : step == int.MaxValue ? spaces.Count - 1 : Mathf.Clamp(column + step, 0, spaces.Count - 1);
        _cursor = spaces[target].Id;
        if (spaces[target].Id != RefreshSpace)
            _columnX = spaces[target].X;
    }

    /// <summary>To the row above or below, onto the space nearest to the column the cursor keeps to.</summary>
    private static void ChangeRow(int step)
    {
        var (row, _) = IndexOf(Current());
        if (row < 0)
            return;
        int target = Mathf.Clamp(row + step, 0, _rows.Count - 1);
        if (target == row)
            return;
        Space nearest = _rows[target].OrderBy(space => Mathf.Abs(space.X - _columnX)).First();
        _cursor = nearest.Id;
    }

    /// <summary>To the next space a token can go on (while placing one), else to your next token.</summary>
    private static bool Jump(PlaceTokenOnDuetMap_Decision decision, int step)
    {
        string local = GameStateCache.LocalPlayer?.ID;
        List<Space> order = ReadingOrder();
        List<Space> targets = decision != null
            ? order.Where(space => Choosable(space, decision)).ToList()
            : order.Where(space => space.Id != RefreshSpace && !string.IsNullOrEmpty(local) && DuetMapReader.Slot(space.Id)?.P_PlayerId == local).ToList();
        if (targets.Count == 0)
        {
            ScreenReader.SayTransient(Loc.Get(decision != null ? "duet.no_choosable" : "duet.no_tokens"));
            return false;
        }

        int index = order.IndexOf(Current());
        Space next = step > 0
            ? targets.FirstOrDefault(space => order.IndexOf(space) > index) ?? targets[0]
            : targets.LastOrDefault(space => order.IndexOf(space) < index) ?? targets[targets.Count - 1];
        _cursor = next.Id;
        if (next.Id != RefreshSpace)
            _columnX = next.X;
        return true;
    }

    private static void Show(PlaceTokenOnDuetMap_Decision decision, bool interrupt = true)
    {
        Space space = Current();
        if (space == null)
            return;
        if (Choosable(space, decision))
            Select(space);
        string text = Describe(space, decision);
        Plugin.Logger.LogInfo($"[Duet] {text}");
        ScreenReader.SayTransient(text, interrupt);
    }

    /// <summary>Selects the space in the game, so Enter acts on it.</summary>
    private static void Select(Space space)
    {
        GameObject current = EventSystem.current == null ? null : EventSystem.current.currentSelectedGameObject;
        if (current == null || current.GetInstanceID() != space.Control.gameObject.GetInstanceID())
            space.Control.Select();
    }

    /// <summary>Whether the token being placed can go on the space now.</summary>
    private static bool Choosable(Space space, PlaceTokenOnDuetMap_Decision decision)
    {
        UnityEngine.UI.Selectable control = space.Control;
        if (decision == null || control == null || !control.gameObject.activeInHierarchy || !control.interactable)
            return false;
        return space.Id == RefreshSpace || Contains(decision._availableSlots, space.Id);
    }

    private static bool Contains(Il2CppSystem.Collections.Generic.List<int> ids, int id)
    {
        for (int i = 0; ids != null && i < ids.Count; i++)
        {
            if (ids[i] == id)
                return true;
        }

        return false;
    }

    /// <summary>
    /// "Grasland, Höhlennest, Bonus Ei, wählbar, neben 1 deiner Marker, Reihe 3, Feld 4", or the
    /// refresh space with each player's tokens on it.
    /// </summary>
    private static string Describe(Space space, PlaceTokenOnDuetMap_Decision decision)
    {
        bool choosable = Choosable(space, decision);
        if (space.Id == RefreshSpace)
        {
            string refresh = Loc.Get("duet.refresh", DuetMapReader.SpareStandings());
            if (decision != null && decision._spareTokensCount > 0)
                return $"{refresh}, {Loc.Get("duet.chosen")}";
            return choosable ? $"{refresh}, {Loc.Get("duet.choosable")}" : refresh;
        }

        DuetSlot slot = DuetMapReader.Slot(space.Id);
        var parts = new List<string> { DuetMapReader.Symbols(slot) };
        string owner = DuetMapReader.Owner(slot);
        if (decision != null && Contains(decision._chosenSlots, space.Id))
            parts.Add(Loc.Get("duet.chosen"));
        else if (owner != null)
            parts.Add(owner);
        else
            parts.Add(Loc.Get(choosable ? "duet.choosable" : "duet.free"));

        // A token on a free space next to yours makes your group larger.
        int yours = owner == null ? DuetMapReader.TokensNextTo(slot, GameStateCache.LocalPlayer?.ID) : 0;
        if (yours > 0)
            parts.Add(Loc.Count("duet.next_to_yours", yours));

        // What the round goals of this game count beyond the symbols: the map's edge, pairs of spaces.
        if ((DuetMapReader.HasGoal(GoalTileName.Tokens_on_edge_of_map_41) || DuetMapReader.HasGoal(GoalTileName.Tokens_not_on_edge_of_map_40)) &&
            DuetMapReader.OnEdge(slot))
            parts.Add(Loc.Get("duet.edge"));
        if (DuetMapReader.HasGoal(GoalTileName.Tokens_on_pairs_of_matching_symbols_44))
        {
            foreach (int id in DuetMapReader.MatchingNeighbours(slot))
            {
                Space pair = Find(id);
                if (pair != null)
                    parts.Add(Loc.Get("duet.pair", Loc.Get("duet.place", pair.Row, pair.Column)));
            }
        }

        parts.Add(Loc.Get("duet.place", space.Row, space.Column));
        return string.Join(", ", parts);
    }
}
