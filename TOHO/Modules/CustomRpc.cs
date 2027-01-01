using AmongUs.GameOptions;
using Hazel;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using InnerNet;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;

namespace TOHO;

public class CustomRpcSender
{
    public MessageWriter stream;
    public readonly string name;
    public readonly SendOption sendOption;
    public bool isUnsafe;
    public delegate void onSendDelegateType();
    public onSendDelegateType onSendDelegate;

    public State CurrentState
    {
        get { return currentState; }
        set
        {
            if (isUnsafe) currentState = value;
        }
    }
    private State currentState = State.BeforeInit;

    //0~: targetClientId (GameDataTo)
    //-1: 全プレイヤー (GameData)
    //-2: 未設定
    private int currentRpcTarget;

    private CustomRpcSender() { }
    public CustomRpcSender(string name, SendOption sendOption, bool isUnsafe)
    {
        stream = MessageWriter.Get(sendOption);

        this.name = name;
        this.sendOption = sendOption;
        this.isUnsafe = isUnsafe;
        this.currentRpcTarget = -2;

        currentState = State.Ready;
    }
    public static CustomRpcSender Create(string name = "No Name Sender", SendOption sendOption = SendOption.None, bool isUnsafe = false)
    {
        return new CustomRpcSender(name, sendOption, isUnsafe);
    }

    #region Start/End Message
    public CustomRpcSender StartMessage(int targetClientId = -1)
    {
        if (currentState != State.Ready)
        {
            if (!isUnsafe)
            {
                throw new InvalidOperationException();
            }
        }

        if (targetClientId < 0)
        {
            // 全員に対するRPC
            stream.StartMessage(5);
            stream.Write(AmongUsClient.Instance.GameId);
        }
        else
        {
            // 特定のクライアントに対するRPC (Desync)
            stream.StartMessage(6);
            stream.Write(AmongUsClient.Instance.GameId);
            stream.WritePacked(targetClientId);
        }

        currentRpcTarget = targetClientId;
        currentState = State.InRootMessage;
        return this;
    }
    public CustomRpcSender EndMessage()
    {
        if (currentState != State.InRootMessage)
        {
            if (!isUnsafe) throw new InvalidOperationException();
        }
        stream.EndMessage();

        currentRpcTarget = -2;
        currentState = State.Ready;
        return this;
    }
    #endregion
    #region Start/End Rpc
    public CustomRpcSender StartRpc(uint targetNetId, RpcCalls rpcCall)
        => StartRpc(targetNetId, (byte)rpcCall);
    public CustomRpcSender StartRpc(
        uint targetNetId,
        byte callId)
    {
        if (currentState != State.InRootMessage)
        {
            if (!isUnsafe) throw new InvalidOperationException();
        }

        stream.StartMessage(2);
        stream.WritePacked(targetNetId);
        stream.Write(callId);

        currentState = State.InRpc;
        return this;
    }
    public CustomRpcSender EndRpc()
    {
        if (currentState != State.InRpc)
        {
            if (!isUnsafe) throw new InvalidOperationException();
        }

        stream.EndMessage();
        currentState = State.InRootMessage;
        return this;
    }
    #endregion
    public CustomRpcSender AutoStartRpc(
        uint targetNetId,
        byte callId,
        int targetClientId = -1)
    {
        if (targetClientId == -2) targetClientId = -1;
        if (currentState is not State.Ready and not State.InRootMessage)
        {
            if (!isUnsafe) new InvalidOperationException();
        }
        if (currentRpcTarget != targetClientId)
        {
            //StartMessage処理
            if (currentState == State.InRootMessage) this.EndMessage();
            this.StartMessage(targetClientId);
        }
        this.StartRpc(targetNetId, callId);

        return this;
    }
    public void SendMessage(bool dispose = false)
    {
        if (currentState == State.InRootMessage) this.EndMessage();
        if (currentState != State.Ready)
        {
            if (!isUnsafe) throw new InvalidOperationException();
        }

        if (!dispose)
        {
            AmongUsClient.Instance.SendOrDisconnect(stream);
            onSendDelegate?.Invoke();
        }
        currentState = State.Finished;
        stream.Recycle();
    }

    public int Length => stream.Length;

    // Write
    #region PublicWriteMethods
    public CustomRpcSender Write(float val) => Write(w => w.Write(val));
    public CustomRpcSender Write(string val) => Write(w => w.Write(val));
    public CustomRpcSender Write(ulong val) => Write(w => w.Write(val));
    public CustomRpcSender Write(int val) => Write(w => w.Write(val));
    public CustomRpcSender Write(uint val) => Write(w => w.Write(val));
    public CustomRpcSender Write(ushort val) => Write(w => w.Write(val));
    public CustomRpcSender Write(byte val) => Write(w => w.Write(val));
    public CustomRpcSender Write(sbyte val) => Write(w => w.Write(val));
    public CustomRpcSender Write(bool val) => Write(w => w.Write(val));
    public CustomRpcSender Write(Il2CppStructArray<byte> bytes) => Write(w => w.Write(bytes));
    public CustomRpcSender Write(Il2CppStructArray<byte> bytes, int offset, int length) => Write(w => w.Write(bytes, offset, length));
    public CustomRpcSender WriteBytesAndSize(Il2CppStructArray<byte> bytes) => Write(w => w.WriteBytesAndSize(bytes));
    public CustomRpcSender WritePacked(int val) => Write(w => w.WritePacked(val));
    public CustomRpcSender WritePacked(uint val) => Write(w => w.WritePacked(val));
    public CustomRpcSender WriteNetObject(InnerNetObject obj) => Write(w => w.WriteNetObject(obj));
    public CustomRpcSender WriteMessageType(byte val) => Write(w => w.StartMessage(val));
    public CustomRpcSender WriteEndMessage() => Write(w => w.EndMessage());
    #endregion

