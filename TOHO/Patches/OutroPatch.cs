using HarmonyLib;
using InnerNet;
using TMPro;
using TOHO;
using UnityEngine;

[HarmonyPatch(typeof(EndGameManager), nameof(EndGameManager.SetEverythingUp))]
class SetEverythingUpPatch
{
    public static void Postfix(EndGameManager __instance)
    {
        switch (PlayerControl.LocalPlayer.GetCustomRoleTeam())
        {
            case Custom_Team.Impostor:
                __instance.BackgroundBar.material.color = new Color32(255, 25, 25, byte.MaxValue);
                __instance.WinText.color = new Color32(255, 25, 25, byte.MaxValue);
                __instance.WinText.text = "Impostors Win";
                break;
            case Custom_Team.Crewmate:
                __instance.BackgroundBar.material.color = new Color32(140, 255, 255, byte.MaxValue);
                __instance.WinText.color = new Color32(140, 255, 255, byte.MaxValue);
                __instance.WinText.text = "Crewmates Win";
                break;
            case Custom_Team.Neutral:
                ColorUtility.TryParseHtmlString(GameEndCheckerForNormal.MainNeutralWinner.GetCustomRole().RoleColor, out var c);
                __instance.BackgroundBar.material.color = c;
                __instance.WinText.text = $"{GameEndCheckerForNormal.MainNeutralWinner.GetCustomRole().RoleName} Wins";
                __instance.WinText.color = c;
                break;
            case Custom_Team.Coven:
                __instance.BackgroundBar.material.color = new Color32(172, 66, 242, byte.MaxValue);
                __instance.WinText.color = new Color32(172, 66, 242, byte.MaxValue);
                __instance.WinText.text = "Coven Wins";
                break;
        }
    }
}