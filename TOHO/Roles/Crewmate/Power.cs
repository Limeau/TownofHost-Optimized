using System.Collections.Generic;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine.Events;

public static class CrewmatePower
{
    public static float ConstableUsesLeft;
    public static bool ConstableActive;
    public static NumberOptionItem ConstableAbilityUses;
    
    public static BooleanOptionItem DictatorAlwaysDies;
    
    public static NumberOptionItem MayorVotes;
    
    public static void SetupCustomRoles()
    {
        var constable = new CustomRoles("Limeau.Constable", "Constable", "Call extra meetings!", "The Constable can vote for themselves to immediately start another meeting after the original one. They can only do this so many times per game.", "#16AAFA", RoleTypes.Crewmate, RoleCategories.CrewmatePower);
        ConstableAbilityUses = new NumberOptionItem("Limeau.Constable.AbilityUses", "Ability Uses", OptionTabs.RoleSetting, 3f, 1f, 7f, 1f);
        constable.SetupAdvancedNumberOption(ConstableAbilityUses);
        constable.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            ConstableUsesLeft = ConstableAbilityUses.Value;
            ConstableActive = false;
        }));
        constable.AddOnVote((UnityAction<PlayerControl, PlayerControl>)((PlayerControl voter, PlayerControl target) =>
        {
            if (voter == target && ConstableUsesLeft > 0)
            {
                ConstableUsesLeft -= 1;
                ConstableActive = true;
            }
            else voter.RpcCastVote(target.PlayerId);
        }), isVoter: true, allow: false);
        constable.AddOnAfterMeeting((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            if (ConstableActive)
            {
                if (!player.Data.IsDead) player.RpcCallEmergencyMeeting();
                ConstableActive = false;
            }
        }));
        
        var dictator = new CustomRoles("Limeau.Dictator", "Dictator", "Expel players immediately with your vote!", "The Dictator can vote for someone to instantly end the meeting and eject that player. If that player was on the same team as the Dictator, or the host decides so in the settings, the Dictator will also die.", "#f5c542", RoleTypes.Crewmate, RoleCategories.CrewmatePower);
        DictatorAlwaysDies = new BooleanOptionItem("Limeau.Dictator.AlwaysDies", "Always die when using ability", OptionTabs.RoleSetting, true);
        dictator.SetupAdvancedBooleanOption(DictatorAlwaysDies);
        dictator.AddOnVote((UnityAction<PlayerControl, PlayerControl>)((PlayerControl player, PlayerControl info) =>
        {
            if (player.GetCustomRoleTeam() == info.GetCustomRoleTeam() || DictatorAlwaysDies.Value) player.Vaporize();
            
            List<MeetingHud.VoterState> statesList = [];
            statesList.Add(new()
            {
                VoterId = player.PlayerId,
                VotedForId = info.PlayerId
            });
            MeetingHud.VoterState[] states = [.. statesList];
            
            MeetingHud.Instance.RpcVotingComplete(states, info.Data, false, false, 0);
        }), allow: false);
        
        var druid = new CustomRoles("Limeau.Druid", "Druid", "You can shapeshift into other players!", "The Druid is a Crewmate with the ability to Shapeshift into other players.", "#578a70", RoleTypes.Shapeshifter, RoleCategories.CrewmatePower);
        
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
        
        var president = new CustomRoles("Limeau.President", "President", "End meetings immediately",
            "The President can use the command '/finish' to immediately end a meeting.",
            "#04D1C4", RoleTypes.Crewmate, RoleCategories.CrewmatePower);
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
                ChatCommands.SendChatHistory();
                MeetingHud.Instance.RpcVotingComplete(statesList.ToArray(), null, true, false, 0);
                MeetingHud.Instance.RpcClose();
            }
        }), isTarget: true);
        
        var mayor = new CustomRoles("Limeau.Mayor", "Mayor", "Call & Control Meetings",
            "The Mayor can use their vent button to call a meeting from anywhere in the map. They also have a certain amount of extra votes determined by the Host.",
            "#5E8724", RoleTypes.Engineer, RoleCategories.CrewmatePower);

        MayorVotes = new NumberOptionItem("Limeau.Mayor.Votes", "Additional votes for Mayor", OptionTabs.RoleSetting, 3f, 1f, 7f, 1f);
        mayor.SetupAdvancedNumberOption(MayorVotes);
        
        mayor.AddOnEnterVent((UnityAction<PlayerControl, Vent>)((PlayerControl player, Vent vent) =>
        {
            if (player.AmOwner) player.StartMeeting(null);
            else player.RpcCallEmergencyMeeting();
        }), isTarget: true);
        mayor.AddOnVote((UnityAction<PlayerControl, PlayerControl>)((PlayerControl player, PlayerControl target) =>
        {
            var mv = MayorVotes.Value;
            while (mv >= 1)
            {
                player.RpcAddVote(target.PlayerId);
                mv -= 1;
            }
        }), isVoter: true);
    }
}