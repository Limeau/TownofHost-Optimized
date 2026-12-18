using System.IO;
using System.Reflection;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.Audio;

namespace TOHO.Modules;

public static class ListManager
{
    public static Dictionary<string, string> VipList = [];
    public static Dictionary<string, string> ModList = [];
    public static List<string> BanList = [];
    public static readonly string LISTS_PATH = Path.Combine(Main.TohoData, "VipModBanLists");
    public static void LoadLists()
    {
        Directory.CreateDirectory(LISTS_PATH);
    }
    public static void Save()
    {
        File.WriteAllText(Path.Combine(LISTS_PATH, "VipList.json"), JsonSerializer.Serialize(VipList));
        File.WriteAllText(Path.Combine(LISTS_PATH, "ModList.json"), JsonSerializer.Serialize(ModList));
        File.WriteAllText(Path.Combine(LISTS_PATH, "BanList.json"), JsonSerializer.Serialize(BanList));

    }
    public static void Load()
    {
        VipList = OptionSaver.LoadFile<Dictionary<string, string>>(Path.Combine(LISTS_PATH, "VipList.json"));
        ModList = OptionSaver.LoadFile<Dictionary<string, string>>(Path.Combine(LISTS_PATH, "ModList.json"));
        BanList = OptionSaver.LoadFile<List<string>>(Path.Combine(LISTS_PATH, "BanList.json"));
    }
}