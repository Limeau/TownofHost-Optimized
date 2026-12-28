using HarmonyLib;
using System.Collections.Generic;
using TOHO;

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.UpdateSystem), typeof(SystemTypes), typeof(PlayerControl), typeof(byte))]
class UpdateSystemPatch
{
    public static bool Prefix(ShipStatus __instance, [HarmonyArgument(0)] SystemTypes systemType, [HarmonyArgument(1)] PlayerControl player, [HarmonyArgument(2)] byte amount)
    {
        __instance.Timer = Options.SabotageCooldown.Value;
        
        if (Options.DisableSabotages.Value && systemType == SystemTypes.Sabotage) return false;
        if (!player.IsPlayerImpostor() && systemType == SystemTypes.Sabotage) return false;

        if (systemType == SystemTypes.Sabotage)
        {
            player.GetCustomRole().OnSabotage(player);
            foreach (var pc in PlayerControl.AllPlayerControls)
            {
                pc.GetCustomRole().OnSabotageAsSpect(player);
            }
        }

        if ((MapNames)GameOptionsManager.Instance.CurrentGameOptions.MapId is MapNames.MiraHQ or MapNames.Fungle)
        {
            HqHudSystemType hudSystemType = null;
            if (ShipStatus.Instance.Systems.ContainsKey(systemType))
            {
                hudSystemType = ShipStatus.Instance.Systems[systemType].TryCast<HqHudSystemType>();
            }

            if (hudSystemType != null && hudSystemType.IsActive && Options.EnableCommsCamouflage.Value)
            {
                EnableCommsCamo();
            }
            else if (Options.EnableCommsCamouflage.Value)
            {
                RemoveCommsCamo();
            }
        }
        else
        {
            HudOverrideSystemType hudSystemType = null;
            if (ShipStatus.Instance.Systems.ContainsKey(systemType))
            {
                hudSystemType = ShipStatus.Instance.Systems[systemType].TryCast<HudOverrideSystemType>();
            }

            if (hudSystemType != null && hudSystemType.IsActive && Options.EnableCommsCamouflage.Value)
            {
                EnableCommsCamo();
            }
            else if (Options.EnableCommsCamouflage.Value)
            {
                RemoveCommsCamo();
            }
        }
        
        return true;
    }

    public static bool CommsIsActive;
    public static Dictionary<PlayerControl, NetworkedPlayerInfo.PlayerOutfit> PlayerOutfits = [];
    public static void EnableCommsCamo()
    {
        if (CommsIsActive) return;
        CommsIsActive = true;
        PlayerOutfits.Clear();
        var CommsOutfit = new NetworkedPlayerInfo.PlayerOutfit();
        CommsOutfit.ColorId = 15;
        CommsOutfit.HatId = "";
        CommsOutfit.NamePlateId = "";
        CommsOutfit.PetId = "";
        CommsOutfit.SkinId = "";
        CommsOutfit.VisorId = "";
        CommsOutfit.PlayerName = "Sabotaged";
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            PlayerOutfits.Add(player, player.Data.DefaultOutfit);
            player.RpcSetoutfit(CommsOutfit);
        }
    }
    public static void RemoveCommsCamo()
    {
        if (!CommsIsActive) return;
        CommsIsActive = false;
        foreach (var entry in PlayerOutfits)
        {
            entry.Key.RpcSetoutfit(entry.Value);
        }
    }
}

[HarmonyPatch(typeof(ShipStatus), nameof(ShipStatus.CloseDoorsOfType))]
class ShipStatusCloseDoorsPatch
{
    public static bool Prefix(SystemTypes room)
    {
        return !Options.DisableDoorClosures.Value;
    }
}
