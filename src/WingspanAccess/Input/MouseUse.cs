using System;
using System.Linq;
using UnityEngine;

namespace WingspanAccess.Input;

/// <summary>
/// Whether the player is using the mouse: after the last key press it was moved, clicked or its wheel
/// turned. The game's own answer (<c>LastControllerIsMouseOrKeyboard</c>) does not do for this. Only
/// clicks and the wheel make it "mouse", and the keys the mod handles itself (the zones) do not end
/// it, so after a turn of the wheel a resting mouse counts as the one in use.
/// </summary>
internal static class MouseUse
{
    /// <summary>The pointer has to move this many pixels ...</summary>
    private const float MinimumMove = 10f;

    /// <summary>... within this time, so that a bump against the desk or a slow drift does not count.</summary>
    private const float MoveSeconds = 1f;

    /// <summary>Unity knows the mouse buttons 0 to 6.</summary>
    private const int ButtonCount = 7;

    /// <summary>All keys of the keyboard. <c>Input.anyKeyDown</c> is no use: in this game it is true in every frame.</summary>
    private static readonly KeyCode[] KeyboardKeys = Enum.GetValues(typeof(KeyCode)).Cast<KeyCode>()
        .Where(key => key > KeyCode.None && key < KeyCode.Mouse0).Distinct().ToArray();

    private static Vector3 _movedFrom;
    private static float _movedFromTime = float.NegativeInfinity;

    public static bool IsInUse { get; private set; }

    public static void Tick()
    {
        if (ButtonDown())
        {
            // Also while a card is dragged, whatever keys are pressed meanwhile.
            IsInUse = true;
        }
        else if (!IsInUse)
        {
            IsInUse = UnityEngine.Input.mouseScrollDelta != Vector2.zero || Moved();
        }
        else if (KeyboardKeys.Any(UnityEngine.Input.GetKeyDown))
        {
            IsInUse = false;
            _movedFromTime = float.NegativeInfinity;
        }
    }

    private static bool Moved()
    {
        Vector3 pointer = UnityEngine.Input.mousePosition;
        float now = Time.unscaledTime;
        if (now - _movedFromTime > MoveSeconds)
        {
            _movedFrom = pointer;
            _movedFromTime = now;
        }

        return Vector3.Distance(pointer, _movedFrom) > MinimumMove;
    }

    private static bool ButtonDown()
    {
        for (int button = 0; button < ButtonCount; button++)
        {
            if (UnityEngine.Input.GetMouseButton(button) || UnityEngine.Input.GetMouseButtonDown(button))
                return true;
        }

        return false;
    }
}
