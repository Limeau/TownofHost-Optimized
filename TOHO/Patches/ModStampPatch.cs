using HarmonyLib;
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