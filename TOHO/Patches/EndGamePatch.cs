using HarmonyLib;
using TMPro;
using UnityEngine;

namespace TOHO.Patches;

[HarmonyPatch(typeof(EndGameManager), nameof(EndGameManager.ShowButtons))]
public class EndGameManagerPatch
{
    public static GameObject CountdownText;
    public static TextMeshPro CountdownTextText;
    public static bool IsRestarting;

    public static void Postfix(EndGameManager __instance)
    {
        if (!AmongUsClient.Instance.AmHost || !Options.AutoPlayAgain.Value) return;
        IsRestarting = false;

        _ = new LateTask(() =>
        {
            IsRestarting = true;
            BeginAutoPlayAgainCountdown(__instance, 5);
        }, 0.5f, "Auto Play Again");
    }

    private static void BeginAutoPlayAgainCountdown(EndGameManager endGameManager, int seconds)
    {
        if (!IsRestarting)
        {
            if (CountdownTextText != null && CountdownTextText.isActiveAndEnabled)
            {
                CountdownTextText.text = "The starting countdown was canceled";
            }
            return;
        }
        if (endGameManager == null) return;
        EndGameNavigation navigation = endGameManager.Navigation;
        if (navigation == null) return;

        CountdownText = new GameObject("CountdownText");
        CountdownText.transform.position = new Vector3(0f, -2.5f, 30f);
        CountdownTextText = CountdownText.AddComponent<TextMeshPro>();
        CountdownTextText.text = $"Rejoining lobby in {seconds} seconds";
        CountdownTextText.alignment = TextAlignmentOptions.Center;
        CountdownTextText.fontSize = 3f;

        if (seconds == 0) { navigation.NextGame(); CountdownText.transform.DestroyChildren(); }
        else _ = new LateTask(() =>
        
        {
            BeginAutoPlayAgainCountdown(endGameManager, seconds - 1);
        }, 1f, "Begin Auto Play Again Countdown");
    }
}