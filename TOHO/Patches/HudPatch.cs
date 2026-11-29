using System.Linq;
using HarmonyLib;
using TOHO;
using UnityEngine;

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Start))]
public static class HudManagerPatch
{
    public static void Postfix(HudManager __instance)
    {
        __instance.Chat.chatButton.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name == "Background").ToList().ForEach(r => r.color = new Color32(126, 0, 194, byte.MaxValue));
        __instance.SettingsButton.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name == "Background").ToList().ForEach(r => r.color = new Color32(126, 0, 194, byte.MaxValue));
        __instance.MatchInfoButton.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name == "Background").ToList().ForEach(r => r.color = new Color32(126, 0, 194, byte.MaxValue));
        FriendsListManager.Instance.FriendsListButton.Button.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name == "background").ToList().ForEach(r => r.color = new Color32(126, 0, 194, byte.MaxValue));
    }
}