using System.Collections.Generic;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine.Events;

public static class CrewmatePkg
{
    public static bool KnightHasKilled;
    public static PlayerControl MedicProtect;
    public static void SetupCustomRoles()
    {        
        var guardian = new CustomRoles("Limeau.Guardian", "Guardian", "Protect yourself by doing your tasks", "The Guardian cannot be murdered when their tasks are completed.", "#16c421", RoleTypes.Crewmate, RoleCategories.CrewmatePower);
        guardian.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            if (!target.AllTasksCompleted())
            {
                killer.MurderPlayer(target);
            }
            killer.ResetKillCooldown();
        }), isTarget: true, allow: false);
        
        var knight = new CustomRoles("Limeau.Knight", "Knight", "You can kill, but only once", "The Knight can kill any player in the game, but they can only kill one time.", "#84918e", RoleTypes.Impostor, RoleCategories.CrewmateKilling);
        knight.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            if (!KnightHasKilled)
            {
                killer.MurderPlayer(target);
                KnightHasKilled = true;
            }
        }), isKiller: true, allow: false);
        
        var medic = new CustomRoles("Limeau.Medic", "Medic", "You can protect one player from being killed at a time", "The Medic can protect any player in the game, but can only protect one player at a time. A shield only lasts for one attempted kill.", "#32a4a8", RoleTypes.Impostor, RoleCategories.CrewmateSupport);
        medic.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            if (MedicProtect == null) MedicProtect = target;
            killer.ResetKillCooldown();
        }), isKiller: true, allow: false);
        medic.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            if (MedicProtect == target) MedicProtect = null;
            else killer.MurderPlayer(target);
            killer.ResetKillCooldown();
        }), allow: false);
    }
}