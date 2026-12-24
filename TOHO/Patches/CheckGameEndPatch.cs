using AmongUs.GameOptions;
using BepInEx.Unity.IL2CPP.Utils.Collections;
using Hazel;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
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

        if (totalTaskCount == completedTaskCount) Utils.WinTheGame(PlayerControl.AllPlayerControls.ToArray().Where(x => x.GetCustomRoleTeam() == Custom_Team.Crewmate).ToList());
        __result = false;
        return false;
    }
}
[HarmonyPatch(typeof(LogicGameFlowNormal), nameof(LogicGameFlowNormal.CheckEndCriteria))]
class GameEndCheckerForNormal
{
    public static string WinnerSummary;
    public static string LoserSummary;
    public static Custom_Team WinnerTeam;
    public static PlayerControl MainNeutralWinner;
    public static List<string> Results = [];
    public static List<PlayerControl> Winners = [];
    public static bool IsGameEnd = false;
    public static bool Prefix()
    {
        if (!AmongUsClient.Instance.AmHost) return true;

        if (Options.NoGameEnd.Value) return false;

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
        
        if (!IsGameEnd && !crewWin && !impWin && !covWin && !nkWin && count > 1) return false;

        foreach (var kvp in Main.PlayerNames.ToArray().Where(x => x.Key.GetPlayerById() != null).ToList())
        {
            Utils.GetPlayerById(kvp.Key).RpcSetNameToAll(kvp.Value);
        }
        
        Main.Logger.LogInfo("Made it to 1");
        
        IsGameEnd = false;

        Winners.Clear();
        
        Main.Logger.LogInfo("Made it to 2");
        
        if (crewWin)
        {
            WinnerTeam = Custom_Team.Crewmate;
            MainNeutralWinner = null;
            foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
            {
                if (player.IsPlayerCrewmate()) Winners.Add(player);
            }
        }
        else if (impWin)
        {
            MainNeutralWinner = null;
            WinnerTeam = Custom_Team.Impostor;
            foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
            {
                if (player.IsPlayerImpostor()) Winners.Add(player);
            }
        }
        else if (covWin)
        {
            WinnerTeam = Custom_Team.Coven;
            MainNeutralWinner = null;
            foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
            {
                if (player.IsPlayerCoven()) Winners.Add(player);
            }
        }

        else if (nkWin)
        {
            WinnerTeam = Custom_Team.Neutral;
            foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
            {
                if (!player.Data.IsDead && player.GetCustomRole().Category == RoleCategories.NeutralKilling)
                {
                    MainNeutralWinner = player;
                    Winners.Add(player);
                }
            }
        }

        else if (count == 1)
        {
            WinnerTeam = Custom_Team.Neutral;
            foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
            {
                if (!player.Data.IsDead && player.IsPlayerNeutral())
                {
                    MainNeutralWinner = player;
                    Winners.Add(player);
                }
            }
        }
        
        Main.Logger.LogInfo("Made it to 3");

        foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
        {
            if (!player.GetCustomRole().OnEndGame(player))
            {
                Winners.Clear();
                return false;
            }
        }
        
        Main.Logger.LogInfo("Made it to 4");
        
        Results.Clear();
        
        Main.Logger.LogInfo("Made it to 5");

        foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
        {
            if (Winners.Contains(player))
            {
                var name = Main.PlayerNames[player.PlayerId];
                var crole = player.GetCustomRole();
                var grole = player.GetGhostRole();
                
                if (name == null) Main.Logger.LogInfo($"Player {player.PlayerId} name null, winner");
                if (crole == null) Main.Logger.LogInfo($"Player {player.PlayerId} custom role null, winner");
                if (grole == null) Main.Logger.LogInfo($"Player {player.PlayerId} ghost role null, winner");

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
                var name = Main.PlayerNames[player.PlayerId];
                var crole = player.GetCustomRole();
                var grole = player.GetGhostRole();
                
                if (name == null) Main.Logger.LogInfo($"Player {player.PlayerId} name null, loser");
                if (crole == null) Main.Logger.LogInfo($"Player {player.PlayerId} custom role null, loser");
                if (grole == null) Main.Logger.LogInfo($"Player {player.PlayerId} ghost role null, loser");
                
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
        
        Main.Logger.LogInfo("Made it to 6");

        WinnerSummary = "<b><color=#00ff00>Winners:</color></b>";
        LoserSummary = "<b><color=#ff0000>Losers:</color></b>";
        foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => x != null).ToList())
        {
            if (Winners.Contains(player)) WinnerSummary += $"\n<b><color={Main.CustomRoles[player.PlayerId].RoleColor}>{Main.PlayerNames[player.PlayerId]}</b> - {Main.CustomRoles[player.PlayerId].RoleName}</color>";
            else LoserSummary += $"\n<b><color={Main.CustomRoles[player.PlayerId].RoleColor}>{Main.PlayerNames[player.PlayerId]}</b> - {Main.CustomRoles[player.PlayerId].RoleName}</color>";
        }

        Main.PlayerNames.Clear();
        
        GameOptionsManager.Instance.CurrentGameOptions.SetInt(Int32OptionNames.VotingTime, GameOptionsManager.Instance.CurrentGameOptions.GetInt(Int32OptionNames.VotingTime) + ImpostorPkg.TimeThiefTime);
        
        GameManager.Instance.RpcEndGame(GameOverReason.ImpostorsByKill, false);
        
        return true;
    }
}