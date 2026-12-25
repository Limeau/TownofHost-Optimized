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

        var wsb = GameEndCheckerForNormal.WinnerSummary;
        var lsb = GameEndCheckerForNormal.LoserSummary;
        
        var Pos = Camera.main.ViewportToWorldPoint(new Vector3(0f, 1f, Camera.main.nearClipPlane));
        
        var wRoleSummaryObject = Object.Instantiate(__instance.WinText.gameObject);
        wRoleSummaryObject.transform.position = new Vector3(__instance.Navigation.ExitButton.transform.position.x + 3f, Pos.y, -15f);
        wRoleSummaryObject.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
        var wRoleSummary = wRoleSummaryObject.GetComponent<TextMeshPro>();
        wRoleSummary.alignment = TextAlignmentOptions.TopLeft;
        wRoleSummary.color = Color.white;
        wRoleSummary.outlineWidth *= 1.2f;
        wRoleSummary.fontSizeMin = wRoleSummary.fontSizeMax = wRoleSummary.fontSize = 1.25f;
        var wRoleSummaryRectTransform = wRoleSummary.GetComponent<RectTransform>();
        wRoleSummaryRectTransform.anchoredPosition = new Vector2(__instance.Navigation.ExitButton.transform.position.x + 3f, Pos.y);
        wRoleSummary.text = wsb;
        
        var lRoleSummaryObject = Object.Instantiate(__instance.WinText.gameObject);
        lRoleSummaryObject.transform.position = new Vector3(__instance.Navigation.PlayAgainButton.transform.position.x + 5f, Pos.y, -15f);
        lRoleSummaryObject.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
        var lRoleSummary = lRoleSummaryObject.GetComponent<TextMeshPro>();
        lRoleSummary.alignment = TextAlignmentOptions.TopLeft;
        lRoleSummary.color = Color.white;
        lRoleSummary.outlineWidth *= 1.2f;
        lRoleSummary.fontSizeMin = lRoleSummary.fontSizeMax = lRoleSummary.fontSize = 1.25f;
        var lRoleSummaryRectTransform = lRoleSummary.GetComponent<RectTransform>();
        lRoleSummaryRectTransform.anchoredPosition = new Vector2(__instance.Navigation.PlayAgainButton.transform.position.x + 5f, Pos.y);
        lRoleSummary.text = lsb;
    }
}