using HarmonyLib;
using InnerNet;
using UnityEngine;

namespace TOHO.Patches;

[HarmonyPatch(typeof(Constants), nameof(Constants.GetBroadcastVersion))]
class ServerUpdatePatch
{
    static void Postfix(ref int __result)
    {
        if (AmongUsClient.Instance.NetworkMode == NetworkModes.LocalGame)
        {
            Main.Logger.LogInfo($"IsLocalGame: {__result}");
        }
        if (AmongUsClient.Instance.NetworkMode == NetworkModes.OnlineGame)
        {
            __result += 25;
            Main.Logger.LogInfo($"IsOnlineGame: {__result}");
        }
    }
}
[HarmonyPatch(typeof(Constants), nameof(Constants.IsVersionModded))]
public static class IsVersionModdedPatch
{
    public static bool Prefix(ref bool __result)
    {
        __result = true;
        return false;
    }
}

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CheckName))]
class PlayerControlCheckNamePatch
{
    public static void Postfix(PlayerControl __instance, ref string playerName)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        
        playerName = __instance.Data.PlayerName ?? playerName;
        
        if (!Main.PlayerNames.ContainsKey(__instance.PlayerId))
        {
            Main.PlayerNames.Add(__instance.PlayerId, playerName);
        }

        if (AmongUsClient.Instance.GameState == InnerNet.InnerNetClient.GameStates.Joined)
        {
            if (__instance.AmOwner)
            {
                var ht = "";
                if (__instance.IsPlayerDeveloper()) ht += "<size=75%><color=#ff0000>Developer</color></size> - ";
                ht += $"<size=75%><color=#b47ede>TOHO</color> Host</size> - <color={Utils.ColorText(__instance.CurrentOutfit.ColorId)}>{Main.PlayerNames[__instance.PlayerId]}</color>";
                if (Options.GradientTagsOpt.Value) ht = $"<size=75%>{Utils.GradientText("TOHO Host", new Color32(180, 126, 222, byte.MaxValue), new Color32(255, 255, 255, byte.MaxValue))}</size> - {Utils.GradientColorText(Main.PlayerNames[__instance.PlayerId], __instance.CurrentOutfit.ColorId)}";
                if (playerName != ht) __instance.RpcSetName(ht);
            }
            else if (__instance.IsPlayerBanned()) AmongUsClient.Instance.KickPlayer(__instance.Data.OwnerId, true);
            else if (__instance.IsPlayerModerator())
            {
                var mt = "";
                if (__instance.IsPlayerDeveloper()) mt += "<size=75%><color=#ff0000>Developer</color></size> - ";
                mt += $"<size=75%><color=#00ffff>Moderator</color></size> - <color={Utils.ColorText(__instance.CurrentOutfit.ColorId)}>{Main.PlayerNames[__instance.PlayerId]}</color>";
                if (playerName != mt) __instance.RpcSetName(mt);
            }
            else if (__instance.IsPlayerVip())
            {
                var vt = "";
                if (__instance.IsPlayerDeveloper()) vt += "<size=75%><color=#ff0000>Developer</color></size> - ";
                vt += $"<size=75%><color=#ffff00>VIP</color></size> - <color={Utils.ColorText(__instance.CurrentOutfit.ColorId)}>{Main.PlayerNames[__instance.PlayerId]}</color>";
                if (playerName != vt) __instance.RpcSetName(vt);
            }
        }
    }
}