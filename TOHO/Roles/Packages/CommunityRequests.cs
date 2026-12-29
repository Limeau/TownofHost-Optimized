using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using JetBrains.Annotations;
using TOHO;
using UnityEngine.Events;

public static class CommunityRequests
{
    public static List<PlayerControl> Glitched = [];
    public static float ConstableUsesLeft;
    public static bool ConstableActive;
    public static NumberOptionItem ConstableAbilityUses;
    public static NumberOptionItem GlitchDuration;
    public static BooleanOptionItem DictatorAlwaysDies;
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
        
        var glitch = new CustomRoles("Limeau.Glitch", "Glitch", "Prevent players from calling a meeting!", "The Glitch can shapeshift into someone to temporarily prevent them from calling any meetings.", "#00ff00", RoleTypes.Shapeshifter, RoleCategories.NeutralKilling);
        GlitchDuration = new NumberOptionItem("Limeau.Glitch.Duration", "Glitch Duration", OptionTabs.RoleSetting, 10f, 5f, 20f, 1f,  suffix: NumberOptionSuffixes.Seconds);
        glitch.SetupAdvancedNumberOption(GlitchDuration);
        glitch.AddOnShapeshift((UnityAction<PlayerControl, PlayerControl>)((PlayerControl ss, PlayerControl target) =>
        {
            if (!Glitched.Contains(target))
            {
                Glitched.Add(target);
                _ = new LateTask(() =>
                {
                    Glitched.Remove(target);
                }, GlitchDuration.Value, "Remove Glitch");
            }
        }), isTarget: true, allow: false);
        glitch.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            Glitched.Clear();
        }));
        glitch.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            if (!Glitched.Contains(player)) player.RpcCallEmergencyMeeting(null);
        }), allow: false);
        glitch.AddOnReportDeadBody((UnityAction<PlayerControl, PlayerControl>)((PlayerControl player, PlayerControl info) =>
        {
            if (!Glitched.Contains(player)) player.RpcCallEmergencyMeeting(info.Data);
        }), allow: false);
        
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
            
            MeetingHud.Instance.RpcVotingComplete(states, info.Data, false, false, byte.MaxValue);
        }), allow: false);
    }
}