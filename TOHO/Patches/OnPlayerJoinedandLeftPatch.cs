using System;
using System.Linq;
using System.Text.RegularExpressions;
using HarmonyLib;
using InnerNet;
using TOHO;
using UnityEngine;


[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnGameJoined))]
class OnGameJoinedPatch
{
    public static void Postfix(AmongUsClient __instance)
    {
        Main.PlayerNames.Clear();
        
        _ = new LateTask(() =>
        {
            string endGameRoles = "";

            foreach (var entry in GameEndCheckerForNormal.Results)
            {
                endGameRoles += entry;
                endGameRoles += "\n";
            }

            if (endGameRoles == "") endGameRoles = "Nothing to show.";
            PlayerControl.LocalPlayer.SendChatMessage(endGameRoles, "Last Game's Roles");
        }, 2f, "Send Message to new player");
        _ = new LateTask(() =>
        {
            string msg = "<color=#b47ede><b>TOHO</b></color> stands for <b>Town of Host Optimized</b>";
            msg += "\nIt is a <b>host-only</b> mod that adds new roles and features to the game.";
            msg += $"\nThe current mod version is <b>{Main.DisplayVersion}</b> {Main.DisplaySuffix}";
            msg += $"\nTo see current enabled and disabled roles, send <b>/r</b> in chat.";
            msg += $"\nMore information is available at our Discord server! gg/syBVHrkdE3";
            PlayerControl.LocalPlayer.SendChatMessage(msg, "Welcome to <color=#b47ede>TOHO</color>!");
            
            Main.PlayerNames[PlayerControl.LocalPlayer.PlayerId] = PlayerControl.LocalPlayer.Data.PlayerName;
            var ht = "";
            if (PlayerControl.LocalPlayer.IsPlayerDeveloper()) ht += "<size=75%><color=#ff0000>Developer</color></size> - ";
            ht += $"<size=75%><color=#b47ede>TOHO</color> Host</size> - <color={Utils.ColorText(PlayerControl.LocalPlayer.CurrentOutfit.ColorId)}>{Main.PlayerNames[PlayerControl.LocalPlayer.PlayerId]}</color>";
            if (Options.GradientTagsOpt.Value) ht = $"<size=75%>{Utils.GradientText("TOHO Host", new Color32(180, 126, 222, byte.MaxValue), new Color32(255, 255, 255, byte.MaxValue))}</size> - {Utils.GradientColorText(Main.PlayerNames[PlayerControl.LocalPlayer.PlayerId], PlayerControl.LocalPlayer.CurrentOutfit.ColorId)}";

            PlayerControl.LocalPlayer.RpcSetName(ht);
        }, 3f, "Default TOHO entry");
    }
}

[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnPlayerJoined))]
public static class OnPlayerJoinedPatch
{
    public static bool IsDisconnected(this ClientData client)
    {
        var __instance = AmongUsClient.Instance;
        for (int i = 0; i < __instance.allClients.Count; i++)
        { 
            ClientData clientData = __instance.allClients[i]; 
            if (clientData.Id == client.Id)
            {
                return true;
            }
        } 
        return false; 
    }    
    public static bool HasInvalidFriendCode(string friendcode)
    {
        if (string.IsNullOrEmpty(friendcode))
        {
            return true;
        }

        if (friendcode.Length < 7)
        {
            return true;
        }

        if (friendcode.Count(c => c == '#') != 1)
        {
            return true;
        }

        string pattern = @"[\W\d]";
        if (Regex.IsMatch(friendcode[..friendcode.IndexOf("#")], pattern))
        {
            return true;
        }

        return false;
    }

