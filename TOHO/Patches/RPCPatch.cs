using System;
using AmongUs.GameOptions;
using Hazel;
using TOHO;
using HarmonyLib;
using UnityEngine;

[HarmonyPatch(typeof(PlayerControl), nameof(PlayerControl.HandleRpc))]
internal class RPCHandlerPatch
{
    public static bool Prefix(PlayerControl __instance, [HarmonyArgument(0)] byte callId, [HarmonyArgument(1)] MessageReader reader)
    {
        if (!__instance.AmOwner && !Enum.IsDefined(typeof(RpcCalls), callId))
        {
            AmongUsClient.Instance.KickPlayer(__instance.OwnerId, false);
            Main.Logger.LogInfo($"Kicked a player {__instance?.Data.PlayerName} because they have a different mod installed");
            Utils.SendInfoInGame($"Kicked a player because they have a different mod installed", textColor: new Color32(190, 100, 0, byte.MaxValue), sound: 1);
            return false;
        }

        if ((RpcCalls)callId == RpcCalls.SendChat)
        {
            MessageReader subReader = MessageReader.Get(reader);
            var text = subReader.ReadString();
            Main.Logger.LogInfo($"{Main.PlayerNames[__instance.PlayerId] ?? __instance.PlayerId.ToString()}:{text}");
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
    public static void Postfix(PlayerControl __instance, [HarmonyArgument(0)] byte callId, [HarmonyArgument(1)] MessageReader reader)
    {
        var rpcType = (RpcCalls)callId;

        if (rpcType == RpcCalls.CheckVanish)
        {
            if (PlayerControlPatch.CmdCheckVanish_Prefix(__instance)) return;
            
            if (__instance.AmOwner)
            {
                try
                {
                    HudManager.Instance.AbilityButton.SetFromSettings(__instance.Data.Role.Ability);
                }
                catch { }
                __instance.RpcResetAbilityCooldown();
                return;
            }

            var sender = CustomRpcSender.Create($"Cancel vanish", SendOption.Reliable);
            sender.StartMessage(__instance.OwnerId);

            sender.StartRpc(__instance.NetId, RpcCalls.SetRole)
                .Write((ushort)RoleTypes.Phantom)
                .Write(true)
                .EndRpc();

            sender.StartRpc(__instance.NetId, RpcCalls.ProtectPlayer)
                .WriteNetObject(__instance)
                .Write(0)
                .EndRpc();

            sender.EndMessage();
            sender.SendMessage();
        }
    }
}