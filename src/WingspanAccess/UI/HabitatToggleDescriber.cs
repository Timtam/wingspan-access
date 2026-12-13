using System.Collections.Generic;
using UnityEngine;
using WingspanAccess.Game;
using WingspanAccess.Localization;

namespace WingspanAccess.UI;

/// <summary>
/// The habitat toggles of a task only show the habitat's icon, so they were read with the task's
/// instruction. Each is named by its habitat with what choosing it means: for "choose a habitat
/// with no eggs, lay 1 egg on each bird in that habitat" (Black Redstart) the eggs and the birds
/// they go on ("Wald, 2 Eier: Lasurmeise, Hausrotschwanz"); for moving a bird to another habitat,
/// on your board or a neighbour's, the birds already there.
/// </summary>
internal static class HabitatToggleDescriber
{
    public static string Describe(GameObject target)
    {
        UnityEngine.UI.Toggle toggle = target.GetComponent<UnityEngine.UI.Toggle>();
        if (toggle == null)
            return null;

        string text = LayEggs(target) ?? MoveBird(target) ?? MoveBirdToNeighbour(target);
        return text == null ? null : $"{text}, {UiText.ToggleState(toggle)}";
    }

    private static string LayEggs(GameObject target)
    {
        var decision = target.GetComponentInParent<ChooseHabitatWithNoEggsAndLayEggOnEachBird_Decision>();
        ActionType? habitat = decision == null ? null
            : HabitatOf(target, decision.ToggleForest, decision.ToggleGrassland, decision.ToggleWetland);
        if (habitat == null)
            return null;

        string name = Loc.Get("habitat." + habitat.Value);
        var birds = GameStateCache.LocalPlayer?.GetAllBirdsInHabitat(habitat.Value);
        if (birds == null || birds.Count == 0)
            return Loc.Get("game.habitat_empty", name);

        // A bird gets an egg if it has room for one.
        var names = new List<string>();
        for (int i = 0; i < birds.Count; i++)
        {
            Rules.Bird bird = birds[i];
            BirdData data = bird == null ? null : CardDescriber.DataOf(bird.ID);
            if (data != null && bird.Eggs < data.EggLimit.GetDecrypted())
                names.Add(GameReader.BirdName(bird.ID));
        }

        return names.Count == 0
            ? Loc.Get("habitat_toggle.no_room", name)
            : Loc.Count("habitat_toggle.eggs", names.Count, name, string.Join(", ", names));
    }

    private static string MoveBird(GameObject target)
    {
        var decision = target.GetComponentInParent<MoveBirdToOtherHabitat_Decision>();
        ActionType? habitat = decision == null ? null
            : HabitatOf(target, decision.ToggleForest, decision.ToggleGrassland, decision.ToggleWetland);
        return habitat == null ? null : WithBirds(habitat.Value, GameStateCache.LocalPlayer);
    }

    private static string MoveBirdToNeighbour(GameObject target)
    {
        var decision = target.GetComponentInParent<MoveBirdToOtherPlayerHabitatDrawCards_Decision>();
        ActionType? habitat = decision == null ? null
            : HabitatOf(target, decision._chooseForestToggle, decision._chooseGrasslandToggle, decision._chooseWetlandToggle);
        return habitat == null ? null : WithBirds(habitat.Value, decision._targetPlayer);
    }

    /// <summary>"Feuchtgebiet, 2 Vögel dort" on the given board.</summary>
    private static string WithBirds(ActionType habitat, Rules.Player owner)
    {
        string name = Loc.Get("habitat." + habitat);
        if (owner == null)
            return name;
        return $"{name}, {Loc.Count("game.birds_in_habitat", owner.GetAllBirdsInHabitat(habitat)?.Count ?? 0)}";
    }

    private static ActionType? HabitatOf(GameObject target, UnityEngine.UI.Toggle forest, UnityEngine.UI.Toggle grassland,
        UnityEngine.UI.Toggle wetland)
    {
        if (Is(forest, target))
            return ActionType.GainFood;
        if (Is(grassland, target))
            return ActionType.LayEggs;
        if (Is(wetland, target))
            return ActionType.DrawBirds;
        return null;
    }

    // Unity's objects compare by instance; the interop wrappers would not.
    private static bool Is(UnityEngine.UI.Toggle toggle, GameObject target) =>
        toggle != null && toggle.gameObject.GetInstanceID() == target.GetInstanceID();
}
