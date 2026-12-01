using UnityEngine;
using WingspanAccess.Localization;
using WingspanAccess.Speech;

namespace WingspanAccess.Game;

/// <summary>
/// Copying the brown power of a neighbour's bird (Tui, lyrebirds): Enter chooses the bird, then Space
/// copies its power; Space without a choice offers to skip the power. The game shows the choice only by
/// lifting the card, so the mod says it ("Buchfink ausgewählt. Die Leertaste kopiert seine Fähigkeit.").
/// Birds the game does not let you copy say so in their description.
/// </summary>
internal static class CopyPowerAnnouncer
{
    private static int _decisionId;
    private static int _chosenId;
    private static int _nextCheck;

    public static void Tick(GamepadScreen top)
    {
        CopyBrownPowerFromOtherPlayerHabitat_Decision decision = top?.TryCast<CopyBrownPowerFromOtherPlayerHabitat_Decision>();
        if (decision == null)
        {
            _decisionId = 0;
            return;
        }

        if (Time.frameCount < _nextCheck)
            return;
        _nextCheck = Time.frameCount + 5;

        BirdCardView chosen = decision.chosenBirdCardView;
        int chosenId = chosen == null ? 0 : chosen.GetInstanceID();
        if (decision.GetInstanceID() != _decisionId)
        {
            // A new choice: nothing to say until the player chooses.
            _decisionId = decision.GetInstanceID();
            _chosenId = chosenId;
            var available = decision.otherPlayerBirdsAvailable;
            var names = new System.Collections.Generic.List<string>();
            for (int i = 0; available != null && i < available.Count; i++)
                names.Add(available[i]?.BirdName.ToString() ?? "?");
            Plugin.Logger.LogInfo($"[Copy] {decision.neighborPlayerType} player, Automa {decision.otherPlayerIsAutoma}, copyable: " +
                (available == null ? "unknown" : names.Count == 0 ? "none" : string.Join(", ", names)));
            return;
        }

        if (chosenId == _chosenId)
            return;
        _chosenId = chosenId;
        Plugin.Logger.LogInfo($"[Copy] chosen: {(chosen == null ? "none" : chosen.ID.ToString())}");
        // Copying clears the choice; that is no news.
        if (chosen == null && (decision.isBirdCopyingInProgress || decision.powerCopied || decision.changesCommited))
            return;
        ScreenReader.SayTransient(chosen == null
            ? Loc.Get("copy.none")
            : Loc.Get("copy.chosen", GameReader.BirdName((int)chosen.ID)));
    }

    /// <summary>Whether the card is the bird chosen to copy (null outside the copy decision).</summary>
    public static bool? IsChosen(CardView view)
    {
        CopyBrownPowerFromOtherPlayerHabitat_Decision decision = UI.Screens.Top()?.TryCast<CopyBrownPowerFromOtherPlayerHabitat_Decision>();
        if (decision == null || view == null)
            return null;
        BirdCardView chosen = decision.chosenBirdCardView;
        return chosen != null && chosen.GetInstanceID() == view.GetInstanceID();
    }

    /// <summary>
    /// Whether the game lets you copy the power of the bird on this card (null outside the copy
    /// decision or when the game does not tell).
    /// </summary>
    public static bool? CanCopy(CardView view)
    {
        CopyBrownPowerFromOtherPlayerHabitat_Decision decision = UI.Screens.Top()?.TryCast<CopyBrownPowerFromOtherPlayerHabitat_Decision>();
        BaseBirdCardView bird = view?.TryCast<BaseBirdCardView>();
        var available = decision?.otherPlayerBirdsAvailable;
        if (bird == null || available == null)
            return null;
        for (int i = 0; i < available.Count; i++)
        {
            BirdData data = available[i];
            if (data != null && (int)data.BirdName == (int)bird.ID)
                return true;
        }

        return false;
    }
}
