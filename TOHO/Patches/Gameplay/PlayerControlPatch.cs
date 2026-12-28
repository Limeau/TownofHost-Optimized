using System.Collections.Generic;
using AmongUs.GameOptions;
using HarmonyLib;
using Il2CppSystem.Numerics;
using InnerNet;

namespace TOHO;

[HarmonyPatch(typeof(PlayerControl))]
class PlayerControlPatch
{
    [HarmonyPatch(nameof(PlayerControl.FixedUpdate))]
    [HarmonyPostfix]
    public static void Postfix(PlayerControl __instance)
    {
        if (!Main.PlayerNames.ContainsKey(__instance.PlayerId))
        {
            Main.PlayerNames[__instance.PlayerId] = __instance.Data.PlayerName;
            var ht = OnPlayerJoinedPatch.NameLobbyString(__instance);
            
            if (__instance.Data.PlayerName != ht && AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Joined) __instance.RpcSetName(ht);
        }
    }

    [HarmonyPatch(nameof(PlayerControl.CheckMurder))]
    [HarmonyPrefix]
    public static bool CheckMurder_Prefix(PlayerControl __instance, [HarmonyArgument(0)] PlayerControl target)
    {
        var a = target.GetCustomRole().OnMurderAsTarget(__instance, target);
        var b = __instance.GetCustomRole().OnMurderAsKiller(__instance, target);

        if (Main.Modifiers.ContainsKey(__instance.PlayerId)) foreach (var modifier in Main.Modifiers[__instance.PlayerId])
        {
            var xa = modifier.OnMurderAsKiller(__instance, target);
            if (!xa && a) a = false;
        }
        if (Main.Modifiers.ContainsKey(target.PlayerId)) foreach (var modifier in Main.Modifiers[target.PlayerId])
        {
            var xa = modifier.OnMurderAsTarget(__instance, target);
            if (!xa && a) a = false;
        }
        
        if (!a || !b) return false;

        var c = true;
        foreach (var spect in PlayerControl.AllPlayerControls)
        {
            var d = spect.GetCustomRole().OnMurderAsSpect(__instance, target);
            if (!d) c = false;
            
            if (Main.Modifiers.ContainsKey(spect.PlayerId)) foreach (var modifier in Main.Modifiers[spect.PlayerId])
            {
                var xc = modifier.OnMurderAsSpect(__instance, target);
                if (!xc && c) c = false;
            }
        }

        if (c)
        {
            Main.RealKillers[target.PlayerId] = __instance.PlayerId;
            __instance.MurderPlayer(target);
        }
        
        Main.Logger.LogInfo($"Action attempted (Murder): {__instance.PlayerId} (Target: {target.PlayerId}), returns {c}");
        
        return false;
    }
    