    private CustomRpcSender Write(Action<MessageWriter> action)
    {
        if (currentState != State.InRpc)
        {
            if (!isUnsafe) throw new InvalidOperationException();
        }
        action(stream);

        return this;
    }
    [Obfuscation(Exclude = true)]
    public enum State
    {
        BeforeInit = 0, //初期化前 何もできない
        Ready, //送信準備完了 StartMessageとSendMessageを実行可能
        InRootMessage, //StartMessage～EndMessageの間の状態 StartRpcとEndMessageを実行可能
        InRpc, //StartRpc～EndRpcの間の状態 WriteとEndRpcを実行可能
        Finished, //送信後 何もできない
    }
}
public static class CustomRpcSenderExtensions
{
    public static void RpcReportDeadBody(this CustomRpcSender sender, PlayerControl player, NetworkedPlayerInfo body)
    {
        sender.AutoStartRpc(player.NetId, (byte)RpcCalls.ReportDeadBody, player.OwnerId)
            .Write(body)
            .EndRpc();
    }

    public static void RpcTeleport(this PlayerControl player, Vector2 position)
    {
        ushort newSid = (ushort)(player.NetTransform.lastSequenceId + 8);
        MessageWriter messageWriter = AmongUsClient.Instance.StartRpcImmediately(player.NetTransform.NetId, (byte)RpcCalls.SnapTo, SendOption.Reliable);
        NetHelpers.WriteVector2(position, messageWriter);
        messageWriter.Write(newSid);
        AmongUsClient.Instance.FinishRpcImmediately(messageWriter);
    }
    
