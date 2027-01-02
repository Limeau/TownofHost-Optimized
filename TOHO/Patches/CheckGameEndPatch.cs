using AmongUs.GameOptions;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using Hazel;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Il2CppInterop.Generator.Extensions;
using UnityEngine;

namespace TOHO;

[HarmonyPatch(typeof(GameManager), nameof(GameManager.CheckEndGameViaTasks))]
class CheckEndGameViaTasksForNormalPatch
{
    public static bool Prefix(ref bool __result)
    {
        __result = false;
        return false;
    }
}
[HarmonyPatch(typeof(GameManager), nameof(GameManager.CheckTaskCompletion))]
class CheckTaskCompletionPatch
{
    public static bool Prefix(ref bool __result)
    {
        if (Options.DisableTaskWin.Value)
        {
            __result = false;
            return false;
        }
        
        int completedTaskCount = 0;
        int totalTaskCount = 0;
        foreach (var pc in PlayerControl.AllPlayerControls)
        {
            if (!pc.Data.IsDead || !Options.GhostIgnoreTasks.Value)
            {
                completedTaskCount += pc.myTasks.ToArray().Count(x => x.IsComplete);
                totalTaskCount += pc.myTasks.ToArray().Count;
            }
        }

        var list = PlayerControl.AllPlayerControls.ToArray().Where(x => x.GetCustomRoleTeam() == Custom_Team.Crewmate).ToList();
        List<byte> listb = [];
        foreach (var pc in list) listb.Add(pc.PlayerId);
        if (totalTaskCount == completedTaskCount) Utils.WinTheGame(listb);
        __result = false;
        return false;
    }
}
[HarmonyPatch(typeof(LogicGameFlowNormal), nameof(LogicGameFlowNormal.CheckEndCriteria))]
public static class GameEndCheckerForNormal
{
    public static string WinnerSummary;
    public static string LoserSummary;
    public static PlayerControl MainNeutralWinner;
    public static List<string> Results = [];
    public static List<byte> Winners = [];
    public static bool IsGameEnd = false;
    public static bool CriticalSabotage = false;

    public static bool Prefix()
    {
        if (!AmongUsClient.Instance.AmHost) return true;

        if (Options.NoGameEnd.Value) return false;
        
        if (Main.GetActiveGameMode() == null) return PrefixNormal(); 
        return Main.GetActiveGameMode().GameEndPredicate.Invoke();
    }
    