    [HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.CheckProtect))]
    [HarmonyPrefix]
    public static bool CheckProtect_Prefix(PlayerControl __instance, PlayerControl target)
    {
        var a = target.GetCustomRole().OnProtectAsTarget(__instance, target);
        var b = __instance.GetCustomRole().OnProtectAsKiller(__instance, target);

        if (Main.Modifiers.ContainsKey(__instance.PlayerId)) foreach (var modifier in Main.Modifiers[__instance.PlayerId])
        {
            var xa = modifier.OnProtectAsKiller(__instance, target);
            if (!xa && a) a = false;
        }
        if (Main.Modifiers.ContainsKey(target.PlayerId)) foreach (var modifier in Main.Modifiers[target.PlayerId])
        {
            var xa = modifier.OnProtectAsTarget(__instance, target);
            if (!xa && a) a = false;
        }
        
        if (!a || !b) return false;

        var c = true;
        foreach (var spect in PlayerControl.AllPlayerControls)
        {
            var d = spect.GetCustomRole().OnProtectAsSpect(__instance, target);
            if (!d) c = false;
            
            if (Main.Modifiers.ContainsKey(spect.PlayerId)) foreach (var modifier in Main.Modifiers[spect.PlayerId])
            {
                var xc = modifier.OnProtectAsSpect(__instance, target);
                if (!xc && c) c = false;
            }
        }
        Main.Logger.LogInfo($"Action attempted (Protect): {__instance.PlayerId} (Target: {target.PlayerId}), returns {c}");

        return c;
    }

    [HarmonyPatch(nameof(PlayerControl.CheckShapeshift))]
    [HarmonyPrefix]
    public static bool CheckShapeshift_Prefix(PlayerControl __instance, PlayerControl target, bool shouldAnimate)
    {
        var a = __instance.GetCustomRole().OnShapeshift(__instance, target);
        
        if (Main.Modifiers.ContainsKey(__instance.PlayerId)) foreach (var modifier in Main.Modifiers[__instance.PlayerId])
        {
            var xa = modifier.OnShapeshift(__instance, target);
            if (!xa && a) a = false;
        }
        
        if (!a) return false;

        var c = true;
        foreach (var spect in PlayerControl.AllPlayerControls)
        {
            var d = spect.GetCustomRole().OnShapeshiftAsSpect(__instance, target);
            if (!d) c = false;
            
            if (Main.Modifiers.ContainsKey(spect.PlayerId)) foreach (var modifier in Main.Modifiers[spect.PlayerId])
            {
                var xc = modifier.OnShapeshiftAsSpect(__instance, target);
                if (!xc && c) c = false;
            }
        }
        Main.Logger.LogInfo($"Action attempted (Shapeshift): {__instance.PlayerId} (Target: {target.PlayerId}), returns {c}");

        return c;
    }

    [HarmonyPatch(nameof(PlayerControl.CmdCheckRevertShapeshift))]
    [HarmonyPrefix]
    public static bool RevertShapeshift_Prefix(PlayerControl __instance, bool shouldAnimate)
    {
        var a = __instance.GetCustomRole().OnUnshift(__instance);
        
        if (Main.Modifiers.ContainsKey(__instance.PlayerId)) foreach (var modifier in Main.Modifiers[__instance.PlayerId])
        {
            var xa = modifier.OnUnshift(__instance);
            if (!xa && a) a = false;
        }
        
        if (!a) return false;

        var c = true;
        foreach (var spect in PlayerControl.AllPlayerControls)
        {
            var d = spect.GetCustomRole().OnUnshiftAsSpect(__instance);
            if (!d) c = false;
            
            if (Main.Modifiers.ContainsKey(spect.PlayerId)) foreach (var modifier in Main.Modifiers[spect.PlayerId])
            {
                var xc = modifier.OnUnshiftAsSpect(__instance);
                if (!xc && c) c = false;
            }
        }

        Main.Logger.LogInfo($"Action attempted (Unshift): {__instance.PlayerId}, returns {c}");
        
        return c;
    }

    public static List<byte> UnreportableBodies = [];
    [HarmonyPatch(nameof(PlayerControl.ReportDeadBody))]
    [HarmonyPrefix]
    public static bool ReportDeadBodyPrefix(PlayerControl __instance, [HarmonyArgument(0)] NetworkedPlayerInfo target)
    {
        if (target == null) return true;
        if (UnreportableBodies.Contains(target.PlayerId)) return false;
        var a = __instance.GetCustomRole().OnReportDeadBody(__instance, target.Object);
        var b = target.Object.GetCustomRole().OnReportDeadBodyAsTarget(__instance, target.Object);
        
        if (Main.Modifiers.ContainsKey(__instance.PlayerId)) foreach (var modifier in Main.Modifiers[__instance.PlayerId])
        {
            var xa = modifier.OnReportDeadBody(__instance, target.Object);
            if (!xa && a) a = false;
        }
        if (Main.Modifiers.ContainsKey(target.PlayerId)) foreach (var modifier in Main.Modifiers[target.PlayerId])
        {
            var xa = modifier.OnReportDeadBodyAsTarget(__instance, target.Object);
            if (!xa && a) a = false;
        }
        
        if (!a) return false;
        if (!b) return false;

        var c = true;
        foreach (var spect in PlayerControl.AllPlayerControls)
        {
            var d = spect.GetCustomRole().OnReportDeadBodyAsSpect(__instance, target.Object);
            if (!d) c = false;
            
            if (Main.Modifiers.ContainsKey(spect.PlayerId)) foreach (var modifier in Main.Modifiers[spect.PlayerId])
            {
                var xc = modifier.OnReportDeadBodyAsSpect(__instance, target.Object);
                if (!xc && c) c = false;
            }
        }

        Main.Logger.LogInfo($"Action attempted (Report Body): {__instance.PlayerId} (Target: {target.PlayerId}), returns {c}");
        
        return c;
    }

    [HarmonyPatch(nameof(PlayerControl.StartMeeting))]
    [HarmonyPrefix]
    public static bool StartMeeting_Prefix(PlayerControl __instance, [HarmonyArgument(0)] NetworkedPlayerInfo target)
    {
        var a = __instance.GetCustomRole().OnCallMeeting(__instance);

        if (Main.Modifiers.ContainsKey(__instance.PlayerId)) foreach (var modifier in Main.Modifiers[__instance.PlayerId])
        {
            var xa = modifier.OnCallMeeting(__instance);
            if (!xa && a) a = false;
        }
        
        if (!a) return false;

        var c = true;
        foreach (var spect in PlayerControl.AllPlayerControls)
        {
            var d = spect.GetCustomRole().OnCallMeetingAsSpect(__instance);
            if (!d) c = false;
            
            if (Main.Modifiers.ContainsKey(spect.PlayerId)) foreach (var modifier in Main.Modifiers[spect.PlayerId])
            {
                var xc = modifier.OnCallMeetingAsSpect(__instance);
                if (!xc && c) c = false;
            }
        }
        
        Main.Logger.LogInfo($"Action attempted (Start Meeting): {__instance.PlayerId}, returns {c}");

        return c;
    }

    [HarmonyPatch(nameof(PlayerControl.CmdCheckVanish))]
    [HarmonyPrefix]
    public static bool CmdCheckVanish_Prefix(PlayerControl __instance)
    {
        var a = __instance.GetCustomRole().OnVanish(__instance);
        
        if (Main.Modifiers.ContainsKey(__instance.PlayerId)) foreach (var modifier in Main.Modifiers[__instance.PlayerId])
        {
            var xa = modifier.OnVanish(__instance);
            if (!xa && a) a = false;
        }
        
        if (!a)
        {
            if (__instance.AmOwner) __instance.RpcSetRoleBasis(RoleTypes.Phantom);
            return false;
        }

        var c = true;
        foreach (var spect in PlayerControl.AllPlayerControls)
        {
            var d = spect.GetCustomRole().OnVanishAsSpect(__instance);
            if (!d) c = false;
            
            if (Main.Modifiers.ContainsKey(spect.PlayerId)) foreach (var modifier in Main.Modifiers[spect.PlayerId])
            {
                var xc = modifier.OnVanishAsSpect(__instance);
                if (!xc && c) c = false;
            }
        }
        if (!c && __instance.AmOwner) __instance.RpcSetRoleBasis(RoleTypes.Phantom);
        
        Main.Logger.LogInfo($"Action attempted (Vanish): {__instance.PlayerId}, returns {c}");

        return c;
    }

    [HarmonyPatch(nameof(PlayerControl.CheckAppear))]
    [HarmonyPrefix]
    public static bool CheckAppear_Prefix(PlayerControl __instance)
    {
        var a = __instance.GetCustomRole().OnAppear(__instance);
        
        if (Main.Modifiers.ContainsKey(__instance.PlayerId)) foreach (var modifier in Main.Modifiers[__instance.PlayerId])
        {
            var xa = modifier.OnAppear(__instance);
            if (!xa && a) a = false;
        }
        
        if (!a) return false;

        var c = true;
        foreach (var spect in PlayerControl.AllPlayerControls)
        {
            var d = spect.GetCustomRole().OnAppearAsSpect(__instance);
            if (!d) c = false;
            
            if (Main.Modifiers.ContainsKey(spect.PlayerId)) foreach (var modifier in Main.Modifiers[spect.PlayerId])
            {
                var xc = modifier.OnAppearAsSpect(__instance);
                if (!xc && c) c = false;
            }
        }
        Main.Logger.LogInfo($"Action attempted (Appear): {__instance.PlayerId}, returns {c}");

        return c;
    }


    [HarmonyPatch(nameof(PlayerControl.CompleteTask))]
    [HarmonyPrefix]
    public static bool CompleteTask_Prefix(PlayerControl __instance)
    {
        var a = __instance.GetCustomRole().OnCompleteTask(__instance);

        
        if (Main.Modifiers.ContainsKey(__instance.PlayerId)) foreach (var modifier in Main.Modifiers[__instance.PlayerId])
        {
            var xa = modifier.OnCompleteTask(__instance);
            if (!xa && a) a = false;
        }
        
        if (!a) return false;

        var c = true;
        foreach (var spect in PlayerControl.AllPlayerControls)
        {
            var d = spect.GetCustomRole().OnCompleteTaskAsSpect(__instance);
            if (!d) c = false;
            
            if (Main.Modifiers.ContainsKey(spect.PlayerId)) foreach (var modifier in Main.Modifiers[spect.PlayerId])
            {
                var xc = modifier.OnCompleteTaskAsSpect(__instance);
                if (!xc && c) c = false;
            }
        }
      
        Main.Logger.LogInfo($"Action attempted (Complete Task): {__instance.PlayerId}, returns {c}");

        return c;
    }
}

