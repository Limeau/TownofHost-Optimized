using System;
using HarmonyLib;

namespace TOHO;

class ExileControllerWrapUpPatch
{
    [HarmonyPatch(typeof(ExileController), nameof(ExileController.Begin))]
    class PreExilePatch
    {
        public static void Postfix(ExileController __instance)
        {
            var player = __instance.initData.networkedPlayer.PlayerId.GetPlayerById();
            if (player == null) return;
            var name = $"<size=75%>";
        
            switch (Options.ConfirmEjectionsMode.Value)
            {
                case 0:
                    name += $"{Main.PlayerNames[player.PlayerId]} was a <color={player.GetCustomRoleTeam().GetTeamColor()}>{player.GetCustomRoleTeam()}</color>";
                    break;
            
                case 1:
                    name += $"{Main.PlayerNames[player.PlayerId]} was the <color={player.GetCustomRole().RoleColor}>{player.GetCustomRole().RoleName}</color> (<color={player.GetCustomRoleTeam().GetTeamColor()}>{player.GetCustomRoleTeam()}</color>)";
                    break;
            
                case 2:
                    name += $"{Main.PlayerNames[player.PlayerId]} was ejected";
                    break;
            
            }
            name += Options.EjectionImpostors.Value && Utils.GetImpostorCount() > 0 ? $"\n{Utils.GetImpostorCount()} <color={Custom_Team.Impostor.GetTeamColor()}>Impostors</color> remain." : "";
            name += Options.EjectionNeutralKillers.Value && Utils.GetNKcount() > 0 ? $"\n{Utils.GetNKcount()} <color={Custom_Team.Neutral.GetTeamColor()}>Neutral Killers</color> remain." : "";
            name += Options.EjectionCoven.Value && Utils.GetCovenCount() > 0 ? $"\n{Utils.GetCovenCount()} <color={Custom_Team.Coven.GetTeamColor()}>Coven</color> remain." : "";

            name += "<size=0%>";

            player.RpcSetNameToAll(name);
        }
    }
    
    [HarmonyPatch(typeof(ExileController), nameof(ExileController.WrapUp))]
    class BaseExileControllerPatch
    {

        public static void Postfix(ExileController __instance)
        {
            var pc = __instance.initData.networkedPlayer.PlayerId.GetPlayerById();
            if (pc == null) return;
            pc.RpcSetName(Main.PlayerNames[pc.PlayerId]);
            pc.SetNameWithRole();
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (player == pc) player.GetCustomRole().OnEjectAsTarget(pc);
                player.GetCustomRole().OnEjectAsSpect(pc);
                player.SetNameWithRole();
                foreach (var player2 in PlayerControl.AllPlayerControls)
                {
                    if (player == player2) continue;
                    if (Utils.CanViewRole(player, player2)) player.SetNameWithRole(player2);
                    else player.RpcSetNameSpecific(player2, Main.PlayerNames[player2.PlayerId]);
                }
            }
            PlayerControlPatch.UnreportableBodies.Clear();
            
            _ = new LateTask(() =>
            {
                foreach (var pc in PlayerControl.AllPlayerControls)
                {
                    Main.CustomRoles[pc.PlayerId].OnAfterMeeting(pc);
                }
            }, 1f, "After Meeting");
        }
    }
}