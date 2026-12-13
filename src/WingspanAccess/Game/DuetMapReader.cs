using System.Collections.Generic;
using UnityEngine;
using WingspanAccess.Localization;
using WingspanAccess.Speech;

namespace WingspanAccess.Game;

/// <summary>
/// The duet map of the duet mode (Asia expansion), from the rules model. Each space shows a habitat
/// and a bird trait (a nest, a food, a wingspan or a beak direction), some also a bonus (an egg, a
/// food, a card). Playing a bird puts a duet token on a free space that matches it; the largest
/// group of connected tokens scores at the end, and tokens on the refresh space can be spent later.
/// </summary>
internal static class DuetMapReader
{
    /// <summary>The map of a duet game, else null.</summary>
    public static DuetMapState Map
    {
        get
        {
            Rules.GameState state = GameStateCache.State;
            return state != null && state.IsDuet ? state.DuetMapState : null;
        }
    }

    public static bool IsDuet => Map != null;

    public static DuetSlot Slot(int id)
    {
        try
        {
            DuetMapState map = Map;
            return map == null ? null : map.GetSlotFromId(id);
        }
        catch (System.Exception e)
        {
            Plugin.Logger.LogWarning($"Duet space {id} not found: {e.Message}");
            return null;
        }
    }

    /// <summary>"Wald, Höhlennest, Bonus Ei": the habitat, the trait and the bonus a space shows.</summary>
    public static string Symbols(DuetSlot slot)
    {
        DuetSlotData data = slot?.Data;
        if (data == null)
            return Loc.Get("duet.space");

        var parts = new List<string>();
        string habitat = HabitatName(data.Habitat);
        if (habitat != null)
            parts.Add(habitat);
        string trait = Trait(data);
        if (trait != null)
            parts.Add(trait);
        string bonus = "duet.bonus." + data.BonusType;
        if (data.BonusType != DuetBonusType.None && Loc.Has(bonus))
            parts.Add(Loc.Get(bonus));
        return parts.Count == 0 ? Loc.Get("duet.space") : string.Join(", ", parts);
    }

    private static string Trait(DuetSlotData data)
    {
        string key = data.SlotType switch
        {
            DuetSlotType.Nest => "nest." + data.NestType,
            DuetSlotType.Wingspan => "duet.wingspan." + data.WingspanType,
            DuetSlotType.Beak => "beak." + data.BeakDirection,
            _ => null,
        };
        if (data.SlotType == DuetSlotType.Food)
            return Loc.Get("duet.food", GameReader.FoodTypeName(data.FoodType));
        return key != null && Loc.Has(key) ? Loc.Get(key) : null;
    }

    public static string HabitatName(Habitat habitat) => habitat switch
    {
        Habitat.Forest => Loc.Get("habitat.GainFood"),
        Habitat.Grassland => Loc.Get("habitat.LayEggs"),
        Habitat.Wetland => Loc.Get("habitat.DrawBirds"),
        _ => null,
    };

    /// <summary>"dein Marker", "Marker von Automa"; null for a free space.</summary>
    public static string Owner(DuetSlot slot)
    {
        string owner = slot?.P_PlayerId;
        if (string.IsNullOrEmpty(owner))
            return null;
        Rules.Player local = GameStateCache.LocalPlayer;
        if (local != null && local.ID == owner)
            return Loc.Get("duet.yours");
        Rules.Player player = GameStateCache.State?.GetPlayer(owner);
        return Loc.Get("duet.theirs", player == null ? owner : GameReader.PlayerName(player));
    }

    /// <summary>The ids of the spaces with the player's tokens.</summary>
    public static List<int> SpacesOf(string playerId)
    {
        var ids = new List<int>();
        var slots = Map?.Slots;
        for (int i = 0; slots != null && !string.IsNullOrEmpty(playerId) && i < slots.Length; i++)
        {
            DuetSlot slot = slots[i];
            if (slot != null && slot.P_PlayerId == playerId)
                ids.Add(slot.Id);
        }

        return ids;
    }

