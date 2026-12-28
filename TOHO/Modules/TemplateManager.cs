using AmongUs.Data;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using HarmonyLib;
using InnerNet;

namespace TOHO;

public static class TemplateManager
{
    private static readonly string TEMPLATE_FILE_PATH = Path.Combine(Main.TohoData, "template.txt");
    private static readonly Dictionary<string, Func<string>> _replaceDictionaryNormalOptions = new()
    {
        ["RoomCode"] = () => InnerNet.GameCode.IntToGameName(AmongUsClient.Instance.GameId),
        ["HostName"] = () => DataManager.Player.Customization.Name,
        ["AmongUsVersion"] = () => UnityEngine.Application.version,
        ["InternalVersion"] = () => Main.DisplayVersion,
        ["ModVersion"] = () => Main.DisplayVersion + Main.DisplaySuffix,
        ["Map"] = () => Constants.MapNames[GameOptionsManager.Instance.CurrentGameOptions.MapId],
        ["Date"] = () => DateTime.Now.ToShortDateString(),
        ["Time"] = () => DateTime.Now.ToShortTimeString(),
        ["PlayerName"] = () => "",
        ["LobbyTimer"] = () =>
        {
            if (AmongUsClient.Instance.GameState == InnerNetClient.GameStates.Joined)
            {
                int timer = (int)GameStartManagerPatch.timer;
                int minutes = timer / 60;
                int seconds = timer % 60;
                return $"{minutes:D2}:{seconds:D2}";
            }
            else
            {
                return string.Empty;
            }
        }
    };

    public static void Init()
    {
        CreateIfNotExists();
    }

    public static void CreateIfNotExists()
    {
        try
        {
            if (!Directory.Exists(Main.TohoData)) Directory.CreateDirectory(Main.TohoData);
            var defaultTemplateMsg = GetResourcesTxt($"TOHO.Resources.Config.template.txt");
            var defaultPath = Path.Combine(Main.TohoData, "Default_Template.txt");
            if (!File.Exists(defaultPath)) //default template
            {
                Main.Logger.LogInfo("Creating Default_Template.txt");
                using FileStream fs = File.Create(defaultPath);
            }
            File.WriteAllText(defaultPath, defaultTemplateMsg); //overwriting default template

            if (!File.Exists(TEMPLATE_FILE_PATH))
            {
                var oldTemplatePath = Path.Combine(Main.BasePath, "template.txt");
                if (File.Exists(oldTemplatePath)) File.Move(oldTemplatePath, TEMPLATE_FILE_PATH);
                else
                {
                    Main.Logger.LogInfo($"Creating a new Template file");
                    File.WriteAllText(TEMPLATE_FILE_PATH, defaultTemplateMsg);
                }
            }
            else
            {
                var text = File.ReadAllText(TEMPLATE_FILE_PATH, Encoding.GetEncoding("UTF-8"));
                File.WriteAllText(TEMPLATE_FILE_PATH, text.Replace("5PNwUaN5", "hkk2p9ggv4"));
            }
        }
        catch (Exception ex)
        {
            Main.Logger.LogInfo($"{ex} - TemplateManager");
        }
    }

    private static string GetResourcesTxt(string path)
    {
        var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(path);
        stream.Position = 0;
        using StreamReader reader = new(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }

    public static void SendTemplate(string str = "", byte playerId = 0xff)
    {
        CreateIfNotExists();
        using StreamReader sr = new(TEMPLATE_FILE_PATH, Encoding.GetEncoding("UTF-8"));
        string text;
        string[] tmp = [];
        List<string> sendList = [];
        HashSet<string> tags = [];
        Func<string> playerName = () => "";
        if (playerId != 0xff)
        {
            playerName = () => Main.PlayerNames[playerId];
        }

        _replaceDictionaryNormalOptions["PlayerName"] = playerName;

        while ((text = sr.ReadLine()) != null)
        {
            tmp = text.Split(":");
            if (tmp.Length > 1 && tmp[1] != "")
            {
                tags.Add(tmp[0]);
                if (tmp[0].ToLower() == str.ToLower()) sendList.Add(tmp.Skip(1).Join(delimiter: ":").Replace("\\n", "\n"));
            }
        }
        if (sendList.Count > 0) foreach (string x in sendList.ToArray())
        {
            var title = TryGetTitle(x, out var HasTitle);
            var rmv = x;
            if (HasTitle) 
            {
                rmv = title != "" ? x.Remove(x.IndexOf("<title>"), x.IndexOf("</title>")) : "";
                rmv = rmv.Replace("<title>", "");
                rmv = rmv.Replace("</title>", "");
            }

            playerId.GetPlayerById().SendChatMessage(ApplyReplaceDictionary(rmv), title);
        }
    }

    private static string ApplyReplaceDictionary(string text)
    {
        try
        {
            foreach (var kvp in _replaceDictionaryNormalOptions.ToArray())
            { 
                text = Regex.Replace(text, "{{" + kvp.Key + "}}", kvp.Value.Invoke() ?? "", RegexOptions.IgnoreCase);
            }
            return text;
        }
        catch
        {
            return text;
        }
    }
    private static string TryGetTitle(string Text, out bool Contains)
    {
        int start = Text.IndexOf("<title>");
        int end = Text.IndexOf("</title>");
        var contains = start != -1 && end != -1 && start < end;
        Contains = contains;
        string title = "";

        if (contains)
        {
            title = Text.Substring(start, end);
            title = title.Replace("<title>", "");
            title = title.Replace("</title>", "");

        }
        return title;
    }
}