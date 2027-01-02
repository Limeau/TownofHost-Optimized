using System;
using System.Collections.Generic;
using System.Linq;
using InnerNet;
using TOHO;
using TOHO.Modules;
using UnityEngine.Events;

public class ChatCommand
{
    public string Command;
    public List<string> Aliases = [];
    public string Description;
    public bool Send;
    public UnityAction<PlayerControl, string> Callback;
    public ChatCommand(string command, string description, UnityAction<PlayerControl, string> callback, bool send = true, List<string> aliases = null)
    {
        Command = command;
        Description = description;
        Callback = callback;
        Send = send;
        if (aliases != null) Aliases = aliases;
    }
}
public static class ChatCommandManager
{
    public static int ActiveTriviaQuestionId = 0;
    public static void SetupChatCommands()
    {
        Main.ChatCommands.Add(new ChatCommand("/trivia", "Start a round of trivia (Answer with /answer [answer])", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => StartTrivia(sender, message))));
        Main.ChatCommands.Add(new ChatCommand("/answer", "Answer an ongoing round of trivia", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => AnswerTrivia(sender, message))));
        Main.ChatCommands.Add(new ChatCommand("/t", "View a template made by the Host (Any time)", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => SendTemplate(sender, message))));
        Main.ChatCommands.Add(new ChatCommand("/color", "Set your color (Lobby only)", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => SetColor(sender, message)), aliases: ["/cor"]));
        Main.ChatCommands.Add(new ChatCommand("/rn", "Set your name (Lobby only)", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => SetRename(sender, message)), aliases: ["/rename, /name"]));
        Main.ChatCommands.Add(new ChatCommand("/ban", "Ban a player (Moderator/Host only)", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => BanCommand(sender, message))));
        Main.ChatCommands.Add(new ChatCommand("/kick", "Kick a player (Moderator/Host only)", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => KickCommand(sender, message))));
        Main.ChatCommands.Add(new ChatCommand("/dump", "Dump logs into your TOHO folder", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => DumpCommand(sender, message))));
        Main.ChatCommands.Add(new ChatCommand("/vip", "Add VIP to a player (Host only)", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => AddVip(sender, message)), aliases: ["/addvip"]));
        Main.ChatCommands.Add(new ChatCommand("/mod", "Add Moderator to a player (Host only)", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => AddModerator(sender, message)), aliases: ["/addmod"]));
        Main.ChatCommands.Add(new ChatCommand("/kcount", "Find the # of killers remaining (In-Game)", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => KcountCommand(sender, message)), aliases: ["/kc"]));
        Main.ChatCommands.Add(new ChatCommand("/id", "Find the player IDs of each player", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => IdCommand(sender, message)))); 
        Main.ChatCommands.Add(new ChatCommand("/say", "Say something to everyone (Moderator/Host only)", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => SayCommand(sender, message)), aliases: ["/s"]));
        Main.ChatCommands.Add(new ChatCommand("/start", "Start the game (Moderator/Host only)", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => StartCommand(sender, message))));
        Main.ChatCommands.Add(new ChatCommand("/m", "See the description of your role (In-Game)", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => MCommand(sender, message))));
        Main.ChatCommands.Add(new ChatCommand("/r", "See enabled roles (/r d to see disabled roles) (/r [role] to see a specific role description)", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => RCommand(sender, message))));
        Main.ChatCommands.Add(new ChatCommand("/gm", "See active game mode, or all game modes if it is Standard", (UnityAction<PlayerControl, string>)((PlayerControl sender, string message) => GmCommand(sender, message))));
        
        Main.ChatCommands.Add(new ChatCommand("/bt", "Guess a player's role", (UnityAction<PlayerControl, string>)(
            (PlayerControl sender, string message) =>
            {
                string[] args = message.Trim().Split(' ');
                sender.TryGuess(args);
            })));
    }

    public static void StartTrivia(PlayerControl sender, string message)
    {
        if (ActiveTriviaQuestionId != 0) sender.SendChatMessage("Don't interrupt me! I already gave you a question, try answering that first!");
        ActiveTriviaQuestionId = new System.Random().Next(1, Utils.TriviaList.Count);
        sender.SendChatMessage($"<b>Trivia has begun! Here is the question:</b>\nUse /answer [answer] to try and answer the question.\n\n{Utils.TriviaList[ActiveTriviaQuestionId]}", toAll: true);
    }
    public static void AnswerTrivia(PlayerControl sender, string message)
    {
        string[] args = message.Trim().Split(' ');
        var subArgstrivia = message.Substring(args[0].Length + 1);
        if (subArgstrivia.ToLower() == Utils.GetTriviaAnswer(ActiveTriviaQuestionId))
        {
            sender.SendChatMessage($"Correct! The correct answer was <b>{subArgstrivia}</b>", toAll: true);
            ActiveTriviaQuestionId = 0;
        }
        else if (ActiveTriviaQuestionId != 0) sender.SendChatMessage("Incorrect!");
    }

    public static void SendTemplate(PlayerControl sender, string message)
    {
        string[] args = message.Trim().Split(' ');
        var subArgstemp = message.Substring(args[0].Length + 1);
        if (subArgstemp == "") sender.SendChatMessage("Please specify the template you want to see");
        else TemplateManager.SendTemplate(subArgstemp, sender.PlayerId);
    }

    public static void SetColor(PlayerControl sender, string message)
    {
        string[] args = message.Trim().Split(' ');
        if (AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Joined)
        {
            var subArgs = args.Length < 2 ? "" : args[1];
            var color = Utils.MsgToColor(subArgs, true);
            if (color == byte.MaxValue)
            {
                sender.SendChatMessage("Could not set your color");
                return;
            }
            sender.RpcSetColor(color);
            var ht = OnPlayerJoinedPatch.NameLobbyString(sender);
            sender.RpcSetNameToAll(ht);
            sender.SendChatMessage("Your color was successfully set.");
        }
    }
    
    public static void SetRename(PlayerControl sender, string message)
    {
        string[] args = message.Trim().Split(' ');
        if (AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Joined)
        {
            var subArgs = message.Substring(args[0].Length + 1);
            if (subArgs == "")
            {
                sender.SendChatMessage("Could not set your name");
                return;
            }
            Main.PlayerNames[sender.PlayerId] = subArgs;
            var ht = OnPlayerJoinedPatch.NameLobbyString(sender);
            sender.RpcSetNameToAll(ht);
            sender.SendChatMessage("Your name was successfully set.");
        }
    }

    public static void BanCommand(PlayerControl sender, string message)
    {
        string[] args = message.Trim().Split(' ');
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
    }
    
    public static void KickCommand(PlayerControl sender, string message)
    {
        string[] args = message.Trim().Split(' ');
        if (sender.AmOwner || sender.IsPlayerModerator())
        {
            if (int.TryParse(args[1], out int playerId))
            {
                var player = Utils.GetPlayerById(playerId);
                sender.SendChatMessage($"Kicked {Main.PlayerNames[player.PlayerId]}", toAll: true);
                AmongUsClient.Instance.KickPlayer(player.Data.OwnerId, false);
            }
        }
    }

    public static void DumpCommand(PlayerControl sender, string message)
    {
        if (sender.AmOwner) Utils.DumpLog();
    }

    public static void AddVip(PlayerControl sender, string message)
    {
        string[] args = message.Trim().Split(' ');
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
    }
    
    public static void AddModerator(PlayerControl sender, string message)
    {
        string[] args = message.Trim().Split(' ');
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
    }

    public static void KcountCommand(PlayerControl sender, string message)
    {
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
    }

    public static void IdCommand(PlayerControl sender, string message)
    {
        var idstr = "";
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            idstr += $"{player.PlayerId} - {Main.PlayerNames[player.PlayerId]}\n";
        }
        sender.SendChatMessage(idstr);
    }

    public static void SayCommand(PlayerControl sender, string message)
    {
        string[] args = message.Trim().Split(' ');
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
    }

    public static void StartCommand(PlayerControl sender, string message)
    {
        if (Options.AllowStartCommand.Value && (sender.IsPlayerModerator() || sender.AmOwner))
        {
            GameStartManagerPatch.startButton.ReceiveClickDown();
        }
    }

    public static void MCommand(PlayerControl sender, string message)
    {
        if (Main.CustomRoles.ContainsKey(sender.PlayerId))
        {
            var role = Main.CustomRoles[sender.PlayerId];
            sender.SendChatMessage(role.LongDescription, $"<color={role.RoleColor}>{role.RoleName}</color> (<color={role.GetCustomRoleTeamFromRole().GetTeamColor()}>{role.GetCustomRoleTeamFromRole()}</color>)");
        }
        else sender.SendChatMessage("You do not have a custom role assigned.");
    }

    public static void RCommand(PlayerControl sender, string message)
    {
        string[] args = message.Trim().Split(' ');
        string en = "";
        string db = "";
        bool enfirst = true;
        bool dbfirst = true;
        bool isDesc = false;
        foreach (var role in Main.AllRoles)
        {
            if (args.Length > 1 && args[1].ToLower() == role.Key.ToLower())
            {
                sender.SendChatMessage(role.Value.LongDescription, $"<color={role.Value.RoleColor}>{role.Value.RoleName}</color> (<color={role.Value.GetCustomRoleTeamFromRole().GetTeamColor()}>{role.Value.GetCustomRoleTeamFromRole()}</color>)");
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

        if (isDesc) return;
                
        if (args.Length > 1 && (args[1].ToLower() == "d" || args[1].ToLower() == "disabled")) sender.SendChatMessage(db, "<color=#ff0000>Disabled Roles</color>");
        else sender.SendChatMessage(en, "<color=#00ff00>Enabled Roles</color>");
    }
    
    public static void GmCommand(PlayerControl sender, string message)
    {
        string[] args = message.Trim().Split(' ');
        string db = "";
        bool dbfirst = true;
        bool isDesc = false;

        string subargs = "";
        if (args.Length > 1) subargs = message.Substring(args[0].Length + 1);

        foreach (var gm in Main.InstalledGameModes)
        {
            if (Main.GetActiveGameMode() == gm || args.Length > 1 && subargs.ToLower() == gm.Name.ToLower())
            {
                sender.SendChatMessage(gm.Instructions, $"<color={Utils.ColorToHex(gm.Color)}>{gm.Name}</color>");
                isDesc = true;
                break;
            }
            if (!dbfirst) db += "\n";
            else dbfirst = false;
            db += $"<color={Utils.ColorToHex(gm.Color)}><b>{gm.Name}</color></b> - {gm.Description}";
        }

        if (isDesc) return;
        
        sender.SendChatMessage(db, $"<color={Utils.ColorToHex(Main.CustomizeableModColor)}>Installed Game Modes</color>");
    }
}