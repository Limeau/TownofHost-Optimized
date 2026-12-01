using System.Collections.Generic;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine.Events;

public static class CrewmatePkg
{
    public static bool KnightHasKilled;
    public static PlayerControl MedicProtect;
    public static Vent BastionVent;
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
        
        var medic = new CustomRoles("Limeau.Medic", "Medic", "Protect one player from being killed at a time", "The Medic can protect any player in the game, but can only protect one player at a time. A shield only lasts for one attempted kill.", "#32a4a8", RoleTypes.Impostor, RoleCategories.CrewmateSupport);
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
        
        var bastion = new CustomRoles("Limeau.Bastion", "Bastion", "Place bombs in vents", "The Bastion can vent to place a bomb. If anyone uses that vent, they will die. Only one bomb can be placed at a time.", "#32a4a8", RoleTypes.Engineer, RoleCategories.CrewmateKilling);
        bastion.AddOnEnterVent((UnityAction<PlayerControl, Vent>)((PlayerControl venter, Vent vent) =>
        {
            if (venter.GetCustomRole() == Main.AllRoles["Bastion"])
            {
                BastionVent = vent;
            }
            else if (vent == BastionVent)
            {
                venter.MurderPlayer(venter);
                BastionVent = null;
            }
        }), allow: true);

        var deputy = new CustomRoles("Limeau.Deputy", "Deputy", "Reset kill cooldowns of evil players",
            "The Deputy can use their kill button to reset the kill cooldown of another player, 'handcuffing' them.",
            "", RoleTypes.Impostor, RoleCategories.CrewmateHindering);
        deputy.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            killer.SetKillCooldown();
            target.SetKillCooldown();
        }), allow: false, isKiller: true);
        var president = new CustomRoles("Limeau.President", "President", "End meetings immediately",
            "The President can use the command '/finish' to immediately end a meeting.",
            "", RoleTypes.Crewmate, RoleCategories.CrewmatePower);
        var allow = true;
        president.AddOnSendChat((UnityAction<PlayerControl, string>)((PlayerControl sender, string message) =>
        {
            string[] args = message.Trim().Split(' ');
            if (args.Length > 0 && args[0].ToLower() == "/finish")
            { 
                foreach (var pva in MeetingHud.Instance.playerStates)
                {
                    if (pva == null) continue;

                    if (pva.VotedForId < 253) MeetingHud.Instance.RpcClearVote(pva.PlayerId);
                }
                List<MeetingHud.VoterState> statesList = [];
                MeetingHud.Instance.RpcVotingComplete(statesList.ToArray(), null, true, false, byte.MaxValue);
                MeetingHud.Instance.RpcClose();
                allow = false;
            }
        }), allow: allow);
    }
}