    private static bool IsSuspiciousPlayer(ClientData client)
    {
        if (client.PlayerName.Contains("SEEKER"))
            return true;

        if (client.PlatformData.Platform == Platforms.Unknown)
            return true;

        return false;
    }
    public static void Postfix([HarmonyArgument(0)] ClientData client)
    {
        if (AmongUsClient.Instance.GetHost() == client)
        {
            Main.Logger.LogInfo("Host joined game");
        }
        
        Main.Logger.LogInfo($"{client.PlayerName}(ClientID:{client.Id}/FriendCode:{client.FriendCode}/Puid:{client.ProductUserId}/Platform:{client.PlatformData.Platform}) Joining room");
        
        string endGameRoles = "";

        foreach (var entry in GameEndCheckerForNormal.Results)
        {
            endGameRoles += entry;
            endGameRoles += "\n";
        }

        if (endGameRoles == "") endGameRoles = "Nothing to show.";
        
        _ = new LateTask(() =>
        {
            client.Character.SendChatMessage(endGameRoles, "Last Game's Roles");
        }, 2f, "Send Message to new player");
        _ = new LateTask(() =>
        {
            string msg = "<color=#b47ede><b>TOHO</b></color> stands for <b>Town of Host Optimized</b>";
            msg += "\nIt is a <b>host-only</b> mod that adds new roles and features to the game.";
            msg += $"\nThe current mod version is <b>{Main.DisplayVersion}</b> {Main.DisplaySuffix}";
            msg += $"\nTo see current enabled and disabled roles, send <b>/r</b> in chat.";
            msg += $"\nMore information is available at our Discord server! gg/syBVHrkdE3";
            client.Character.SendChatMessage(msg, "Welcome to <color=#b47ede>TOHO</color>!");
        }, 3f, "Default TOHO entry");
        
        _ = new LateTask(() =>
        {
            try
            {
                // Check for suspicious players
                if (IsSuspiciousPlayer(client))
                {
                    AmongUsClient.Instance.KickPlayer(client.Id, false);
                    Main.Logger.LogInfo($"Kicked suspicious player: {client.PlayerName}");
                    return;
                }
            }
            catch { }
        }, 4.5f, "green bean kick late task", false);
        
        if (DestroyableSingleton<FriendsListManager>.Instance.IsPlayerBlockedUsername(client.FriendCode) && AmongUsClient.Instance.AmHost)
        {
            AmongUsClient.Instance.KickPlayer(client.Id, true);
            Main.Logger.LogInfo($"Blocked player {client?.PlayerName}({client.FriendCode}) has been banned.");
        }
        
        var playerName = client.PlayerName;

        _ = new LateTask(() =>
        {
            Main.PlayerNames[client.Character.PlayerId] = client.PlayerName;

            var ht = NameLobbyString(client.Character);
            
            if (playerName != ht) client.Character.RpcSetName(ht);
        }, 2f, "Set Player Name");

        if (AmongUsClient.Instance.AmHost && HasInvalidFriendCode(client.FriendCode) && Options.KickPlayerFriendCodeInvalid.Value)
        {
            if (AmongUsClient.Instance.NetworkMode == NetworkModes.LocalGame) return;
            var region = ServerManager.Instance.CurrentRegion;
            var Ip = region.Servers.FirstOrDefault()?.Ip ?? string.Empty;
            if (Ip.Contains("aumods.us", StringComparison.Ordinal) || Ip.Contains("duikbo.at", StringComparison.Ordinal)) return;
            AmongUsClient.Instance.KickPlayer(client.Id, false);
            Main.Logger.LogInfo($"Kicked a player {client?.PlayerName} because they have an invalid friend code");
        }
    }

    public static string NameLobbyString(PlayerControl clientCharacter)
    {
        var ht = $"<color={Utils.ColorText(clientCharacter.CurrentOutfit.ColorId)}>{Main.PlayerNames[clientCharacter.PlayerId]}</color>";
        if (Options.GradientTagsOpt.Value) ht = $"{Utils.GradientColorText(Main.PlayerNames[clientCharacter.PlayerId], clientCharacter.CurrentOutfit.ColorId)}";

        if (clientCharacter.AmOwner)
        {
            ht = "";
            if (clientCharacter.IsPlayerDeveloper()) ht += "<size=75%><color=#ff0000>Developer</color></size> - ";
            ht += $"<size=75%><color=#b47ede>TOHO</color> Host</size> - <color={Utils.ColorText(PlayerControl.LocalPlayer.CurrentOutfit.ColorId)}>{Main.PlayerNames[PlayerControl.LocalPlayer.PlayerId]}</color>";
        }
        else if (clientCharacter.IsPlayerBanned()) AmongUsClient.Instance.KickPlayer(clientCharacter.Data.OwnerId, true);
        else if (clientCharacter.IsPlayerModerator())
        {
            ht = "";
            if (clientCharacter.IsPlayerDeveloper()) ht += "<size=75%><color=#ff0000>Developer</color></size> - ";
            ht += $"<size=75%><color=#00ffff>Moderator</color></size> - <color={Utils.ColorText(clientCharacter.CurrentOutfit.ColorId)}>{Main.PlayerNames[clientCharacter.PlayerId]}</color>";
        }
        else if (clientCharacter.IsPlayerVip())
        {
            ht = "";
            if (clientCharacter.IsPlayerDeveloper()) ht += "<size=75%><color=#ff0000>Developer</color></size> - ";
            ht += $"<size=75%><color=#ffff00>VIP</color></size> - <color={Utils.ColorText(clientCharacter.CurrentOutfit.ColorId)}>{Main.PlayerNames[clientCharacter.PlayerId]}</color>";
        }
        return ht;
    }
}


[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.OnPlayerLeft))]
public static class OnPlayerLeftPatch
{
    public static void Prefix([HarmonyArgument(0)] ClientData client)
    {
        client.UpdatePlayerName(Main.PlayerNames[client.Character.PlayerId]);
        Main.PlayerNames.Remove(client.Character.PlayerId);
    }
}
