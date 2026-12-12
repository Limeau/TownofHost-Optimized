using HarmonyLib;
using InnerNet;
using TOHO;
using UnityEngine;

[HarmonyPatch(typeof(ModManager), nameof(ModManager.LateUpdate))]
class ModManagerLateUpdatePatch
{
    public static void Prefix(ModManager __instance)
    {
        __instance.ShowModStamp();
        __instance.ModStamp.sprite = Utils.LoadSprite("TOHO.Resources.Images.ModStamp.png", 120f);
        RPC.Tick();
        LateTask.Update(Time.deltaTime);

        if (AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Started) foreach (var kvp in  Main.CustomRoles) 
        {
            kvp.Value.OnFixedUpdate(kvp.Key.GetPlayerById());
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