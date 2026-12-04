using System;
using HarmonyLib;

namespace TOHO;

class ExileControllerWrapUpPatch
{
    [HarmonyPatch(typeof(ExileController), nameof(ExileController.WrapUp))]
    class BaseExileControllerPatch
    {
        public static void Postfix(ExileController __instance)
        {
            var pc = __instance.initData.networkedPlayer.PlayerId.GetPlayerById();
            pc.RpcSetName(Main.PlayerNames[pc.PlayerId]);
            pc.SetNameWithRole();
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (player == pc) player.GetCustomRole().OnEjectAsTarget(pc);
                player.GetCustomRole().OnEjectAsSpect(pc);
            }
            ReportDeadBodyPatch.UnreportableBodies.Clear();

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