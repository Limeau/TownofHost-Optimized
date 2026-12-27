using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using HarmonyLib;
using InnerNet;
using TOHO;
using UnityEngine;

[HarmonyPatch(typeof(ModManager), nameof(ModManager.LateUpdate))]
class ModManagerLateUpdatePatch
{
    public static float LastMessage = 0f;
    public static void Prefix(ModManager __instance)
    {
        if (__instance == null) return;

        if (__instance.ModStamp != null)
        {
            __instance.ShowModStamp();
            var stamp = Utils.LoadSprite("TOHO.Resources.Images.ModStamp.png", 120f);
            if (stamp != null) __instance.ModStamp.sprite = stamp;
        }

        LateTask.Update(Time.deltaTime);
        
        SendMessages();
        
        if (AmongUsClient.Instance == null || AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started) return;

        foreach (var kvp in Main.CustomRoles)
        {
            var player = kvp.Key.GetPlayerById();
            if (player == null || kvp.Value == null) continue;
            kvp.Value.OnFixedUpdate(player);
        }
        
        CheckForKeybinds();
    }

    public static void SendMessages()
    {
        if (Main.MessagesToSend.Any() && Time.deltaTime + 0.5f > LastMessage)
        {
            Main.Logger.LogInfo("Logging");
            Main.MessagesToSend[0].Invoke();
            Main.MessagesToSend.RemoveAt(0);
            LastMessage = Time.deltaTime;
        }
    }
    public static void CheckForKeybinds()
    {
        // Shift + C + Enter
        if (Utils.GetKeysDown(KeyCode.Return, KeyCode.C, KeyCode.LeftShift))
        {
            HudManager.Instance.Chat.SetVisible(true);
        }
        
        // Shift + M + Enter
        if (Utils.GetKeysDown(KeyCode.LeftShift, KeyCode.M, KeyCode.Return) && AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Started)
        {
            if (MeetingHud.Instance)
            {
                List<MeetingHud.VoterState> statesList = [];
                MeetingHud.Instance.RpcVotingComplete(statesList.ToArray(), null, true, false, byte.MaxValue);
                MeetingHud.Instance.RpcClose();
            }
            else
            {
                MeetingRoomManager.Instance.AssignSelf(PlayerControl.LocalPlayer, null);
                DestroyableSingleton<HudManager>.Instance.OpenMeetingRoom(PlayerControl.LocalPlayer);
                PlayerControl.LocalPlayer.RpcStartMeeting(null);
            }
        }
        
        // Shift + E + Enter
        if (Utils.GetKeysDown(KeyCode.LeftShift, KeyCode.E, KeyCode.Return) && AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Started)
        {
            if (!PlayerControl.LocalPlayer.Data.IsDead) PlayerControl.LocalPlayer.Vaporize();
        }
        
        // Shift + L + Enter
        if (Utils.GetKeysDown(KeyCode.LeftShift, KeyCode.L, KeyCode.Return) && AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Started)
        {
            GameEndCheckerForNormal.Results.Clear();
            foreach (var player in PlayerControl.AllPlayerControls)
            {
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
                GameEndCheckerForNormal.Results.Add(w);
                Main.GhostRoles[player.PlayerId] = Main.AllRoles["Crewmate Ghost"];
                player.MurderPlayer(player);
            }

            GameEndCheckerForNormal.WinnerSummary = "<b><color=#00ff00>Winners:</color></b>";
            GameEndCheckerForNormal.LoserSummary = "<b><color=#ff0000>Losers:</color></b>";
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (GameEndCheckerForNormal.Winners.Contains(player.PlayerId)) GameEndCheckerForNormal.WinnerSummary += $"\n<b><color={Main.CustomRoles[player.PlayerId].RoleColor}>{Main.PlayerNames[player.PlayerId]}</b> - {Main.CustomRoles[player.PlayerId].RoleName}</color>";
                else GameEndCheckerForNormal.LoserSummary += $"\n<b><color={Main.CustomRoles[player.PlayerId].RoleColor}>{Main.PlayerNames[player.PlayerId]}</b> - {Main.CustomRoles[player.PlayerId].RoleName}</color>";
            }

            Main.PlayerNames.Clear();
        
            GameOptionsManager.Instance.CurrentGameOptions.SetInt(Int32OptionNames.VotingTime, GameOptionsManager.Instance.CurrentGameOptions.GetInt(Int32OptionNames.VotingTime) + ImpostorPkg.TimeThiefTime);
        
            GameManager.Instance.RpcEndGame(GameOverReason.ImpostorsByKill, false);
        }
    }
}

[HarmonyPatch(typeof(SplashManager), nameof(SplashManager.Update))]
class SplashManagerUpdatePatch
{
    public static bool hasLoaded = false;
    private static void Prefix(SplashManager __instance)
    {
        if (hasLoaded) return;
        __instance.logoAnimFinish.transform.Find("LogoRoot/ISLogo").gameObject.GetComponent<SpriteRenderer>().sprite = Utils.LoadSprite("TOHO.Resources.Images.LimeauLogo.png", 60f);
        hasLoaded = true;
    }
}