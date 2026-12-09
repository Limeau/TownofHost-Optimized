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
        
        var disregarded = new CustomRoles("Limeau.Disregarded", "Disregarded", "You cannot be reported", "The Disregarded's body cannot be reported.", "#d1542e", RoleTypes.Crewmate, RoleCategories.Modifier);
        disregarded.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            ReportDeadBodyPatch.UnreportableBodies.Add(pc.PlayerId);
        }));
        disregarded.AddOnAfterMeeting((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            ReportDeadBodyPatch.UnreportableBodies.Add(pc.PlayerId);
        }));
        
        var fragile = new CustomRoles("Limeau.Fragile", "Fragile", "When anyone uses an action against you, you will die.", "When any action is used against the Fragile, they will die.", "#999c9e", RoleTypes.Crewmate, RoleCategories.Modifier);
        fragile.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            killer.MurderPlayer(target);
            Main.RealKillers[target.PlayerId] = killer.PlayerId;
        }), allow: false);
    }
}