    /// <summary>The player's tokens on the refresh space.</summary>
    public static int Spare(string playerId)
    {
        try
        {
            RerollSlot spare = string.IsNullOrEmpty(playerId) ? null : Map?.GetRerollSlotForPlayer(playerId);
            return spare == null ? 0 : spare.P_TokensCounter;
        }
        catch (System.Exception e)
        {
            Plugin.Logger.LogWarning($"Duet refresh space of {playerId}: {e.Message}");
            return 0;
        }
    }

    /// <summary>The player's tokens on the spaces next to a space.</summary>
    public static int TokensNextTo(DuetSlot slot, string playerId)
    {
        var neighbours = slot?.Neighbours;
        int count = 0;
        for (int i = 0; neighbours != null && i < neighbours.Count; i++)
        {
            DuetSlot neighbour = Slot(neighbours[i]);
            if (neighbour != null && !string.IsNullOrEmpty(playerId) && neighbour.P_PlayerId == playerId)
                count++;
        }

        return count;
    }

    /// <summary>Whether one of the game's round goals is this tile.</summary>
    public static bool HasGoal(GoalTileName name)
    {
        try
        {
            Rules.GoalBoardState board = GameStateCache.State?.GoalBoardState;
            for (int i = 0; board != null && i < 4; i++)
            {
                Rules.Goal goal = board.GetGoalForRound(i);
                if (goal != null && !goal.IsEmpty && goal.GoalName == name)
                    return true;
            }
        }
        catch (System.Exception e)
        {
            Plugin.Logger.LogWarning($"Duet goals: {e.Message}");
        }

        return false;
    }

    /// <summary>
    /// Whether a space lies on the map's edge: it has fewer neighbours than the spaces inside (the
    /// edge goals count by the number of neighbours, see Tokens_on_edge_of_map_41.MaxNeighbourCount).
    /// </summary>
    public static bool OnEdge(DuetSlot slot)
    {
        var slots = Map?.Slots;
        int most = 0;
        for (int i = 0; slots != null && i < slots.Length; i++)
        {
            int count = slots[i]?.Neighbours?.Count ?? 0;
            if (count > most)
                most = count;
        }

        var neighbours = slot?.Neighbours;
        return neighbours != null && neighbours.Count < most;
    }

    /// <summary>The neighbouring spaces with the same symbols as this one (a pair for the pairs goal).</summary>
    public static List<int> MatchingNeighbours(DuetSlot slot)
    {
        var ids = new List<int>();
        var neighbours = slot?.Neighbours;
        try
        {
            for (int i = 0; neighbours != null && i < neighbours.Count; i++)
            {
                DuetSlot neighbour = Slot(neighbours[i]);
                if (neighbour != null && GoalTiles.Tokens_on_pairs_of_matching_symbols_44.CheckIfSlotsMatch(slot, neighbour))
                    ids.Add(neighbour.Id);
            }
        }
        catch (System.Exception e)
        {
            Plugin.Logger.LogWarning($"Duet pairs of {slot?.Id}: {e.Message}");
        }

        return ids;
    }

    /// <summary>The size of the player's largest group of connected tokens.</summary>
    public static int LargestGroup(string playerId)
    {
        var own = new HashSet<int>(SpacesOf(playerId));
        var seen = new HashSet<int>();
        int largest = 0;
        foreach (int start in own)
        {
            if (!seen.Add(start))
                continue;
            int size = 0;
            var open = new Stack<int>();
            open.Push(start);
            while (open.Count > 0)
            {
                int id = open.Pop();
                size++;
                var neighbours = Slot(id)?.Neighbours;
                for (int i = 0; neighbours != null && i < neighbours.Count; i++)
                {
                    int next = neighbours[i];
                    if (own.Contains(next) && seen.Add(next))
                        open.Push(next);
                }
            }

            largest = Mathf.Max(largest, size);
        }

        return largest;
    }

