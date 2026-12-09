using System.Linq;
using AmongUs.GameOptions;
using HarmonyLib;
using TOHO;
using UnityEngine;


[HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Start))]
public static class GameStartManagerPatch
{
    public static PassiveButton startButton;
    public static float timer = 600f;
    public static void Postfix(GameStartManager __instance)
    {
        GameStartManagerUpdatePatch.autoStartActive = false;
        timer = 600f;
        __instance.LobbyInfoPane.InfoPaneBackground.color = new Color32(126, 0, 194, byte.MaxValue);
        __instance.StartButton.inactiveSprites.GetComponent<SpriteRenderer>().color = new Color32(63, 0, 97, byte.MaxValue);
        __instance.StartButton.activeSprites.GetComponent<SpriteRenderer>().color = new Color32(94, 0, 146, byte.MaxValue);
        __instance.StartButton.activeTextColor = Color.white;
        __instance.StartButton.inactiveTextColor = Color.white;
        __instance.GetComponentsInChildren<SpriteRenderer>(true).Where(r => r.name == "Shine").ToList().ForEach(r => r.enabled = false);
        MainMenuManagerStartPatch.SetButtonColor(__instance.EditButton);
        MainMenuManagerStartPatch.SetButtonColor(__instance.HostViewButton);

        var cancelButton = Object.Instantiate(__instance.StartButton, __instance.transform);
        cancelButton.name = "CancelButton";
        var cancelLabel = cancelButton.buttonText;
        cancelLabel.DestroyTranslator();
        cancelLabel.text = "";
        var cancelButtonInactiveRenderer = cancelButton.inactiveSprites.GetComponent<SpriteRenderer>();
        cancelButtonInactiveRenderer.color = new(0.8f, 0f, 0f, 1f);
        var cancelButtonActiveRenderer = cancelButton.activeSprites.GetComponent<SpriteRenderer>();
        cancelButtonActiveRenderer.color = Color.red;
        var cancelButtonInactiveShine = cancelButton.inactiveSprites.transform.Find("Shine");
        if (cancelButtonInactiveShine)
        { 
            cancelButtonInactiveShine.gameObject.SetActive(false);
        }

        cancelButton.transform.localScale = __instance.StartButton.transform.localScale;
        cancelButton.activeTextColor = cancelButton.inactiveTextColor = Color.white;
        cancelButton.OnClick = new();
        cancelButton.OnClick.AddListener((UnityEngine.Events.UnityAction)(() =>
        {
            __instance.ResetStartState();
            cancelButton.gameObject.SetActive(false);
            __instance.StartButton.gameObject.SetActive(true);
        }));

        __instance.StartButton.OnClick.AddListener((UnityEngine.Events.UnityAction)(() =>
        { 
            __instance.StartButton.gameObject.SetActive(false);
            cancelButton.gameObject.SetActive(true);
        }));

        startButton = __instance.StartButton;
        
        cancelButton.gameObject.SetActive(false);
    }
}

[HarmonyPatch(typeof(GameStartManager), nameof(GameStartManager.Update))]
public static class GameStartManagerUpdatePatch
{
    public static bool autoStartActive;
    public static void Prefix(GameStartManager __instance)
    {
        __instance.MinPlayers = 1;
        if (Options.EnableAutoStart.Value && !autoStartActive && Options.WaitAutoStart.Value >= GameStartManagerPatch.timer && GameData.Instance.PlayerCount >= Options.PlayerAutoStart.Value)
        {
            autoStartActive = true;
            GameStartManagerPatch.startButton.ReceiveClickDown();
        }
        GameStartManagerPatch.timer = Mathf.Max(0f, GameStartManagerPatch.timer -= Time.deltaTime);
    }
}

[HarmonyPatch(typeof(AmongUsClient), nameof(AmongUsClient.CoStartGameHost))]
public static class CoStartGamePatch
{
    public static bool Prefix(AmongUsClient __instance, ref Il2CppSystem.Collections.IEnumerator __result)
    {
        if (Options.RandomMapsMode.Value) GameOptionsManager.Instance.CurrentGameOptions.SetByte(ByteOptionNames.MapId, (byte)new System.Random().Next(6));
        RoleAssign.RoleSet = false;
        ReportDeadBodyPatch.UnreportableBodies.Clear();
        foreach (var player in  PlayerControl.AllPlayerControls)
        {
            player.RpcSetName(Main.PlayerNames[player.PlayerId]);
        }
        return true;
    }
}