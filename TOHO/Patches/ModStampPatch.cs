using HarmonyLib;
using InnerNet;
using TOHO;
using UnityEngine;

[HarmonyPatch(typeof(ModManager), nameof(ModManager.LateUpdate))]
class ModManagerLateUpdatePatch
{
    public static void Prefix(ModManager __instance)
    {
        if (__instance == null) return;

        // The stamp may not exist yet (or at all) on the main menu.
        if (__instance.ModStamp != null)
        {
            __instance.ShowModStamp();
            var stamp = Utils.LoadSprite("TOHO.Resources.Images.ModStamp.png", 120f);
            if (stamp != null) __instance.ModStamp.sprite = stamp;
        }

        RPC.Tick();
        LateTask.Update(Time.deltaTime);

        // AmongUsClient.Instance is null on the main menu.
        if (AmongUsClient.Instance == null || AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started) return;

        foreach (var kvp in Main.CustomRoles)
        {
            var player = kvp.Key.GetPlayerById();
            if (player == null || kvp.Value == null) continue;
            kvp.Value.OnFixedUpdate(player);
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