using System;
using System.Linq;
using System.Runtime.InteropServices;
using HarmonyLib;
using Il2CppInterop.Runtime;
using TOHO;
using UnityEngine;

[HarmonyPatch(typeof(MainMenuManager), nameof(MainMenuManager.LateUpdate))]
class UpdatePatch
{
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
        if (OperatingSystem.IsWindows() && Input.GetMouseButton(1))
        {
            Vector3 mouse = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            Drag(mouse, playerParticles);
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
    private static void Drag(Vector3 mouse, GameObject playerParticles)
    {
        foreach (int i in Enumerable.Range(0, 100))
        {
            var child = playerParticles.transform.GetChild(i);

            if (child == null) continue;
            
            if (Vector2.Distance(mouse, child.position) < 0.5f)
            {
                if (!child.gameObject.active) return;
                child.transform.position = new Vector3(mouse.x, mouse.y, child.transform.position.z);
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
