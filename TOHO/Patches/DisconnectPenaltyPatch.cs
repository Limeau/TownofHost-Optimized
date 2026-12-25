using AmongUs.Data.Player;
using HarmonyLib;

[HarmonyPatch(typeof(PlayerBanData), nameof(PlayerBanData.BanMinutesLeft), MethodType.Getter)]
public static class DisconnectPenaltyPatch
{
    public static bool Prefix(PlayerBanData __instance, ref int __result)
    {
        if (__instance.BanPoints != 0f)
        {
            __instance.BanPoints = 0f;
            __result = 0;
            return false;
        }
        return true;
    }
}