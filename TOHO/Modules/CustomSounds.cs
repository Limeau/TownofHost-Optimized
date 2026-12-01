using Hazel;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.Audio;

namespace TOHO.Modules;

public static class CustomSoundsManager
{
    public static readonly string MUSIC_PATH = Path.Combine(Main.TohoData, "Music");
    public static string[] Files = [];
    public static string[] Names = [];

    public static void LoadSongs()
    {
        Directory.CreateDirectory(MUSIC_PATH);

        Files = Directory.GetFiles(MUSIC_PATH, "*.wav");

        Names = Files.Select(Path.GetFileNameWithoutExtension).ToArray();

        Main.Logger.LogInfo($"[CustomSounds] Loaded {Files.Length} songs.");

        for (int i = 0; i < Names.Length; i++)
        {
            Main.Logger.LogInfo($"[CustomSounds] {i}: {Names[i]}");
        }
    }
    
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PlaySound(string Filename, IntPtr Mod, uint Flags);

    private static void StartPlay(string path)
    {
        bool result = PlaySound(path, IntPtr.Zero, 0);
        Main.Logger.LogInfo($"[CustomSounds] PlaySound result: {result}");
    }

    public static void StopAllSounds()
    {
        PlaySound(null, IntPtr.Zero, 0);
    }

    public static void PlaySong(int i)
    {
        if (Files == null || i < 0 || i >= Files.Length)
            return;

        string path = Files[i];

        if (!File.Exists(path))
        {
            Main.Logger.LogInfo($"[CustomSounds] File not found: {path}");
            return;
        }

        StopAllSounds();
        _ = new LateTask(() =>
        {
            StartPlay(path);
        }, 1f);
}
}
