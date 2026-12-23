using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using HarmonyLib;
using Hazel;
using InnerNet;
using TOHO;
using TOHO.Modules;
using TOHO.Patches;

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleRpc))]
internal class RPCHandlerPatch
{
    public static bool Prefix(PlayerControl __instance, [HarmonyArgument(0)] byte callId, [HarmonyArgument(1)] MessageReader reader)
    {
        var rpcType = (RpcCalls)callId;
        MessageReader subReader = MessageReader.Get(reader);
        if (rpcType == RpcCalls.SendChat)
        {
            var text = subReader.ReadString();
            Main.Logger.LogInfo($"{Main.PlayerNames[__instance.PlayerId]}:{text}");
            var canceled = ChatCommands.OnReceiveChat(__instance, text);
            if (!canceled)
            {
                ChatCommands.SendChatHistory();
                return false;
            }
            ChatCommands.ChatHistory.Add(new ChatMessage(__instance, text));

            if (ChatCommands.ChatHistory.Count > 20)
            {
                ChatCommands.ChatHistory.RemoveAt(0);
            }
        }
        return true;
    }
}

[HarmonyPatch(typeof(ChatController), nameof(ChatController.SendChat))]
internal class SendChatPatch
{
    public static bool Prefix(ChatController __instance)
    {
        var run = ChatCommands.OnReceiveChat(PlayerControl.LocalPlayer, __instance.freeChatField.textArea.text);
        __instance.freeChatField.textArea.characterLimit = 1200;
        if (run)
        {
            ChatCommands.ChatHistory.Add(new ChatMessage(PlayerControl.LocalPlayer, __instance.freeChatField.textArea.text));

            if (ChatCommands.ChatHistory.Count > 20)
            {
                ChatCommands.ChatHistory.RemoveAt(0);
            }
            PlayerControl.LocalPlayer.SendChatMessageToAll(__instance.freeChatField.textArea.text, Main.PlayerNames[PlayerControl.LocalPlayer.PlayerId]);
        }
        __instance.timeSinceLastMessage = 3f;
        __instance.freeChatField.textArea.SetText("");
        return false;
    }
}

public class ChatMessage
{
    public PlayerControl Sender;
    public string Message;
    public ChatMessage(PlayerControl sender, string message)
    {
        Sender = sender;
        Message = message;
    }
}

public static class ChatCommands
{
    public static List<ChatMessage> ChatHistory = [];

    public static void SendChatHistory()
    {
        if (ChatHistory.Count == 20) foreach (var message in ChatHistory)
        {
            message.Sender.SendChatMessageToAll(message.Message, Main.PlayerNames[message.Sender.PlayerId]);   
        }
        else
        {
            for (int i = 0; i < 20 - ChatHistory.Count; i++)
            {
                PlayerControl.LocalPlayer.SendChatMessageToAll("placeholder");
            }

            foreach (var message in ChatHistory)
            {
                message.Sender.SendChatMessageToAll(message.Message, Main.PlayerNames[message.Sender.PlayerId]);   
            }
        }
    }
    
    public static bool OnReceiveChat(PlayerControl sender, string message)
    {
        string[] args = message.Trim().Split(' ');
        
        bool send = true;

        if (Main.CustomRoles.ContainsKey(sender.PlayerId) && AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Started)
        {
            var r = Main.CustomRoles[sender.PlayerId];
            var b = r.OnSendChat(sender, message);
            
            if (Main.Modifiers.ContainsKey(sender.PlayerId)) foreach (var modifier in Main.Modifiers[sender.PlayerId])
            {
                var c = modifier.OnSendChat(sender, message);
                if (b && !c) b = false;
            }
            
            if (!b) send = false;
        }

        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (Main.CustomRoles.ContainsKey(player.PlayerId) && AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Started)
            {
                var r = Main.CustomRoles[player.PlayerId];
                var b = r.OnSendChatAsSpect(sender, message);
                
                if (Main.Modifiers.ContainsKey(player.PlayerId)) foreach (var modifier in Main.Modifiers[player.PlayerId])
                {
                    var c = modifier.OnSendChatAsSpect(sender, message);
                    if (b && !c) b = false;
                }
                
                if (!b) send = false;
            }
        }
        