    public static bool PrefixNormal()
    {
        foreach (ISystemType systemType2 in ShipStatus.Instance.Systems.Values)
        {
            ICriticalSabotage criticalSabotage = null;
            criticalSabotage = systemType2.TryCast<ICriticalSabotage>();
            if (criticalSabotage != null && criticalSabotage.Countdown < 0.0)
            {
                CriticalSabotage = true;
            }
        }

        var crewWin = false;
        var impWin = false;
        var covWin = false;
        var nkWin = false;
        var count = 0;
        var crewcount = 0;
        var impcount = 0;
        var neutralcount = 0;
        var nkcount = 0;
        var nnkcount = 0;
        var covcount = 0;
        foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
        {
            if (!player.Data.IsDead && Main.CustomRoles.TryGetValue(player.PlayerId, out var role))
            {
                count++;
                if (player.IsPlayerCrewmate()) crewcount++;
                if (player.IsPlayerImpostor()) impcount++;
                if (player.IsPlayerNeutral())
                {
                    if (player.GetCustomRole().Category == RoleCategories.NeutralKilling) nkcount++;
                    else nnkcount++;
                    neutralcount++;
                }
                if (player.IsPlayerCoven()) covcount++;
            }
        }

        if (impcount > (crewcount + neutralcount + covcount) && nkcount == 0 && covcount == 0) impWin = true;
        if (covcount > (crewcount + neutralcount + impcount) && nkcount == 0 && impcount == 0) covWin = true;
        if (impcount == 0 && covcount == 0 && nkcount == 0) crewWin = true;
        if (nkcount == 1 && impcount == 0 && covcount == 0 && nnkcount + crewcount <= 1) nkWin = true;
        
        if (!IsGameEnd && !CriticalSabotage && !crewWin && !impWin && !covWin && !nkWin && count > 1) return false;

        foreach (var kvp in Main.PlayerNames.ToArray().Where(x => x.Key.GetPlayerById() != null).ToList())
        {
            Utils.GetPlayerById(kvp.Key).RpcSetNameToAll(kvp.Value);
        }
        
        if (!IsGameEnd) Winners.Clear();
        
        if (!IsGameEnd && crewWin)
        {
            Main.Logger.LogInfo($"Crew win");
            MainNeutralWinner = null;
            foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
            {
                if (player.IsPlayerCrewmate()) Winners.Add(player.PlayerId);
            }
        }
        else if (!IsGameEnd && ( impWin || CriticalSabotage))
        {
            Main.Logger.LogInfo($"Imp win");
            MainNeutralWinner = null;
            foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
            {
                if (player.IsPlayerImpostor()) Winners.Add(player.PlayerId);
            }
        }
        else if (!IsGameEnd && covWin)
        {
            Main.Logger.LogInfo($"Coven win");
            MainNeutralWinner = null;
            foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
            {
                if (player.IsPlayerCoven()) Winners.Add(player.PlayerId);
            }
        }

        else if (!IsGameEnd && nkWin)
        {
            Main.Logger.LogInfo($"NK win");
            foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
            {
                if (!player.Data.IsDead && player.GetCustomRole().Category == RoleCategories.NeutralKilling)
                {
                    MainNeutralWinner = player;
                    Winners.Add(player.PlayerId);
                }
            }
        }

        else if (!IsGameEnd && count == 1)
        {
            Main.Logger.LogInfo($"Neutral win by count");
            foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
            {
                if (!player.Data.IsDead && player.IsPlayerNeutral())
                {
                    MainNeutralWinner = player;
                    Winners.Add(player.PlayerId);
                }
            }
        }
        
        if (!CriticalSabotage && !IsGameEnd) foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
        {
            if (!player.GetCustomRole().OnEndGame(player))
            {
                Winners.Clear();
                return false;
            }
        }
        
        IsGameEnd = false;
        
        Results.Clear();
        CriticalSabotage = false;
        
        foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
        {
            if (Winners.Contains(player.PlayerId))
            {
                Main.Logger.LogInfo($"Player {player.PlayerId} winner");

                var w = "<b>★ ";
                w += Main.PlayerNames[player.PlayerId];
                w += " - ";
                w += $"<color={player.GetCustomRole().RoleColor}>";
                w += player.GetCustomRole().RoleName;
                w += "</color>";
                w += " - (";
                w += $"<color={player.GetGhostRole().RoleColor}>";
                w += player.GetGhostRole().RoleName;
                w += "</color>)</b>";
                Results.Add(w);
                player.RpcSetRoleBasis(RoleTypes.ImpostorGhost, setName: false);
            }
            else 
            {
                Main.Logger.LogInfo($"Player {player.PlayerId} loser");
                
                var w = "<b>";
                w += Main.PlayerNames[player.PlayerId];
                w += " - ";
                w += $"<color={player.GetCustomRole().RoleColor}>";
                w += player.GetCustomRole().RoleName;
                w += "</color>";
                w += " - (";
                w += $"<color={player.GetGhostRole().RoleColor}>";
                w += player.GetGhostRole().RoleName;
                w += "</color>)</b>";
                Results.Add(w);
                player.RpcSetRoleBasis(RoleTypes.CrewmateGhost, setName: false);
            }
        }
        
        WinnerSummary = "<b><color=#00ff00>Winners:</color></b>";
        LoserSummary = "<b><color=#ff0000>Losers:</color></b>";
        foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
        {
            if (Winners.Contains(player.PlayerId)) WinnerSummary += $"\n<b><color={Main.CustomRoles[player.PlayerId].RoleColor}>{Main.PlayerNames[player.PlayerId]}</b> - {Main.CustomRoles[player.PlayerId].RoleName}</color>";
            else LoserSummary += $"\n<b><color={Main.CustomRoles[player.PlayerId].RoleColor}>{Main.PlayerNames[player.PlayerId]}</b> - {Main.CustomRoles[player.PlayerId].RoleName}</color>";
        }

        Main.PlayerNames.Clear();
        
        GameOptionsManager.Instance.CurrentGameOptions.SetInt(Int32OptionNames.VotingTime, GameOptionsManager.Instance.CurrentGameOptions.GetInt(Int32OptionNames.VotingTime) + ImpostorSupport.TimeThiefTime);
        
        GameManager.Instance.RpcEndGame(GameOverReason.ImpostorsByKill, false);
        
        Winners.Clear();
        
        return false;
    }
}