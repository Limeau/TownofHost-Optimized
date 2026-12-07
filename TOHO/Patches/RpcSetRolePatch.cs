using AmongUs.GameOptions;
using HarmonyLib;

namespace TOHO;
[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.RpcSetRole))]
public static class RpcSetRolePatch
{
    public static bool Prefix(PlayerControl __instance, ref RoleTypes __0)
    {
        if (__instance.Data.IsDead) __instance.RpcSetRoleBasis(Main.GhostRoles[__instance.PlayerId].Basis);
        else __instance.RpcSetRoleBasis(Main.CustomRoles[__instance.PlayerId].Basis);
        return false;
    }
}