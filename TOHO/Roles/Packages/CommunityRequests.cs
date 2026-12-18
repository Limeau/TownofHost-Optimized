using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using TOHO;
using UnityEngine.Events;

public static class CommunityRequests
{
    public static float ConstableUsesLeft;
    public static bool ConstableActive;
    public static NumberOptionItem ConstableAbilityUses;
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
    }
}