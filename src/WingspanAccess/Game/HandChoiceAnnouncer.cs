using System.Collections.Generic;
using UnityEngine;
using WingspanAccess.Localization;
using WingspanAccess.Speech;

namespace WingspanAccess.Game;

/// <summary>
/// Choosing cards from the hand for a task: discarding (at the end of a turn, the forest's trade),
/// tucking cards under a bird, or under the birds of a flock. The game moves a chosen card out of the
/// hand into a row above it and shows how many are left only as icons. This says how many cards to
/// choose, which card was chosen or put back, and when Space confirms
/// ("Braunwürger gewählt. Alle Karten gewählt, Leertaste bestätigt.").
/// </summary>
internal static class HandChoiceAnnouncer
{
    /// <summary>How long a card taken out of the choice may take to show up in the hand again.</summary>
    private const int ReturnFrames = 60;

    private static int _decisionId;
    private static List<int> _chosen = new();
    private static int _nextCheck;

    /// <summary>When to say how many cards to choose (-1: said already).</summary>
    private static int _startFrame = -1;

    /// <summary>Cards taken out of the choice: said once they are back in the hand, not when they were discarded.</summary>
    private static readonly List<(int Bird, int Until)> PendingReturns = new();

    private sealed class Choice
    {
        public Decision Decision;

        /// <summary>The bird ids of the chosen cards.</summary>
        public List<int> Birds = new();

        /// <summary>The card views of the chosen cards, where the decision keeps them.</summary>
        public List<int> Views = new();

        /// <summary>How many cards to choose; the most for <see cref="UpTo"/>.</summary>
        public int Amount;

        /// <summary>Fewer cards are allowed, too (tucking "up to" some cards).</summary>
        public bool UpTo;
    }

    public static void Tick(GamepadScreen top)
    {
        Choice choice = Read(top);
        if (choice == null)
        {
            _decisionId = 0;
            PendingReturns.Clear();
            return;
        }

        if (Time.frameCount < _nextCheck)
            return;
        _nextCheck = Time.frameCount + 5;

        if (choice.Decision.GetInstanceID() != _decisionId)
        {
            _decisionId = choice.Decision.GetInstanceID();
            _chosen = choice.Birds;
            PendingReturns.Clear();
            Plugin.Logger.LogInfo($"[HandChoice] {choice.Decision.GetIl2CppType().Name}: {choice.Birds.Count} of {(choice.UpTo ? "up to " : string.Empty)}{choice.Amount} chosen");
            // After the decision's own texts ("Karten ablegen. Übrige Karten:", 10 frames after it opens),
            // so the count follows the label of the icons that show it.
            _startFrame = choice.Amount > 0 ? Time.frameCount + 15 : -1;
            return;
        }

        if (_startFrame >= 0 && Time.frameCount >= _startFrame)
        {
            _startFrame = -1;
            ScreenReader.Say(choice.UpTo && choice.Birds.Count == 0 ? Loc.Count("hand_choice.up_to", choice.Amount) : Status(choice), interrupt: false);
        }

        List<int> added = Without(choice.Birds, _chosen);
        List<int> removed = Without(_chosen, choice.Birds);
        _chosen = choice.Birds;
        int frame = Time.frameCount;
        foreach (int bird in removed)
            PendingReturns.Add((bird, frame + ReturnFrames));

        var returned = new List<string>();
        List<int> inHand = HandBirds();
        for (int i = PendingReturns.Count - 1; i >= 0; i--)
        {
            (int bird, int until) = PendingReturns[i];
            if (inHand.Contains(bird))
            {
                returned.Insert(0, GameReader.BirdName(bird));
                PendingReturns.RemoveAt(i);
            }
            else if (frame > until)
            {
                PendingReturns.RemoveAt(i);
            }
        }

        if (added.Count == 0 && returned.Count == 0)
            return;

        // A choice made before the count was said says what is left itself.
        _startFrame = -1;
        var parts = new List<string>();
        if (returned.Count > 0)
            parts.Add(Loc.Get("hand_choice.returned", string.Join(", ", returned)));
        if (added.Count > 0)
            parts.Add(Loc.Get("hand_choice.chosen", string.Join(", ", added.ConvertAll(GameReader.BirdName))));
        parts.Add(Status(choice));
        Plugin.Logger.LogInfo($"[HandChoice] chosen {string.Join(", ", added)}, back {string.Join(", ", returned)}; now {choice.Birds.Count} of {choice.Amount}");
        ScreenReader.Say(UI.UiText.JoinSentences(parts));
    }

