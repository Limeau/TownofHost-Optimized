using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AmongUs.GameOptions;
using AmongUs.InnerNet.GameDataMessages;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Hazel;
using InnerNet;
using TOHO.Modules;
using UnityEngine.Events;

namespace TOHO;

[BepInPlugin("com.Limeau.TownofHostOptimized", "TownofHostOptimized", "4.0.0")]
[BepInProcess("Among Us.exe")]
public class Main : BasePlugin
{
    public static Main Instance;
    public static ManualLogSource Logger;
    public Harmony harmony = new("com.Limeau.TownofHostOptimized");

    public static Dictionary<string, CustomRoles> AllRoles = [];
    public static Dictionary<byte, CustomRoles> CustomRoles = [];
    public static Dictionary<byte, CustomRoles> GhostRoles = [];
    public static Dictionary<byte, List<CustomRoles>> Modifiers = [];
    public static Dictionary<byte, string> PlayerNames = [];
    public static Dictionary<byte, byte> RealKillers = [];

    public static Color32 CustomizeableModColor;
    public static Color32 FiveQuarterModColor;
    public static Color32 ThreeQuarterModColor;
    public static Color32 HalfModColor;
    
    public static CustomRoles GM;
    
    public static List<UnityAction> MessagesToSend = [];
    
    public static List<ChatCommand> ChatCommands = [];
    
    public static List<GameMode> InstalledGameModes = [];

    public static GameMode GetActiveGameMode()
    {
        if (Options.CurrentGameMode.Value == 0) return null;
        return InstalledGameModes[Options.CurrentGameMode.Value - 1];
    }

    public static void AddGameMode(GameMode gamemode)
    {
        InstalledGameModes.Add(gamemode);
        
        Dictionary<int, string> gamemodes = [];
        gamemodes.Add(0, "Standard");
        int i = 0;
        foreach (var gm in InstalledGameModes)
        {
            i++;
            gamemodes.Add(i, $"<color={Utils.ColorToHex(gm.Color)}>{gm.Name}</color>");
        }
        GameSettingMenuPatch.StringModSettings.Remove(Options.CurrentGameMode);
        Options.CurrentGameMode = new StringOptionItem("GM.CurrentGameMode", "Active Game Mode", OptionTabs.GameModeSelection, gamemodes, (Action<object>)(value =>
        {
            _ = new LateTask(() =>
            {
                if (GameSettingMenu.Instance != null) GameSettingMenu.Instance.Close();

                _ = new LateTask(() =>
                {
                    if (GameStartManager.Instance != null) GameStartManager.Instance.EditButton.ReceiveClickDown();
                }, 0.1f, shoudLog: false);
            }, 0.1f, shoudLog: false);
        }));
        GameSettingMenuPatch.StringModSettings.Add(Options.CurrentGameMode);
    }
    
    public static string ModColor = "#b47ede";
    public static string ModName = "Town of Host Optimized";
    public static string DisplayVersion = "v4.0.0";
    public static string DisplaySuffix = " Beta 9 Hotfix 1";

    public static List<string> DeveloperList = ["tighttune#4221"];
    public static List<BooleanOptionItem> AllBooleanOptionItems;
    public static List<NumberOptionItem> AllNumberOptionItems;
    
    public static int CurrentLanguageId;
    
    public static bool IsInitialRelease = DateTime.Now.Month == 7 && DateTime.Now.Day == 27;
    
    public static string StarData => Environment.GetEnvironmentVariable("STAR_DATA_PATH");  
    
    public static readonly string BasePath =
        OperatingSystem.IsAndroid()
            ? (!string.IsNullOrEmpty(StarData) ? StarData : Application.persistentDataPath)
            : Paths.GameRootPath;

    public static string TohoData => Path.Combine(BasePath, "TOHO-DATA");
    
    public override void Load()
    {
        Instance = this;
        Logger = BepInEx.Logging.Logger.CreateLogSource("TownofHostOptimized");
        Logger.LogInfo($"{Application.version} Among Us Version");
        if (!Directory.Exists(TohoData)) Directory.CreateDirectory(TohoData);

        OptionSaver.Load();
        ListManager.Load();
        SetupCustomRoles();
        Options.InitModSettings();
        
        CustomizeableModColor = new Color32((byte)(Options.ThemeRed.Value * 2.55), (byte)(Options.ThemeGreen.Value * 2.55), (byte)(Options.ThemeBlue.Value * 2.55), byte.MaxValue);
        FiveQuarterModColor = new Color32((byte)(Options.ThemeRed.Value * 1.25 * 2.55), (byte)(Options.ThemeGreen.Value * 1.25 * 2.55), (byte)(Options.ThemeBlue.Value * 1.25 * 2.55), byte.MaxValue);
        ThreeQuarterModColor = new Color32((byte)(Options.ThemeRed.Value * 0.75 * 2.55), (byte)(Options.ThemeGreen.Value * 0.75 * 2.55), (byte)(Options.ThemeBlue.Value * 0.75 * 2.55), byte.MaxValue);
        HalfModColor = new Color32((byte)(Options.ThemeRed.Value * 0.5 * 2.55), (byte)(Options.ThemeGreen.Value * 0.5 * 2.55), (byte)(Options.ThemeBlue.Value * 0.5 * 2.55), byte.MaxValue);

        harmony.PatchAll();
        
        #if RELEASE
        ConsoleManager.DetachConsole();
        #endif
        
        CurrentLanguageId = 0;
        Logger.LogInfo("========= TOHO loaded! =========");

        LoadRoles();

        CustomSoundsManager.LoadSongs();
        
        ChatCommandManager.SetupChatCommands();
    }