    public static void RpcSetRoleBasis(this PlayerControl player, RoleTypes role, bool setName = true, bool toAll = false)
    {
        player.roleAssigned = false;
        if (!AmongUsClient.Instance.AmHost) return;
        if (player == null) return;

        if (toAll)
        {
            player.StartCoroutine(player.CoSetRole(role, true));
            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(player.NetId, (byte)RpcCalls.SetRole, SendOption.Reliable);
            writer.Write((ushort)role);
            writer.Write(true);
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
        else if (player.AmOwner)
        {
            player.StartCoroutine(player.CoSetRole(role, true));
        }
        else
        {
            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(player.NetId, (byte)RpcCalls.SetRole, SendOption.Reliable, player.OwnerId);
            writer.Write((ushort)role);
            writer.Write(true);
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
        
        
        if (role.IsKillButton()) player.ResetKillCooldown();
        if (setName) player.SetNameWithRole();
    }
    
    public static void RpcSetName(this CustomRpcSender sender, PlayerControl player, string name, PlayerControl seer = null)
    {
        bool seerIsNull = seer == null;
        int targetClientId = seerIsNull ? -1 : seer.OwnerId;

        name = name.Replace("color=", string.Empty);
        
        if (seerIsNull || seer.AmOwner)
        {
            player.cosmetics.nameText.text = name;
            player.SetName(name);
        }
        
        sender.AutoStartRpc(player.NetId, 6, targetClientId)
            .Write(player.Data.NetId)
            .Write(name)
            .Write(false)
            .EndRpc();
        
        if (seerIsNull) Main.Logger.LogInfo($"Setting {Main.PlayerNames[player.PlayerId]}'s name to {name} for all");
        else Main.Logger.LogInfo($"Setting {Main.PlayerNames[player.PlayerId]}'s name to {name} for {Main.PlayerNames[seer.PlayerId]}");
    }
    
    public static void RpcCallEmergencyMeeting(this PlayerControl player, NetworkedPlayerInfo body = null)
    {
        var sender = CustomRpcSender.Create("MessagesToSend", SendOption.Reliable);
        bool seerIsNull = player == null;
        int targetClientId = seerIsNull ? -1 : player.OwnerId;
        sender.AutoStartRpc(player.NetId, 6, targetClientId)
            .Write(body)
            .EndRpc();
        sender.SendMessage();
    }

    public static void RpcCastVote(this PlayerControl player, byte suspectIdx)
    {
        if (!MeetingHud.Instance)
        {
            return;
        }
        if (player == null) return;
        var playerId = player.PlayerId;

        if (AmongUsClient.Instance.AmHost)
        {
            MeetingHud.Instance.CmdCastVote(playerId, suspectIdx);
        }
        else
        {
            var writer = CustomRpcSender.Create("Cast Vote", SendOption.Reliable);
            writer.AutoStartRpc(MeetingHud.Instance.NetId, (byte)RpcCalls.CastVote)
                .Write(playerId)
                .Write(suspectIdx)
                .EndRpc();
            writer.SendMessage();
        }
    }
    
    public static void RpcAddVote(this PlayerControl player, byte suspectIdx)
    {
        if (!MeetingHud.Instance)
        {
            return;
        }
        if (player == null) return;

        CheckForEndVotingPatch.CustomVoterStates.Add(new()
        {
            VoterId = player.PlayerId,
            VotedForId = suspectIdx
        });
    }
    public static void RpcSetoutfit(this PlayerControl player, NetworkedPlayerInfo.PlayerOutfit Outfit) 
    { 
        if (player == null || Outfit == null) return;
        var sender = CustomRpcSender.Create(name: $"Reset PlayerOufit for 『{player.Data.PlayerName}』");
        player.SetName(Outfit.PlayerName); 
        sender.AutoStartRpc(player.NetId, (byte)RpcCalls.SetName)
            .Write(player.Data.NetId)
            .Write(Outfit.PlayerName)
            .EndRpc();

        player.SetColor(Outfit.ColorId); 
        sender.AutoStartRpc(player.NetId, (byte)RpcCalls.SetColor)
            .Write(player.Data.NetId)
            .Write((byte)Outfit.ColorId)
            .EndRpc();

        player.SetHat(Outfit.HatId, Outfit.ColorId); 
        player.Data.DefaultOutfit.HatSequenceId += 10; 
        sender.AutoStartRpc(player.NetId, (byte)RpcCalls.SetHatStr)
            .Write(Outfit.HatId)
            .Write(player.GetNextRpcSequenceId(RpcCalls.SetHatStr))
            .EndRpc();

        player.SetSkin(Outfit.SkinId, Outfit.ColorId);
        player.Data.DefaultOutfit.SkinSequenceId += 10;
        sender.AutoStartRpc(player.NetId, (byte)RpcCalls.SetSkinStr)
            .Write(Outfit.SkinId)
            .Write(player.GetNextRpcSequenceId(RpcCalls.SetSkinStr))
            .EndRpc();

        player.SetVisor(Outfit.VisorId, Outfit.ColorId);
        player.Data.DefaultOutfit.VisorSequenceId += 10;
        sender.AutoStartRpc(player.NetId, (byte)RpcCalls.SetVisorStr)
            .Write(Outfit.VisorId)
            .Write(player.GetNextRpcSequenceId(RpcCalls.SetVisorStr))
            .EndRpc();

        player.SetPet(Outfit.PetId);
        player.Data.DefaultOutfit.PetSequenceId += 10;
        sender.AutoStartRpc(player.NetId, (byte)RpcCalls.SetPetStr)
            .Write(Outfit.PetId)
            .Write(player.GetNextRpcSequenceId(RpcCalls.SetPetStr))
            .EndRpc();

        player.SetNamePlate(Outfit.NamePlateId);
        player.Data.DefaultOutfit.NamePlateSequenceId += 10;
        sender.AutoStartRpc(player.NetId, (byte)RpcCalls.SetNamePlateStr)
            .Write(Outfit.NamePlateId)
            .Write(player.GetNextRpcSequenceId(RpcCalls.SetNamePlateStr))
            .EndRpc();

        sender.SendMessage();

        //cannot use currentoutfit type because of mushroom mixup...
        var OutfitTypeSet = player.CurrentOutfitType != PlayerOutfitType.Shapeshifted ? PlayerOutfitType.Default : PlayerOutfitType.Shapeshifted;

        player.Data.SetOutfit(OutfitTypeSet, Outfit);

        player.Data.MarkDirty();
    }

    public static void RpcSendChatMessage(this PlayerControl target, string msg, string title, bool toAll = false)
    {
        UnityAction action = (UnityAction)(() =>
        {
            if (target.AmOwner || toAll)
            {
                var tn = target.cosmetics.nameText.text;
                target.SetName(title);
                HudManager.Instance.Chat.AddChat(target, msg);
                target.SetName(tn);
                if (!toAll) return;
            }

            var writer = CustomRpcSender.Create("MessagesToSend", SendOption.Reliable);
            writer.StartMessage(toAll ? -1 : target.OwnerId);
            writer.StartRpc(target.NetId, (byte)RpcCalls.SetName)
                .Write(target.Data.NetId)
                .Write(title)
                .Write(false)
                .EndRpc();

            writer.StartRpc(target.NetId, (byte)RpcCalls.SendChat)
                .Write(msg)
                .EndRpc();

            writer.StartRpc(target.NetId, (byte)RpcCalls.SetName)
                .Write(target.Data.NetId)
                .Write(target.Data.PlayerName)
                .Write(false)
                .EndRpc();
            writer.EndMessage();
            writer.SendMessage();
        });
        Main.MessagesToSend.Add(action);
    }
}