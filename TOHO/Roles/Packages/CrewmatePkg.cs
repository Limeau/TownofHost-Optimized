using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using TOHO;
using UnityEngine.Events;

public static class CrewmatePkg
{
    public static bool KnightHasKilled;
    public static bool SnitchActive;
    public static PlayerControl MedicProtect;
    public static PlayerControl BastionPlayer;
    public static Vent BastionVent;
    public static NumberOptionItem MayorVotes;
    public static NumberOptionItem AvengerDelay;
    public static void SetupCustomRoles()
    {        
        var guardian = new CustomRoles("Limeau.Guardian", "Guardian", "Protect yourself by doing your tasks", "The Guardian cannot be murdered when their tasks are completed.", "#16c421", RoleTypes.Crewmate, RoleCategories.CrewmatePower);
        guardian.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            if (!target.AllTasksCompleted())
            {
                killer.MurderPlayer(target);
                Main.RealKillers[target.PlayerId] = killer.PlayerId;
            }
            killer.ResetKillCooldown();
        }), isTarget: true, allow: false);
        
        var knight = new CustomRoles("Limeau.Knight", "Knight", "You can kill, but only once", "The Knight can kill any player in the game, but they can only kill one time.", "#84918e", RoleTypes.Impostor, RoleCategories.CrewmateKilling);
        knight.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            if (!KnightHasKilled)
            {
                killer.MurderPlayer(target);
                Main.RealKillers[target.PlayerId] = killer.PlayerId;
                KnightHasKilled = true;
            }
        }), isKiller: true, allow: false);
        knight.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            KnightHasKilled = false;
        }));
        
        var medic = new CustomRoles("Limeau.Medic", "Medic", "Protect one player from being killed at a time", "The Medic can protect any player in the game, but can only protect one player at a time. A shield only lasts for one attempted kill.", "#32a4a8", RoleTypes.Impostor, RoleCategories.CrewmateSupport);
        medic.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            if (MedicProtect == null) MedicProtect = target;
            killer.ResetKillCooldown();
        }), isKiller: true, allow: false);
        medic.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            if (MedicProtect == target) MedicProtect = null;
            else
            {
                killer.MurderPlayer(target);
                Main.RealKillers[target.PlayerId] = killer.PlayerId;
            }
            killer.ResetKillCooldown();
        }), allow: false);
        
        var bastion = new CustomRoles("Limeau.Bastion", "Bastion", "Place bombs in vents", "The Bastion can vent to place a bomb. If anyone uses that vent, they will die. Only one bomb can be placed at a time.", "#32a4a8", RoleTypes.Engineer, RoleCategories.CrewmateKilling);
        bastion.AddOnEnterVent((UnityAction<PlayerControl, Vent>)((PlayerControl venter, Vent vent) =>
        {
            if (venter.GetCustomRole() == Main.AllRoles["Bastion"])
            {
                BastionVent = vent;
                BastionPlayer = venter;
            }
            else if (vent == BastionVent)
            {
                venter.MurderPlayer(venter);
                Main.RealKillers[venter.PlayerId] = BastionPlayer.PlayerId;
                BastionVent = null;
            }
        }), allow: true);

        var deputy = new CustomRoles("Limeau.Deputy", "Deputy", "Reset kill cooldowns of evil players",
            "The Deputy can use their kill button to reset the kill cooldown of another player, 'handcuffing' them.",
            "#E09410", RoleTypes.Impostor, RoleCategories.CrewmateHindering);
        deputy.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            killer.SetKillCooldown();
            target.SetKillCooldown();
        }), allow: false, isKiller: true);
        
        var president = new CustomRoles("Limeau.President", "President", "End meetings immediately",
            "The President can use the command '/finish' to immediately end a meeting.",
            "#04D1C4", RoleTypes.Crewmate, RoleCategories.CrewmatePower);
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
        
        var snitch = new CustomRoles("Limeau.Snitch", "Snitch", "Find the Impostors alone",
            "The Snitch can finish their tasks to be instantly aware of which players are Impostors. They must call a meeting to receive their information. Be careful, because when the Snitch completes their tasks, Impostors will get an alert!",
            "#7FDB5A", RoleTypes.Crewmate, RoleCategories.CrewmateInvestigative);
        snitch.SetupScreenshot($"TOHO.Resources.RoleScreenshots.Snitch-v2.png");
        snitch.AddOnCompleteTask((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            if (player.AllTasksCompleted())
            {
                foreach (var playerb in PlayerControl.AllPlayerControls.ToArray().Where(x => x.GetCustomRoleTeam() == Custom_Team.Impostor && !x.Data.IsDead))
                {
                    playerb.RpcSetNameLocal($"<color=#7fdb5a>Find the Snitch\nKill {Main.PlayerNames[player.PlayerId]}</color>");
                    _ = new LateTask(() =>
                    {
                        playerb.SetNameWithRole();
                    }, 5f, "Reset after Snitch");
                }
                SnitchActive = true;
            }
        }), isTarget: true);
        snitch.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            var text = "Congratulations on finding the Impostors!\nThe Impostors are:";
            foreach (var playerb in PlayerControl.AllPlayerControls.ToArray().Where(x => x.GetCustomRoleTeam() == Custom_Team.Impostor))
            {
                text += "\n";
                text += Main.PlayerNames[playerb.PlayerId];
            }
            if (SnitchActive) player.SendChatMessage(text);
        }));
        snitch.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            SnitchActive = false;
        }));
        
        var mayor = new CustomRoles("Limeau.Mayor", "Mayor", "Call & Control Meetings",
            "The Mayor can use their vent button to call a meeting from anywhere in the map. They also have a certain amount of extra votes determined by the Host.",
            "#5E8724", RoleTypes.Engineer, RoleCategories.CrewmatePower);

        MayorVotes = new NumberOptionItem("Limeau.Mayor.Votes", "Amount of votes for Mayor", OptionTabs.RoleSetting, 3f, 1f, 7f, 1f);
        mayor.SetupAdvancedNumberOption(MayorVotes);
        
        mayor.AddOnEnterVent((UnityAction<PlayerControl, Vent>)((PlayerControl player, Vent vent) =>
        {
            if (player.AmOwner) player.StartMeeting(null);
            else player.RpcCallEmergencyMeeting();
        }), isTarget: true);
        mayor.AddOnVote((UnityAction<PlayerControl, PlayerControl>)((PlayerControl player, PlayerControl target) =>
        {
            int val = Convert.ToInt32(MayorVotes.Value) - 1;
            if (val > 0) foreach (int i in Enumerable.Range(0, val))
            {
                player.RpcCastVote(target.PlayerId);
            }
        }), isVoter: true);

        var avenger = new CustomRoles("Andries.Avenger", "Avenger", "Take your killer down with you",
            "When the Avenger is killed, their killer is cursed and will die after a number of seconds set by the Host. The curse waits until any meeting that is in progress has ended.",
            "#C2185B", RoleTypes.Crewmate, RoleCategories.CrewmateKilling);
        AvengerDelay = new NumberOptionItem("Andries.Avenger.Delay", "Seconds until the curse kills", OptionTabs.RoleSetting, 20f, 5f, 60f, 5f,  suffix: NumberOptionSuffixes.Seconds);
        avenger.SetupAdvancedNumberOption(AvengerDelay);
        avenger.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            // Ignore self-kills (e.g. Altruist, Valkyrie) - there is no one to avenge on.
            if (killer == null || target == null || killer == target) return;

            killer.RpcSetNameLocal($"<color=#C2185B>The Avenger cursed you!\nYou die in {AvengerDelay.Value} seconds</color>");
            _ = new LateTask(() => { if (killer != null) killer.SetNameWithRole(); }, 5f, "Reset after Avenger curse notice");

            void Curse()
            {
                if (killer == null || killer.Data == null || killer.Data.IsDead || killer.Data.Disconnected) return;

                // Don't kill during a meeting; try again shortly after it ends.
                if (MeetingHud.Instance != null)
                {
                    _ = new LateTask(Curse, 1f, "Avenger Curse (retry)");
                    return;
                }

                Main.RealKillers[killer.PlayerId] = target.PlayerId;
                killer.MurderPlayer(killer);
            }

            _ = new LateTask(Curse, AvengerDelay.Value, "Avenger Curse");
        }), isTarget: true);
    }
}