        switch (args[0])
        {
            case "/sweep":
                if (sender.AmOwner || sender.IsPlayerDeveloper())
                {
                    SendChatHistory();
                    send = false;
                }
                break;
            case "/bt":
                if (sender.CanIGuess()) sender.TryGuess(args);
                send = false;
                break;
            case "/color":
                if (AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Joined)
                {
                    var subArgs = args.Length < 2 ? "" : args[1];
                    var color = Utils.MsgToColor(subArgs, true);
                    if (color == byte.MaxValue)
                    {
                        sender.SendChatMessage("Could not set your color");
                        break;
                    }
                    sender.RpcSetColor(color);
                    sender.SendChatMessage("Your color was successfully set.");
                }
                break;
            case "/rn":
            case "/rename":
            case "/name":
                if (AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Joined)
                {
                    var subArgs = message.Substring(args[0].Length + 1);
                    if (subArgs == "")
                    {
                        sender.SendChatMessage("Could not set your name");
                        break;
                    }
                    Main.PlayerNames[sender.PlayerId] = subArgs;
                    string n = "";
                    PlayerControlCheckNamePatch.Postfix(sender, ref n);
                    sender.SendChatMessage("Your name was successfully set.");
                }
                break;
            case "/ban":
                if (sender.AmOwner || sender.IsPlayerModerator())
                {
                    if (int.TryParse(args[1], out int playerId))
                    {
                        var player = Utils.GetPlayerById(playerId);
                        ListManager.BanList.Add(player.FriendCode);
                        ListManager.Save();
                        AmongUsClient.Instance.KickPlayer(player.Data.OwnerId, true);
                    }
                }
                break;
            case "/addvip":
                if (sender.AmOwner)
                {
                    if (int.TryParse(args[1], out int playerId))
                    {
                        var player = Utils.GetPlayerById(playerId);
                        ListManager.VipList.Add(player.FriendCode);
                        var n = Main.PlayerNames[player.PlayerId];
                        PlayerControlCheckNamePatch.Postfix(player, ref n);
                        ListManager.Save();
                    }
                }
                break;
            case "/addmod":
                if (sender.AmOwner)
                {
                    if (int.TryParse(args[1], out int playerId))
                    {
                        var player = Utils.GetPlayerById(playerId);
                        ListManager.ModList.Add(player.FriendCode);
                        var n = Main.PlayerNames[player.PlayerId];
                        PlayerControlCheckNamePatch.Postfix(player, ref n);
                        ListManager.Save();
                    }
                }
                break;
            case "/kcount":
            case "/kc":
                if (Options.EnableKcount.Value && AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Started)
                {
                    var numImps = 0;
                    var numNKs = 0;
                    var numNNKs = 0;
                    var numCoven = 0;
                    var numCrew = 0;

                    foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => !x.Data.IsDead))
                    {
                        if (player.IsPlayerImpostor()) numImps++;
                        if (player.IsPlayerCrewmate()) numCrew++;
                        if (player.IsPlayerCoven()) numCoven++;
                        if (player.IsPlayerNeutral())
                        {
                            if (Main.CustomRoles[player.PlayerId].Category == RoleCategories.NeutralKilling) numNKs++;
                            else numNNKs++;
                        }
                    }

                    string s = "";
                    s += $"{numImps} <color=#ff1919><b>Impostors</b></color> remaining";
                    s += "\n";
                    s += $"{numNKs} <color=#808080><b>Neutral Killers</b></color> remaining";
                    s += "\n";
                    s += $"{numNNKs} <color=#BFA834><b>Neutral Non-Killers</b></color> remaining";
                    s += "\n";
                    s += $"{numCoven} <color=#A634BF><b>Coven</b></color> remaining";
                    s += "\n";
                    s += $"{numCrew} <color=#00ffff><b>Crewmates</b></color> remaining";
                    
                    sender.SendChatMessageToAll(s, "Players Remaining");
                }
                break;
            case "/id":
                var idstr = "";
                foreach (var player in PlayerControl.AllPlayerControls)
                {
                    idstr += $"{player.PlayerId} - {Main.PlayerNames[player.PlayerId]}\n";
                }
                sender.SendChatMessage(idstr);
                break;
            case "/say":
                if (Options.AllowSayCommand.Value && (sender.IsPlayerModerator() || sender.AmOwner || sender.IsPlayerDeveloper()))
                {
                    var saystr = $"<size=75%><i>Message from {Main.PlayerNames[sender.PlayerId]}</size></i>";
                    var subargs = args[new Range(1, args.Length)];
                    var saymsg = "";
                    foreach (var arg in subargs)
                    {
                        saymsg += arg;
                        saymsg += " ";
                    }
                    foreach (var player in PlayerControl.AllPlayerControls)
                    {
                        player.SendChatMessage(saymsg, title: saystr);
                    }
                }
                break;
            case "/start":
                if (Options.AllowStartCommand.Value && (sender.IsPlayerModerator() || sender.AmOwner))
                {
                    GameStartManagerPatch.startButton.ReceiveClickDown();
                }
                break;
            case "/m":
                if (Main.CustomRoles.ContainsKey(sender.PlayerId)) sender.SendChatMessage(Main.CustomRoles[sender.PlayerId].LongDescription, Main.CustomRoles[sender.PlayerId].RoleName);
                else sender.SendChatMessage("You do not have a custom role assigned.");
                break;
            case "/r":
                string en = "";
                string db = "";
                bool enfirst = true;
                bool dbfirst = true;
                foreach (var role in Main.AllRoles)
                {
                    if (args[1].ToLower() == role.Key.ToLower())
                    {
                        sender.SendChatMessage(role.Value.LongDescription, role.Key);
                        break;
                    }
                    if (role.Value.Enabled)
                    {
                        if (!enfirst) en += ", ";
                        else enfirst = false;
                        en += $"<b><color={role.Value.RoleColor}>{role.Value.RoleName}</color></b>";
                    }
                    else
                    {
                        if (!dbfirst) db += ", ";
                        else dbfirst = false;
                        db += $"<i>{role.Value.RoleName}</i>";
                    }
                }

                en.TrimEnd();
                
                if (en.Length > 0)
                {
                    if (args[1].ToLower() == "d" || args[1].ToLower() == "disabled") sender.SendChatMessage(db, "<color=#ff0000>Disabled Roles</color>");
                    else sender.SendChatMessage(en, "<color=#00ff00>Enabled Roles</color>");
                }
                
                break;
        }
        
        return send;
    }
}