    /// <summary>Whether the card is one chosen for the current task (null outside such a task).</summary>
    public static bool? IsChosen(CardView view)
    {
        Choice choice = Read(UI.Screens.Top());
        if (choice == null || view == null)
            return null;
        return choice.Views.Contains(view.GetInstanceID());
    }

    /// <summary>The names of the chosen cards ("Braunwürger, Emu"), or null outside such a task or with none.</summary>
    public static string ChosenNames()
    {
        Choice choice = Read(UI.Screens.Top());
        return choice == null || choice.Birds.Count == 0 ? null : string.Join(", ", choice.Birds.ConvertAll(GameReader.BirdName));
    }

    /// <summary>What is left to choose, or that Space confirms.</summary>
    private static string Status(Choice choice)
    {
        int count = choice.Birds.Count;
        if (choice.UpTo)
            return count == 0 ? Loc.Get("draw.none_chosen") : Loc.Get("hand_choice.count", count, choice.Amount);
        int left = choice.Amount - count;
        return left > 0 ? Loc.Count("hand_choice.left", left) : Loc.Get("draw.confirm");
    }

    private static Choice Read(GamepadScreen top)
    {
        if (top == null)
            return null;

        var select = top.TryCast<View.UI.Game.Decisions.Base.BaseSelectBird_Decision>();
        if (select != null)
        {
            var choice = new Choice { Decision = select, Amount = select._amountToChoose };
            Add(choice, select._cardsSelected);
            return choice;
        }

        TuckCardsFromHand_Decision tuck = top.TryCast<TuckCardsFromHand_Decision>();
        if (tuck != null)
        {
            // Counted as exact: whether fewer are allowed (_showCanStillTuckCardsWarning) is only in
            // newer game versions than the CI's reference assemblies; Space then warns the player.
            var choice = new Choice { Decision = tuck, Amount = tuck.amountToChoose };
            Add(choice, tuck.cardsDiscarded);
            var ids = tuck.cardsFromHandToTuck;
            for (int i = 0; choice.Birds.Count == 0 && ids != null && i < ids.Count; i++)
                choice.Birds.Add(ids[i].GetDecrypted());
            return choice;
        }

        // A flock: first the cards to tuck, then the birds to tuck them under.
        BaseTuckCardsBehindBirds_Decision behind = top.TryCast<BaseTuckCardsBehindBirds_Decision>();
        if (behind != null && behind.state == TuckCardsBehindBirdsDecision_State.ChooseCardsToTuck)
        {
            ChooseCardsToTuck_Panel panel = behind.ChooseCardsToTuckPanel;
            var choice = new Choice
            {
                Decision = behind,
                Amount = panel != null && panel.maxNumberOfCards > 0 ? panel.maxNumberOfCards : behind.amountToChoose,
                UpTo = true,
            };
            Add(choice, panel?.discardedBirdCardViews ?? behind.cardsDiscarded);
            return choice;
        }

        return null;
    }

    private static void Add(Choice choice, Il2CppSystem.Collections.Generic.List<BirdCardView> cards)
    {
        for (int i = 0; cards != null && i < cards.Count; i++)
        {
            BirdCardView card = cards[i];
            if (card == null)
                continue;
            choice.Birds.Add((int)card.ID);
            choice.Views.Add(card.GetInstanceID());
        }
    }

    /// <summary>The birds in the hand on screen.</summary>
    private static List<int> HandBirds()
    {
        var birds = new List<int>();
        var cards = UI.HandAnnouncer.LocalHand()?.cards;
        for (int i = 0; cards != null && i < cards.Count; i++)
        {
            BaseBirdCardView bird = cards[i]?.TryCast<BaseBirdCardView>();
            if (bird != null)
                birds.Add((int)bird.ID);
        }

        return birds;
    }

    /// <summary>The items of <paramref name="list"/> not in <paramref name="other"/>, counting repeats.</summary>
    private static List<int> Without(List<int> list, List<int> other)
    {
        var rest = new List<int>(other);
        var result = new List<int>();
        foreach (int item in list)
        {
            if (!rest.Remove(item))
                result.Add(item);
        }

        return result;
    }
}
