using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine;
using UnityEngine.Events;
using Random = System.Random;

public static class ModifierPkg
{
    public static NumberOptionItem ReachDistance;
    public static void SetupCustomRoles()
    {
        var reach = new CustomRoles("Limeau.Reach", "Reach", "You have a longer kill distance", "The Reach's kill distance is longer than usual.", "#2ed1be", RoleTypes.Crewmate, RoleCategories.Modifier);
        ReachDistance = new NumberOptionItem("Limeau.Reach.Distance", "Kill Distance", OptionTabs.RoleSetting, 3f, 2f, 5f, 1f);
        reach.SetupAdvancedNumberOption(ReachDistance);
        reach.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            pc.SetKillDistance((int)ReachDistance.Value);
        }));
    }
}