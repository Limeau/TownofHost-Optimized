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

        if (args[0] == "/h" || args[0] == "/help")
        {
            var stringlobby = "";
            foreach (var command in Main.ChatCommands)
            {
                stringlobby += $"\n<b>{command.Command}</b> - {command.Description}";
            }
            sender.SendChatMessage(stringlobby, "All Chat Commands");
        }

        foreach (var command in Main.ChatCommands)
        {
            if (args[0] == command.Command || command.Aliases.Contains(args[0]))
            {
                send = command.Send;
                command.Callback.Invoke(sender, message);
            }
        }
        
        return send;
    }
}