[HarmonyPatch(typeof(Vent))]
class VentPatch
{
    [HarmonyPatch(nameof(Vent.EnterVent))]
    [HarmonyPrefix]
    public static bool EnterVent_Prefix(Vent __instance, [HarmonyArgument(0)] PlayerControl pc)
    {
        var a = pc.GetCustomRole().OnEnterVent(pc, __instance);
        
        if (Main.Modifiers.ContainsKey(pc.PlayerId)) foreach (var modifier in Main.Modifiers[pc.PlayerId])
        {
            var xa = modifier.OnEnterVent(pc, __instance);
            if (!xa && a) a = false;
        }
        
        if (!a) return false;

        var c = true;
        foreach (var spect in PlayerControl.AllPlayerControls)
        {
            var d = spect.GetCustomRole().OnEnterVentAsSpect(pc, __instance);
            if (!d) c = false;
            
            if (Main.Modifiers.ContainsKey(spect.PlayerId)) foreach (var modifier in Main.Modifiers[spect.PlayerId])
            {
                var xc = modifier.OnCompleteTaskAsSpect(pc);
                if (!xc && c) c = false;
            }
        }
        
        Main.Logger.LogInfo($"Action attempted (Enter Vent): {pc.PlayerId}, returns {c}");

        return c;
    }

    [HarmonyPatch(nameof(Vent.ExitVent))]
    [HarmonyPrefix]
    public static bool ExitVent_Prefix(Vent __instance, [HarmonyArgument(0)] PlayerControl pc)
    {
        var a = pc.GetCustomRole().OnExitVentAsTarget(pc, __instance);
        
        if (Main.Modifiers.ContainsKey(pc.PlayerId)) foreach (var modifier in Main.Modifiers[pc.PlayerId])
        {
            var xa = modifier.OnExitVentAsTarget(pc, __instance);
            if (!xa && a) a = false;
        }
        
        if (!a) return false;

        var c = true;
        foreach (var spect in PlayerControl.AllPlayerControls)
        {
            var d = spect.GetCustomRole().OnExitVentAsSpect(pc, __instance);
            if (!d) c = false;
            
            if (Main.Modifiers.ContainsKey(spect.PlayerId)) foreach (var modifier in Main.Modifiers[spect.PlayerId])
            {
                var xc = modifier.OnCompleteTaskAsSpect(pc);
                if (!xc && c) c = false;
            }
        }
        
        Main.Logger.LogInfo($"Action attempted (Exit Vent): {pc.PlayerId}, returns {c}");

        return c;
    }
}