    public static void LoadRoles()
    {
        foreach (var role in AllRoles)
        {
            role.Value.SetupCustomOption();
        }
    }

    public static void SetAllColors()
    {
        try
        {
            CustomizeableModColor = new Color32((byte)(Options.ThemeRed.Value * 2.55),
                (byte)(Options.ThemeGreen.Value * 2.55), (byte)(Options.ThemeBlue.Value * 2.55), byte.MaxValue);
            FiveQuarterModColor = new Color32((byte)(Options.ThemeRed.Value * 1.25 * 2.55),
                (byte)(Options.ThemeGreen.Value * 1.25 * 2.55), (byte)(Options.ThemeBlue.Value * 1.25 * 2.55),
                byte.MaxValue);
            ThreeQuarterModColor = new Color32((byte)(Options.ThemeRed.Value * 0.75 * 2.55),
                (byte)(Options.ThemeGreen.Value * 0.75 * 2.55), (byte)(Options.ThemeBlue.Value * 0.75 * 2.55),
                byte.MaxValue);
            HalfModColor = new Color32((byte)(Options.ThemeRed.Value * 0.5 * 2.55),
                (byte)(Options.ThemeGreen.Value * 0.5 * 2.55), (byte)(Options.ThemeBlue.Value * 0.5 * 2.55),
                byte.MaxValue);

            GameSettingMenuPatch.VanillaSettingsButton.inactiveSprites.GetComponent<SpriteRenderer>().color =
                HalfModColor;
            GameSettingMenuPatch.VanillaSettingsButton.activeSprites.GetComponent<SpriteRenderer>().color =
                ThreeQuarterModColor;
            GameSettingMenuPatch.VanillaSettingsButton.selectedSprites.GetComponent<SpriteRenderer>().color =
                ThreeQuarterModColor;
            GameSettingMenuPatch.ModSettingsButton.inactiveSprites.GetComponent<SpriteRenderer>().color = HalfModColor;
            GameSettingMenuPatch.ModSettingsButton.activeSprites.GetComponent<SpriteRenderer>().color =
                ThreeQuarterModColor;
            GameSettingMenuPatch.ModSettingsButton.selectedSprites.GetComponent<SpriteRenderer>().color =
                ThreeQuarterModColor;
            GameSettingMenuPatch.RoleSettingsButton.inactiveSprites.GetComponent<SpriteRenderer>().color = HalfModColor;
            GameSettingMenuPatch.RoleSettingsButton.activeSprites.GetComponent<SpriteRenderer>().color =
                ThreeQuarterModColor;
            GameSettingMenuPatch.RoleSettingsButton.selectedSprites.GetComponent<SpriteRenderer>().color =
                ThreeQuarterModColor;
            GameSettingMenuPatch.ExtensionButton.inactiveSprites.GetComponent<SpriteRenderer>().color = HalfModColor;
            GameSettingMenuPatch.ExtensionButton.activeSprites.GetComponent<SpriteRenderer>().color =
                ThreeQuarterModColor;
            GameSettingMenuPatch.ExtensionButton.selectedSprites.GetComponent<SpriteRenderer>().color =
                ThreeQuarterModColor;

            GameStartManager.Instance.LobbyInfoPane.InfoPaneBackground.color = CustomizeableModColor;
            GameStartManager.Instance.StartButton.inactiveSprites.GetComponent<SpriteRenderer>().color = HalfModColor;
            GameStartManager.Instance.StartButton.activeSprites.GetComponent<SpriteRenderer>().color =
                ThreeQuarterModColor;

            HudManager.Instance.Chat.chatButton.GetComponentsInChildren<SpriteRenderer>()
                .Where(r => r.name == "Background").ToList().ForEach(r => r.color = Main.CustomizeableModColor);
            HudManager.Instance.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name == "Background").ToList()
                .ForEach(r => r.color = Main.CustomizeableModColor);
            HudManager.Instance.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name == "Background").ToList()
                .ForEach(r => r.color = Main.CustomizeableModColor);
            FriendsListManager.Instance.FriendsListButton.Button.GetComponentsInChildren<SpriteRenderer>()
                .Where(r => r.name == "background").ToList().ForEach(r => r.color = Main.CustomizeableModColor);

