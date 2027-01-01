using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using InnerNet;
using TOHO;
using static TOHO.Utils;


[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.Start))]
class MeetingHudStartPatch
{
    public static void Postfix(MeetingHud __instance)
    {
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            player.SetNameWithRole();
            foreach (var player2 in PlayerControl.AllPlayerControls)
            {
                if (player == player2) continue;
                if (Utils.CanViewRole(player, player2)) player.SetNameWithRole(player2);
                else player.RpcSetNameSpecific(player2, Main.PlayerNames[player2.PlayerId]); 
            }
        }
    }
}


[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.CoIntro))]
class MeetingHudIntroPatch
{
    public static void Postfix(MeetingHud __instance)
    {
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (player.OwnerId == AmongUsClient.Instance.HostId)
            {
                CustomRoles role = null;
                role = player.Data.IsDead ? player.GetGhostRole() : player.GetCustomRole();
                if (role != null)
                {
                    new LateTask(() =>
                    {
                        __instance.TitleText.SetText($"Your role is: <color={role.RoleColor}>{role.RoleName}</color>");
                    }, 10f);
                }
            }
        }
    }
}

[HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.CastVote))]
class CastVotePatch
{
    public static bool Prefix(MeetingHud __instance, PlayerId srcPlayerId, PlayerId suspectPlayerId)
    {
        var target = Utils.GetPlayerById(suspectPlayerId);
        var voter = Utils.GetPlayerById(srcPlayerId);
        
        if (target == null || voter == null) return true;
        
        var a = target.GetCustomRole().OnVoteAsTarget(voter, target);
        var b = voter.GetCustomRole().OnVote(voter, target);

        if (Main.Modifiers.ContainsKey(voter.PlayerId)) foreach (var modifier in Main.Modifiers[voter.PlayerId])
        {
            var xa = modifier.OnVote(voter, target);
            if (!xa && a) a = false;
        }
        if (Main.Modifiers.ContainsKey(target.PlayerId)) foreach (var modifier in Main.Modifiers[target.PlayerId])
        {
            var xa = modifier.OnVoteAsTarget(voter, target);
            if (!xa && a) a = false;
        }
        
        if (!a || !b) return false;

        var c = true;
        foreach (var spect in PlayerControl.AllPlayerControls)
        {
            var d = spect.GetCustomRole().OnVoteAsSpect(voter, target);
            if (!d) c = false;
            
            if (Main.Modifiers.ContainsKey(spect.PlayerId)) foreach (var modifier in Main.Modifiers[spect.PlayerId])
            {
                var xc = modifier.OnVoteAsSpect(voter, target);
                if (!xc && c) c = false;
            }
        }
        
        return c;
    }
}

[HarmonyPatch(typeof(MeetingHud))]
class CheckForEndVotingPatch
{
    public static List<MeetingHud.VoterState> CustomVoterStates = [];

    [HarmonyPatch(typeof(MeetingHud), nameof(MeetingHud.CheckForEndVoting))]
    [HarmonyPrefix]
    public static bool Prefix(MeetingHud __instance)
    {
        if (!__instance.playerStates.All(ps => ps.AmDead || ps.DidVote)) return false;

        _ = new LateTask(() => 
        { 
        
        bool tie = false;
        NetworkedPlayerInfo exiled = null;
        
        Dictionary<byte, int> votes = [];
        
        var states = __instance.playerStates.Where(x => x != null && x.DidVote).Select(x => new MeetingHud.VoterState
        {
            VoterId = x.PlayerId,
            VotedForId = x.VotedForId
        }).Concat(CustomVoterStates).ToArray();
        
        foreach (var state in states)
        {
            if (state.VotedForId == 252 || state.VotedForId >= 254) continue;
            
            if (votes.ContainsKey(state.VotedForId)) votes[state.VotedForId]++;
            else votes[state.VotedForId] = 1;
        }
        
        byte ejected = 253;
        int count = 0;
        foreach (var entry in votes)
        {
            if (entry.Value > count)
            {
                tie = false;
                ejected = entry.Key;
            }
            if (entry.Value == count)
            {
                tie = true;
            }
        }

        PlayerControl exp = null;
        if (!tie || ejected != 253)
        {
            exp = ejected.GetPlayerById();
            exiled = ejected.GetPlayerById()?.Data;
        }
        __instance.RpcVotingComplete(states, exiled, tie, false, 0);
        
        var name = $"<size=75%>";
        
        if (exp != null) switch (Options.ConfirmEjectionsMode.Value)
        {
            case 0:
                name += $"{Main.PlayerNames[exp.PlayerId]} was a <color={exp.GetCustomRoleTeam().GetTeamColor()}>{exp.GetCustomRoleTeam()}</color>";
                break;
            
            case 1:
                name += $"{Main.PlayerNames[exp.PlayerId]} was the <color={exp.GetCustomRole().RoleColor}>{exp.GetCustomRole().RoleName}</color> (<color={exp.GetCustomRoleTeam().GetTeamColor()}>{exp.GetCustomRoleTeam()}</color>)";
                break;
            
            case 2:
                name += $"{Main.PlayerNames[exp.PlayerId]} was ejected";
                break;
            
        }
        name += Options.EjectionImpostors.Value && Utils.GetImpostorCount() > 0 ? $"\n{Utils.GetImpostorCount()} <color={Custom_Team.Impostor.GetTeamColor()}>Impostors</color> remain." : "";
        name += Options.EjectionNeutralKillers.Value && Utils.GetNKcount() > 0 ? $"\n{Utils.GetNKcount()} <color={Custom_Team.Neutral.GetTeamColor()}>Neutral Killers</color> remain." : "";
        name += Options.EjectionCoven.Value && Utils.GetCovenCount() > 0 ? $"\n{Utils.GetCovenCount()} <color={Custom_Team.Coven.GetTeamColor()}>Coven</color> remain." : "";

        name += "<size=0%>";
        
        if (exp != null) PlayerControl.LocalPlayer.RpcSetNameSpecific(exp, name);
        CustomVoterStates = [];
        }, 1f, "End voting");
        return false;
    }
}