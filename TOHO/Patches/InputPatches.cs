using System.Linq;
using HarmonyLib;
using TOHO;
using TOHO.Modules;
using UnityEngine;

[HarmonyPatch(typeof(HudManager), nameof(HudManager.Update))]
internal class HudManagerUpdatePatch
{
    public static bool IsInputActive = false;
    public static void Postfix()
    {
        if (Input.GetKeyDown(KeyCode.F4))
        {
            IsInputActive = true;
            var s = $"Which song would you like to play?";
            int i = 0;
            foreach (var integer in Enumerable.Range(0, 10))
            {
                if (i >= CustomSoundsManager.Names.Length) continue;
                s += $"\nPress {i} to play {CustomSoundsManager.Names[i]}";
                i += 1;
            }
            HudManager.Instance.ShowPopUp(s);
        }

        if (Input.GetKeyDown(KeyCode.Alpha0))
        {
            if (IsInputActive)
            {
                CustomSoundsManager.PlaySong(0);
                IsInputActive = false;
            }
        }
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            if (IsInputActive)
            {
                CustomSoundsManager.PlaySong(1);
                IsInputActive = false;
            }
        }
        if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            
            if (IsInputActive)
            {
                
                CustomSoundsManager.PlaySong(2);
                IsInputActive = false;
            }
        }
        if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            
            if (IsInputActive)
            {
                
                CustomSoundsManager.PlaySong(3);
                IsInputActive = false;
            }
        }
        if (Input.GetKeyDown(KeyCode.Alpha4))
        {
            
            if (IsInputActive)
            {
                
                CustomSoundsManager.PlaySong(4);
                IsInputActive = false;
            }
        }
        if (Input.GetKeyDown(KeyCode.Alpha5))
        {
            
            if (IsInputActive)
            {
                
                CustomSoundsManager.PlaySong(5);
                IsInputActive = false;
            }
        }
        if (Input.GetKeyDown(KeyCode.Alpha6))
        {
            
            if (IsInputActive)
            {
                
                CustomSoundsManager.PlaySong(6);
                IsInputActive = false;
            }
        }
        if (Input.GetKeyDown(KeyCode.Alpha7))
        {
            
            if (IsInputActive)
            {
                
                CustomSoundsManager.PlaySong(7);
                IsInputActive = false;
            }
        }
        if (Input.GetKeyDown(KeyCode.Alpha8))
        {
            
            if (IsInputActive)
            {
                
                CustomSoundsManager.PlaySong(8);
                IsInputActive = false;
            }
        }
        
        if (Input.GetKeyDown(KeyCode.Alpha9))
        {
            
            if (IsInputActive)
            {
                
                CustomSoundsManager.PlaySong(9);
                IsInputActive = false;
            }
        }
    }
}