            foreach (var header in GameSettingMenuPatch.Headers)
            {
                header.Background.color = header.Divider.color = CustomizeableModColor;
            }

            foreach (var button in MainMenuManagerStartPatch.ButtonsToColor)
            {
                try
                {
                    MainMenuManagerStartPatch.SetButtonColor(button);
                }
                catch {}
            }

            var ht = "";
            if (PlayerControl.LocalPlayer.IsPlayerDeveloper())
                ht += "<size=75%><color=#ff0000>Developer</color></size> - ";
            ht +=
                $"<size=75%><color=#b47ede>TOHO</color> Host</size> - <color={Utils.ColorText(PlayerControl.LocalPlayer.CurrentOutfit.ColorId)}>{Main.PlayerNames[PlayerControl.LocalPlayer.PlayerId]}</color>";
            if (Options.GradientTagsOpt.Value)
                ht =
                    $"<size=75%>{Utils.GradientText("TOHO Host", FiveQuarterModColor, new Color32(255, 255, 255, byte.MaxValue))}</size> - {Utils.GradientColorText(Main.PlayerNames[PlayerControl.LocalPlayer.PlayerId], PlayerControl.LocalPlayer.CurrentOutfit.ColorId)}";

            PlayerControl.LocalPlayer.RpcSetName(ht);
        }
        catch {}
    }
    
    public static void SetupCustomRoles()
    {
        new CustomRoles("Innersloth.Crewmate", "Crewmate", "Find and eject the Impostors", "The Crewmate wins at the end of the game if all of the Impostors, Neutral Killers, and Coven are no longer living.", "#00ffff", RoleTypes.Crewmate, RoleCategories.CrewmateVanilla)
            .SetupScreenshot();
        new CustomRoles("Innersloth.Engineer", "Engineer", "Use the vents", "The Engineer has the ability to use the vents at all times except during Comms sabotages.", "#E6731E", RoleTypes.Engineer, RoleCategories.CrewmateVanilla);
        new CustomRoles("Innersloth.Scientist", "Scientist", "Access player vitals", "The Scientist can access portable vitals anywhere, allowing them to see if players are currently living or dead.", "#2A27F5", RoleTypes.Scientist, RoleCategories.CrewmateVanilla)
            .SetupScreenshot();
        new CustomRoles("Innersloth.Tracker", "Tracker", "Track players' location", "The Tracker can pick one player to track, and for a duration of time will know where they are on the map.", "#827153", RoleTypes.Tracker, RoleCategories.CrewmateVanilla);
        new CustomRoles("Innersloth.Noisemaker", "Noisemaker", "Alert players when you die", "When the Noisemaker is killed, all players will receive an alert that tells the players where the Noisemaker's body is.", "#24cf69", RoleTypes.Noisemaker, RoleCategories.CrewmateVanilla)
            .SetupScreenshot();
        new CustomRoles("Innersloth.Detective", "Detective", "Take notes & discover Impostors", "The Detective can use the Interrogate button to try and find an Impostor, and take notes on players.", "#D3DFE3", RoleTypes.Detective, RoleCategories.CrewmateVanilla);
        new CustomRoles("Innersloth.Judge", "Judge", "Take control of a meeting", "Once the Judge completes a certain amount of tasks, they can eject a player during a meeting single handedly.", "#7F8385", RoleTypes.Judge, RoleCategories.CrewmateVanilla);
        new CustomRoles("Innersloth.Impostor", "Impostor", "Stay hidden and kill all Crewmates", "The Impostor wins at the end of the game if the Impostor team outnumbers the Crewmates, and all other killers (Neutral Killers and Coven) are dead.", "#ff1919", RoleTypes.Impostor, RoleCategories.ImpostorVanilla)
        .SetupAdvancedNumberOption(new NumberOptionItem("Innersloth.Impostor.KillCd", "Kill Cooldown", OptionTabs.RoleSetting, 20f, 10f, 60f, 1f, suffix: NumberOptionSuffixes.Seconds));
        new CustomRoles("Innersloth.Shapeshifter", "Shapeshifter", "Disguise yourself as another player", "The Shapeshifter can use the Shift button to temporarily disguise themself as a select player.", "#ff1919", RoleTypes.Shapeshifter, RoleCategories.ImpostorVanilla)
        .SetupAdvancedNumberOption(new NumberOptionItem("Innersloth.Shapeshifter.KilCd", "Kill Cooldown", OptionTabs.RoleSetting, 20f, 10f, 60f, 1f, suffix: NumberOptionSuffixes.Seconds));
        new CustomRoles("Innersloth.Phantom", "Phantom", "Go invisible to conceal your kills", "The Phantom can use the Vanish button to temporarily go invisible. The Phantom cannot kill players while they are inviisible.", "#ff1919", RoleTypes.Phantom, RoleCategories.ImpostorVanilla)
        .SetupAdvancedNumberOption(new NumberOptionItem("Innersloth.Phantom.KillCd", "Kill Cooldown", OptionTabs.RoleSetting, 20f, 10f, 60f, 1f, suffix: NumberOptionSuffixes.Seconds));
        new CustomRoles("Innersloth.Viper", "Viper", "Slowly discard of all of your kills", "When the Viper kills, the body will slowly rot, to the point it is not visible to other players and cannot be reported.", "#ff1919", RoleTypes.Viper, RoleCategories.ImpostorVanilla)
        .SetupAdvancedNumberOption(new NumberOptionItem("Innersloth.Viper.KillCd", "Kill Cooldown", OptionTabs.RoleSetting, 20f, 10f, 60f, 1f, suffix: NumberOptionSuffixes.Seconds));
        new CustomRoles("Innersloth.GuardianAngel", "Guardian Angel", "Protect Crewmates from Impostors' attacks", "The Guardian Angel can use the Protect button to temporarily protect players from kill button attacks.", "#A0FAFA", RoleTypes.GuardianAngel, RoleCategories.CrewmateVanillaGhost);
        new CustomRoles("Innersloth.Influencer", "Influencer", "Send the alive Crewmates hints about the game", "The Influencer can send the alive Crewmates hints about the game, in the form of pictures pre-decided by the game.", "#E8D125", RoleTypes.SpiritGuide, RoleCategories.CrewmateVanillaGhost);
        new CustomRoles("Innersloth.CrewGhost", "Crewmate Ghost", "Ghost form of Crewmate", "Ghost form of Crewmate", "#00ffff", RoleTypes.CrewmateGhost, RoleCategories.CrewmateVanillaGhost, isHidden: true);
        new CustomRoles("Innersloth.ImpGhost", "Impostor Ghost", "Ghost form of Impostor", "Ghost form of Impostor", "#ff1919", RoleTypes.ImpostorGhost, RoleCategories.ImpostorVanillaGhosts, isHidden: true);
        new CustomRoles("TOHO.NeutralGhost", "Neutral Ghost", "Ghost form for Neutral roles", "Ghost form for Neutral roles", "#808080", RoleTypes.ImpostorGhost, RoleCategories.NeutralGhosts, isHidden: true);
        new CustomRoles("TOHO.CovenGhost", "Coven Ghost", "Ghost form for Coven roles", "Ghost form for Coven roles", "#9933ff", RoleTypes.ImpostorGhost, RoleCategories.CovenGhosts, isHidden: true);

        // Betrayal Modifiers
        new CustomRoles("TOHO.Admired", "Admired", "You are on the Crewmate team", "Despite your role, you are on the Crewmate team. You will win with the Crewmates, and no one else.", "#00ffff", RoleTypes.Crewmate,  RoleCategories.Modifier, isHidden: true);
        new CustomRoles("TOHO.Madmate", "Madmate", "You are on the Impostor team", "Despite your role, you are on the Impostor team. You will win with the Impostors, and no one else.", "#ff1919", RoleTypes.Crewmate,  RoleCategories.Modifier);
        new CustomRoles("TOHO.Covener", "Covener", "You are on the Coven team", "Despite your role, you are on the Coven team. You will win with the Coven, and no one else.", "#9933ff", RoleTypes.Crewmate,  RoleCategories.Modifier, isHidden: true);
        
        // GM
        GM = new CustomRoles("TOHO.GM", "Game Master", "Spectate", "You are the Host and have opted to not play in this game.", "#b47ede", RoleTypes.CrewmateGhost, RoleCategories.NeutralIndependent, isHidden: true);
        
        CrewmateGhosts.SetupCustomRoles();
        CrewmateHindering.SetupCustomRoles();
        CrewmateInvestigative.SetupCustomRoles();
        CrewmateKilling.SetupCustomRoles();
        CrewmatePower.SetupCustomRoles();
        CrewmateSupport.SetupCustomRoles();
        
        ImpostorConcealing.SetupCustomRoles();
        ImpostorGhosts.SetupCustomRoles();
        ImpostorHindering.SetupCustomRoles();
        ImpostorKilling.SetupCustomRoles();
        ImpostorSupport.SetupCustomRoles();
        
        NeutralBenign.SetupCustomRoles();
        NeutralIndependent.SetupCustomRoles();
        NeutralGhosts.SetupCustomRoles();
        NeutralKilling.SetupCustomRoles();
        
        TOHO.Modifiers.SetupCustomRoles();
    }
}