    /// <summary>"Du: 3 Marker, größte Gruppe 2, 1 auf dem Auffrischen-Feld. Automa: 4 Marker, größte Gruppe 3."</summary>
    public static string Standings()
    {
        var players = GameStateCache.State?.Players;
        if (Map == null || players == null)
            return null;

        var lines = new List<string>();
        for (int i = 0; i < players.Count; i++)
        {
            Rules.Player player = players[i];
            if (player == null || string.IsNullOrEmpty(player.ID))
                continue;
            var parts = new List<string> { Loc.Count("duet.tokens", SpacesOf(player.ID).Count) };
            int group = LargestGroup(player.ID);
            if (group > 0)
                parts.Add(Loc.Get("duet.group", group));
            int spare = Spare(player.ID);
            if (spare > 0)
                parts.Add(Loc.Get("duet.spare", spare));
            string line = Loc.Get("duet.player", player.IsLocalPlayer() ? Loc.Get("duet.you") : GameReader.PlayerName(player), string.Join(", ", parts));
            if (player.IsLocalPlayer())
                lines.Insert(0, line);
            else
                lines.Add(line);
        }

        return lines.Count == 0 ? null : UI.UiText.JoinSentences(lines);
    }

    /// <summary>"du 1, Automa 0": each player's tokens on the refresh space.</summary>
    public static string SpareStandings()
    {
        var players = GameStateCache.State?.Players;
        var entries = new List<string>();
        for (int i = 0; players != null && i < players.Count; i++)
        {
            Rules.Player player = players[i];
            if (player == null || string.IsNullOrEmpty(player.ID))
                continue;
            string entry = $"{(player.IsLocalPlayer() ? Loc.Get("goalmat.you") : GameReader.PlayerName(player))} {Spare(player.ID)}";
            if (player.IsLocalPlayer())
                entries.Insert(0, entry);
            else
                entries.Add(entry);
        }

        return string.Join(", ", entries);
    }

    /// <summary>A space with its place on the map where it is known: "Wald, Samen, Bonus Ei, Reihe 2, Feld 3".</summary>
    public static string SpaceText(int id)
    {
        string text = Symbols(Slot(id));
        string place = UI.DuetMapKeys.PlaceOf(id);
        return place == null ? text : $"{text}, {place}";
    }

    private static HashSet<int> _own;
    private static int _ownSpare;
    private static int _nextCheck;

    /// <summary>A new game: the tokens seen next are where it starts.</summary>
    public static void Reset() => _own = null;

    /// <summary>
    /// Says where your own duet token went once the game has placed it (on a space of the map or on
    /// the refresh space), with the bonus the space gives.
    /// </summary>
    public static void Tick()
    {
        if (Time.frameCount < _nextCheck)
            return;
        _nextCheck = Time.frameCount + 15;

        Rules.Player local = GameStateCache.LocalPlayer;
        if (Map == null || local == null || string.IsNullOrEmpty(local.ID))
        {
            _own = null;
            return;
        }

        // While the spaces are chosen the model already shows the tokens and drops them again when a
        // choice is taken back; they are placed when Space confirms and the map closes.
        if (UI.Screens.Find<PlaceTokenOnDuetMap_Decision>() != null &&
            UI.Screens.Find<View.UI.Game.Windows.Goals.GoalAndNectarMat_Screen>() != null)
            return;

        try
        {
            var now = new HashSet<int>(SpacesOf(local.ID));
            int spare = Spare(local.ID);
            if (_own != null)
            {
                var added = new List<string>();
                foreach (int id in now)
                {
                    if (!_own.Contains(id))
                        added.Add(SpaceText(id));
                }

                // More at once is a loaded game, not a move.
                if (added.Count is > 0 and <= 3)
                    ScreenReader.Say(Loc.Get("duet.placed", string.Join("; ", added)), interrupt: false);
                if (spare > _ownSpare && spare - _ownSpare <= 3)
                    ScreenReader.Say(Loc.Count("duet.placed_spare", spare - _ownSpare), interrupt: false);
            }

            _own = now;
            _ownSpare = spare;
        }
        catch (System.Exception e)
        {
            Plugin.Logger.LogWarning($"Duet tokens: {e.Message}");
            _own = null;
        }
    }
}
