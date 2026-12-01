using System;
using System.Linq;
using System.Runtime.InteropServices;
using HarmonyLib;
using Il2CppInterop.Runtime;
using Il2CppSystem.Media;
using TMPro;
using TOHO;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.Start))]
class StartPatch
{
    private static void Postfix(MainMenuManager __instance)
    {
        UpdatePatch.killCount = 0;
    }
}

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.LateUpdate))]
class UpdatePatch 
{ 
    public static int killCount = 0;
    
    private static void Postfix(MainMenuManager __instance)
    {
        var playerParticles = GameObject.Find("PlayerParticles");
        
        if (OperatingSystem.IsAndroid() && Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
        {
            Vector3 screenPos;
            if (Input.touchCount > 0) screenPos = Input.GetTouch(0).position;
            else screenPos = Input.mousePosition; // PC fallback
            Vector3 mouse = Camera.main.ScreenToWorldPoint(screenPos);      
            Press(mouse, playerParticles);
        } 
        if (OperatingSystem.IsWindows() && Input.GetMouseButtonDown(0))
        {
            Vector3 mouse = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Press(mouse, playerParticles);
        }
    }

    private static void Press(Vector3 mouse, GameObject playerParticles)
    {
        foreach (int i in Enumerable.Range(0, 100))
        {
            var child = playerParticles.transform.GetChild(i);

            if (child == null) continue;
            
            if (Vector2.Distance(mouse, child.position) < 0.5f)
            {
                if (!child.gameObject.active) return;
                child.gameObject.active = false;
                killCount += 1;
                SoundManager.Instance.StopAllSound();
                SoundManager.Instance.PlaySound(GetKillSound(), false);

                _ =  new LateTask(() =>
                {
                    child.gameObject.active = true;
                }, 5f, "Respawn");
                break;
            }
        }
    }
    public static AudioClip GetKillSound()
    {
        var objects = Resources.FindObjectsOfTypeAll(Il2CppType.Of<PlayerControl>());
        for (int i = 0; i < objects.Length; i++)
        {
            var player = objects[i].TryCast<PlayerControl>();
            if (player != null && player.KillSfx != null)
                return player.KillSfx;
        }

        return null;
    }
}
public static class CustomSoundLoader
{
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    private static extern bool PlaySound(string Filename, int Mod, int Flags);
    public static void StartPlay(string path) => PlaySound(@$"{path}", 0, 1);
}