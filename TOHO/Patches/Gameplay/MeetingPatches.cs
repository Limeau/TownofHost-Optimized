using UnityEngine;
using System.Linq;
using HarmonyLib;
using InnerNet;
using TOHO;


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