using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine.Audio;

namespace TOHO.Modules;

public static class ListManager
{
    public static readonly string LISTS_PATH = Path.Combine(Main.TohoData, "VipModBanLists");
    public static void LoadLists()
    {
        Directory.CreateDirectory(LISTS_PATH);
    }
    public static void Save()
    {
        
    }
    public static void Load()
    {
        
    }
}