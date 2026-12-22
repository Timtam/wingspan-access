using HarmonyLib;
using WingspanAccess.Input;
using WingspanAccess.UI;

namespace WingspanAccess.Patches;

/// <summary>
/// The game selects the hand card under the mouse pointer in every frame, even while the pointer
/// rests and a gamepad is in use. With the pointer lying over the hand, that card took the selection
/// from the die, bird or button the player had chosen, and Enter never got there. The hand therefore
/// follows the pointer only while the mouse is really used (see <see cref="MouseUse"/>).
/// </summary>
[HarmonyPatch(typeof(PlayerHandDragSelection), nameof(PlayerHandDragSelection.Update))]
internal static class HandHoverPatch
{
    /// <summary>Frames between two looks at the pointer, until it was found over the hand once.</summary>
    private const int PointerCheckFrames = 30;

    private static bool _pointerLogged;

    private static bool Prefix(PlayerHandDragSelection __instance)
    {
        if (MouseUse.IsInUse)
            return true;

        // The pointer was on the hand when the keyboard took over: let go of its card once, as the game
        // does when the pointer leaves the hand. In an open hand the keyboard goes on from the card.
        PlayerHandUI hand = __instance.PlayerHandUI;
        if (__instance._isWithinCardPositions && hand != null)
        {
            if (hand.IsInCardPreview)
            {
                __instance._isWithinCardPositions = false;
            }
            else
            {
                __instance.Deselect();
                FocusAnnouncer.ReleaseSelectionIn(hand.transform);
            }
        }

        LogPointer(__instance, hand);
        return false;
    }

    /// <summary>Notes once per game start that the pointer lies over the hand, for problem reports.</summary>
    private static void LogPointer(PlayerHandDragSelection selection, PlayerHandUI hand)
    {
        if (_pointerLogged || hand == null || selection.Camera == null || UnityEngine.Time.frameCount % PointerCheckFrames != 0)
            return;
        if (!hand.IsWithinCardPositions(UnityEngine.Input.mousePosition, selection.Camera))
            return;

        _pointerLogged = true;
        Plugin.Logger.LogInfo("[Hand] the mouse pointer rests over the hand and is ignored until the mouse is used");
    }
}
