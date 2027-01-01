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
            PlayerControl.LocalPlayer.SendChatMessage(__instance.freeChatField.textArea.text, Main.PlayerNames[PlayerControl.LocalPlayer.PlayerId], toAll: true);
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
    public static int ActiveTriviaQuestionId = 0;
    public static void SendChatHistory()
    {
        if (ChatHistory.Count == 20) foreach (var message in ChatHistory)
        {
            message.Sender.SendChatMessage(message.Message, Main.PlayerNames[message.Sender.PlayerId], toAll: true);   
        }
        else
        {
            for (int i = 0; i < 20 - ChatHistory.Count; i++)
            {
                PlayerControl.LocalPlayer.SendChatMessage("placeholder", toAll: true);
            }

            foreach (var message in ChatHistory)
            {
                message.Sender.SendChatMessage(message.Message, Main.PlayerNames[message.Sender.PlayerId], toAll: true);   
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
            case "/trivia":
                if (ActiveTriviaQuestionId != 0) sender.SendChatMessage("Don't interrupt me! I already gave you a question, try answering that first!");
                ActiveTriviaQuestionId = new System.Random().Next(1, Utils.TriviaList.Count);
                sender.SendChatMessage($"<b>Trivia has begun! Here is the question:</b>\nUse /answer [answer] to try and answer the question.\n\n{Utils.TriviaList[ActiveTriviaQuestionId]}", toAll: true);
                break;
            case "/answer":
                var subArgstrivia = message.Substring(args[0].Length + 1);
                if (subArgstrivia.ToLower() == Utils.GetTriviaAnswer(ActiveTriviaQuestionId))
                {
                    sender.SendChatMessage($"Correct! The correct answer was <b>{subArgstrivia}</b>", toAll: true);
                    ActiveTriviaQuestionId = 0;
                }
                else if (ActiveTriviaQuestionId != 0) sender.SendChatMessage("Incorrect!");
                break;
            case "/t":
                var subArgstemp = message.Substring(args[0].Length + 1);
                if (subArgstemp == "")
                {
                    sender.SendChatMessage("Please specify the template you want to see");
                    break;
                }
                TemplateManager.SendTemplate(subArgstemp, sender.PlayerId);
                break;
            case "/bt":
                if (sender.CanIGuess()) sender.TryGuess(args);
                send = false;
                break;
            case "/cor":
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
                    var ht = OnPlayerJoinedPatch.NameLobbyString(sender);
                    sender.RpcSetNameToAll(ht);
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
                    var ht = OnPlayerJoinedPatch.NameLobbyString(sender);
                    sender.RpcSetNameToAll(ht);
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
                        sender.SendChatMessage($"Banned {Main.PlayerNames[player.PlayerId]}", toAll: true);
                        AmongUsClient.Instance.KickPlayer(player.Data.OwnerId, true);
                    }
                }
                break;
            case "/kick":
                if (sender.AmOwner || sender.IsPlayerModerator())
                {
                    if (int.TryParse(args[1], out int playerId))
                    {
                        var player = Utils.GetPlayerById(playerId);
                        sender.SendChatMessage($"Kicked {Main.PlayerNames[player.PlayerId]}", toAll: true);
                        AmongUsClient.Instance.KickPlayer(player.Data.OwnerId, false);
                    }
                }
                break;
            case "/dump":
                if (sender.AmOwner) Utils.DumpLog();
                break;
            case "/vip":
            case "/addvip":
                if (sender.AmOwner)
                {
                    if (int.TryParse(args[1], out int playerId))
                    {
                        var player = Utils.GetPlayerById(playerId);
                        ListManager.VipList.Add(player.FriendCode);
                        var ht = OnPlayerJoinedPatch.NameLobbyString(sender);
                        sender.RpcSetNameToAll(ht);  
                        ListManager.Save();
                        sender.SendChatMessage($"Added VIP to {Main.PlayerNames[player.PlayerId]}");
                    }
                }
                break;
            case "/mod":
            case "/addmod":
                if (sender.AmOwner)
                {
                    if (int.TryParse(args[1], out int playerId))
                    {
                        var player = Utils.GetPlayerById(playerId);
                        ListManager.ModList.Add(player.FriendCode);
                        var ht = OnPlayerJoinedPatch.NameLobbyString(sender);
                        sender.RpcSetNameToAll(ht);
                        ListManager.Save();
                        sender.SendChatMessage($"Added Moderator to {Main.PlayerNames[player.PlayerId]}");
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
                    
                    sender.SendChatMessage(s, "Players Remaining", toAll: true);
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
            case "/s":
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
                    PlayerControl.AllPlayerControls.ToArray().FirstOrDefault(x => !x.Data.IsDead).SendChatMessage(saymsg, title: saystr, toAll: true);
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
                bool isDesc = false;
                foreach (var role in Main.AllRoles)
                {
                    if (args.Length > 1 && args[1].ToLower() == role.Key.ToLower())
                    {
                        sender.SendChatMessage(role.Value.LongDescription, $"<color={role.Value.RoleColor}>{role.Value.RoleName}</color>");
                        isDesc = true;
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

                if (isDesc) break;
                
                en.TrimEnd();
                
                if (args.Length > 1 && (args[1].ToLower() == "d" || args[1].ToLower() == "disabled")) sender.SendChatMessage(db, "<color=#ff0000>Disabled Roles</color>");
                else sender.SendChatMessage(en, "<color=#00ff00>Enabled Roles</color>");
                break;
            
            case "/h":
            case "/help":
                var stringlobby = "";
                stringlobby += "\n<b>/t [template]</b> - View a template made by the Host (Any time)\n";
                stringlobby += "\n<b>/color [color]</b> - Set your color (Lobby only)\n";
                stringlobby += "\n<b>/rn [name]</b> - Set your name (Lobby only)\n";
                stringlobby += "\n<b>/ban [playerId]</b> - Ban a player (Moderator/Host only)\n";
                stringlobby += "\n<b>/kick [playerId]</b> - Kick a player (Moderator/Host only)\n";
                stringlobby += "\n<b>/addvip [playerId]</b> - Add VIP to a player (Host only)\n";
                stringlobby += "\n<b>/addmod [playerId]</b> - Add Moderator to a player (Host only)\n";
                stringlobby += "\n<b>/start</b> - Start the game (Moderator/Host only)\n";
                stringlobby += "\n<b>/trivia</b> - Start a round of trivia (Answer with /answer [answer]\n";

                var stringggame = "";
                stringggame += "\n<b>/kcount</b> - Find the # of killers remaining (In-Game)\n";
                stringggame += "\n<b>/id</b> - Find the player IDs of each player\n";
                stringggame += "\n<b>/say</b> - Say something to everyone (Moderator/Host only)\n";
                stringggame += "\n<b>/bt</b> [playerId] [role] - Guess a player (In game only - can only be used by roles that can guess)\n";
                stringggame += "\n<b>/m</b> - See the description of your role (In-Game)\n";
                stringggame += "\n<b>/r</b> - See enabled roles\n";
                stringggame += "\n<b>/r d</b> - See disabled roles\n";
                stringggame += "\n<b>/r [role]</b> - See the description of a role\n";
                stringggame += "\n<b>/dump</b> - Dump logs into your TOHO folder\n";
                sender.SendChatMessage(stringlobby, "Lobby Commands");
                sender.SendChatMessage(stringggame, "In-Game Commands");
                break;
        }
        
        return send;
    }
}