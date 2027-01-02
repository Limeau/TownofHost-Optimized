using System;
using System.Collections.Generic;

namespace TOHO;

public static class Options
{
    public static NumberOptionItem ThemeRed;
    public static NumberOptionItem ThemeGreen;
    public static NumberOptionItem ThemeBlue;
    public static StringOptionItem CurrentGameMode;

    public static BooleanOptionItem EjectionImpostors;
    public static BooleanOptionItem EjectionNeutralKillers;
    public static BooleanOptionItem EjectionCoven;
    public static StringOptionItem ConfirmEjectionsMode;

    public static BooleanOptionItem GameMaster;
    public static BooleanOptionItem GhostIgnoreTasks;
    public static BooleanOptionItem DisableTaskWin;
    public static BooleanOptionItem DisableSabotages;
    public static BooleanOptionItem DisableDoorClosures;
    public static BooleanOptionItem EnableAutoStart;
    public static BooleanOptionItem EnableCommsCamouflage;
    public static BooleanOptionItem RandomMapsMode;
    public static BooleanOptionItem CrewCanGuess;
    public static BooleanOptionItem ImpsCanGuess;
    public static BooleanOptionItem NeutralsCanGuess;
    public static BooleanOptionItem CovenCanGuess;
    public static NumberOptionItem StartingAngelCooldown;
    public static NumberOptionItem NumImpostors;
    public static NumberOptionItem NumNeutralKillers;
    public static NumberOptionItem NumNeutralNonKillers;
    public static NumberOptionItem NumCoven;
    public static NumberOptionItem ModifiersPerPlayer;
    public static NumberOptionItem SabotageCooldown;

    public static BooleanOptionItem GradientTagsOpt;
    public static BooleanOptionItem EnableKcount;
    public static BooleanOptionItem KickPlayerFriendCodeInvalid;
    public static BooleanOptionItem ApplyVipList;
    public static BooleanOptionItem ApplyBanList;
    public static BooleanOptionItem ApplyModeratorList;
    public static BooleanOptionItem AllowSayCommand;
    public static BooleanOptionItem AllowStartCommand;
    public static BooleanOptionItem AutoPlayAgain;
    public static BooleanOptionItem NoGameEnd;
    public static NumberOptionItem WaitAutoStart;
    public static NumberOptionItem PlayerAutoStart;
    public static NumberOptionItem AutoStartTimer;


    public static void InitModSettings()
    {
        /***** Game Mode *****/
        ThemeRed = new NumberOptionItem("GM.ThemeRed", "Theme Color (Red)", OptionTabs.ModTheme, 50f, 0f, 100f, 1f, suffix: NumberOptionSuffixes.Percent, onValueChanged: (Action<float>)((float value) => { Main.SetAllColors(); }) );
        ThemeGreen = new NumberOptionItem("GM.ThemeGreen", "Theme Color (Green)", OptionTabs.ModTheme, 0f, 0f, 100f, 1f, suffix: NumberOptionSuffixes.Percent, onValueChanged: (Action<float>)((float value) => { Main.SetAllColors(); }) );
        ThemeBlue = new NumberOptionItem("GM.ThemeBlue", "Theme Color (Blue)", OptionTabs.ModTheme, 75f, 0f, 100f, 1f, suffix: NumberOptionSuffixes.Percent, onValueChanged: (Action<float>)((float value) => { Main.SetAllColors(); }) );
        GameSettingMenuPatch.NumberModSettings.Add(ThemeRed);
        GameSettingMenuPatch.NumberModSettings.Add(ThemeGreen);
        GameSettingMenuPatch.NumberModSettings.Add(ThemeBlue);
        
        Dictionary<int, string> gamemodes = [];
        gamemodes.Add(0, "Standard");
        int i = 0;
        foreach (var gm in Main.InstalledGameModes)
        {
            i++;
            gamemodes.Add(i, $"<color={Utils.ColorToHex(gm.Color)}>{gm.Name}</color>");
        }
        CurrentGameMode = new StringOptionItem("GM.CurrentGameMode", "Active Game Mode", OptionTabs.GameModeSelection, gamemodes, (Action<object>)(value =>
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
        GameSettingMenuPatch.StringModSettings.Add(CurrentGameMode);
        
        /***** Ejection Settings Tab *****/
        EjectionImpostors = new BooleanOptionItem("Ejection.Impostors", "Show Impostors remaining on ejection", OptionTabs.ModSettingsEjection, true);
        EjectionNeutralKillers = new BooleanOptionItem("Ejection.NeutralKillers", "Show Neutral Killers remaining on ejection", OptionTabs.ModSettingsEjection, true);
        EjectionCoven = new BooleanOptionItem("Ejection.Coven", "Show Coven remaining on ejection", OptionTabs.ModSettingsEjection, true);
        GameSettingMenuPatch.BoolModSettings.Add(EjectionImpostors);
        GameSettingMenuPatch.BoolModSettings.Add(EjectionNeutralKillers);
        GameSettingMenuPatch.BoolModSettings.Add(EjectionCoven);
        
        Dictionary<int, string> dict = [];
        dict.Add(0, "Show Team");
        dict.Add(1, "Show Role");
        dict.Add(2, "Show Nothing");
        ConfirmEjectionsMode = new StringOptionItem("Ejection.ConfirmEjects", "Confirm Ejections mode", OptionTabs.ModSettingsEjection, dict);
        GameSettingMenuPatch.StringModSettings.Add(ConfirmEjectionsMode);

        /***** Game Settings Tab *****/
        GameMaster = new BooleanOptionItem("Game.GameMaster", "Enable Game Master", OptionTabs.ModSettingsGame, false);
        GhostIgnoreTasks = new BooleanOptionItem("Game.GhostTasks", "Ghosts dont count toward tasks", OptionTabs.ModSettingsGame, true);
        DisableTaskWin = new BooleanOptionItem("Game.TaskWin", "Disable Task Win", OptionTabs.ModSettingsGame, false);
        DisableSabotages = new BooleanOptionItem("Game.Sabotages", "Disable Sabotages", OptionTabs.ModSettingsGame, false);
        DisableDoorClosures = new BooleanOptionItem("Game.DoorClosures", "Disable Door Closures", OptionTabs.ModSettingsGame, false);
        EnableAutoStart = new BooleanOptionItem("Game.EnableAutoStart", "Enable Auto Start", OptionTabs.ModSettingsGame, false);
        EnableCommsCamouflage = new BooleanOptionItem("Game.CommsCamouflage", "Enable Comms Camouflage", OptionTabs.ModSettingsGame, false);
        RandomMapsMode = new BooleanOptionItem("Game.RandomMaps", "Enable Random Maps Mode", OptionTabs.ModSettingsGame, false);
        CrewCanGuess = new BooleanOptionItem("Game.CrewGuess", "Crewmates can guess", OptionTabs.ModSettingsGame, false);
        ImpsCanGuess = new BooleanOptionItem("Game.ImpsGuess", "Impostors can guess", OptionTabs.ModSettingsGame, true);
        NeutralsCanGuess = new BooleanOptionItem("Game.NeutralsGuess", "Neutrals can guess", OptionTabs.ModSettingsGame, true);
        CovenCanGuess = new BooleanOptionItem("Game.CovenGuess", "Coven can guess", OptionTabs.ModSettingsGame, true);
        GameSettingMenuPatch.BoolModSettings.Add(GameMaster);
        GameSettingMenuPatch.BoolModSettings.Add(GhostIgnoreTasks);
        GameSettingMenuPatch.BoolModSettings.Add(DisableTaskWin);
        GameSettingMenuPatch.BoolModSettings.Add(DisableSabotages);
        GameSettingMenuPatch.BoolModSettings.Add(DisableDoorClosures);
        GameSettingMenuPatch.BoolModSettings.Add(EnableAutoStart);
        GameSettingMenuPatch.BoolModSettings.Add(EnableCommsCamouflage);
        GameSettingMenuPatch.BoolModSettings.Add(RandomMapsMode);
        GameSettingMenuPatch.BoolModSettings.Add(CrewCanGuess);
        GameSettingMenuPatch.BoolModSettings.Add(ImpsCanGuess);
        GameSettingMenuPatch.BoolModSettings.Add(NeutralsCanGuess);
        GameSettingMenuPatch.BoolModSettings.Add(CovenCanGuess);

        StartingAngelCooldown = new NumberOptionItem("Game.ProtectCd", "Default Protect Cooldown", OptionTabs.ModSettingsGame, 20f, 5f, 60f, 1f, suffix: NumberOptionSuffixes.Seconds);
        NumImpostors = new NumberOptionItem("Game.NumImps", "# of Impostors", OptionTabs.ModSettingsGame, 2f, 0f, 15f, 1f, suffix: NumberOptionSuffixes.Multiplier);
        NumNeutralKillers = new NumberOptionItem("Game.NumNks", "# of Neutral Killers", OptionTabs.ModSettingsGame, 2f, 0f, 15f, 1f, suffix: NumberOptionSuffixes.Multiplier);
        NumNeutralNonKillers = new NumberOptionItem("Game.NumNnks", "# of Neutral Non-Killers", OptionTabs.ModSettingsGame, 2f, 0f, 15f, 1f, suffix: NumberOptionSuffixes.Multiplier);
        NumCoven = new NumberOptionItem("Game.NumCoven", "# of Coven", OptionTabs.ModSettingsGame, 2f, 0f, 15f, 1f, suffix: NumberOptionSuffixes.Multiplier);
        ModifiersPerPlayer = new NumberOptionItem("Game.NumModifiers", "# of Modifiers per player", OptionTabs.ModSettingsGame, 1f, 0f, 15f, 1f,  suffix: NumberOptionSuffixes.Multiplier);
        SabotageCooldown = new NumberOptionItem("Game.SabotageCd", "Sabotage Cooldown (in seconds)", OptionTabs.ModSettingsGame, 10f, 1f, 30f, 1f,  suffix: NumberOptionSuffixes.Seconds);
        GameSettingMenuPatch.NumberModSettings.Add(StartingAngelCooldown);
        GameSettingMenuPatch.NumberModSettings.Add(NumImpostors);
        GameSettingMenuPatch.NumberModSettings.Add(NumNeutralKillers);
        GameSettingMenuPatch.NumberModSettings.Add(NumNeutralNonKillers);
        GameSettingMenuPatch.NumberModSettings.Add(NumCoven);
        GameSettingMenuPatch.NumberModSettings.Add(ModifiersPerPlayer);
        GameSettingMenuPatch.NumberModSettings.Add(SabotageCooldown);
        
        /***** Lobby Settings Tab *****/
        GradientTagsOpt = new BooleanOptionItem("Lobby.GradientTags", "Enable Gradient Tags", OptionTabs.ModSettingsLobby, false);
        EnableKcount = new BooleanOptionItem("Lobby.Kcount", "Enable /kcount command in-game", OptionTabs.ModSettingsLobby, true);
        KickPlayerFriendCodeInvalid = new BooleanOptionItem("Lobby.InvalidFC", "Kick players with invalid friend codes", OptionTabs.ModSettingsLobby, true);
        ApplyVipList = new BooleanOptionItem("Lobby.Vip", "Apply VIP List", OptionTabs.ModSettingsLobby, true);
        ApplyBanList = new BooleanOptionItem("Lobby.Ban", "Apply Ban List", OptionTabs.ModSettingsLobby, true);
        ApplyModeratorList = new BooleanOptionItem("Lobby.Mod", "Apply Moderator List", OptionTabs.ModSettingsLobby, true);
        AllowStartCommand = new BooleanOptionItem("Lobby.StartCmd", "Allow Moderators to use /start", OptionTabs.ModSettingsLobby, true);        
        AllowSayCommand = new BooleanOptionItem("Lobby.SayCmd", "Allow Moderators to use /say", OptionTabs.ModSettingsLobby, true);
        AutoPlayAgain = new BooleanOptionItem("Lobby.AutoPlay", "Automatically restart the lobby after game ends", OptionTabs.ModSettingsLobby, false);
        NoGameEnd = new BooleanOptionItem("Lobby.NoGameEnd", "No Game End (dev tool)", OptionTabs.ModSettingsLobby, false);
        GameSettingMenuPatch.BoolModSettings.Add(GradientTagsOpt);
        GameSettingMenuPatch.BoolModSettings.Add(EnableKcount);
        GameSettingMenuPatch.BoolModSettings.Add(KickPlayerFriendCodeInvalid);
        GameSettingMenuPatch.BoolModSettings.Add(ApplyVipList);
        GameSettingMenuPatch.BoolModSettings.Add(ApplyBanList);
        GameSettingMenuPatch.BoolModSettings.Add(ApplyModeratorList);
        GameSettingMenuPatch.BoolModSettings.Add(AllowStartCommand);
        GameSettingMenuPatch.BoolModSettings.Add(AllowSayCommand);
        GameSettingMenuPatch.BoolModSettings.Add(AutoPlayAgain);
        GameSettingMenuPatch.BoolModSettings.Add(NoGameEnd);

        WaitAutoStart = new NumberOptionItem("Lobby.WaitAutoStart", "Amount of time that must pass before Auto-Starting (in seconds)", OptionTabs.ModSettingsLobby, 300f, 60f, 600f, 10f, suffix: NumberOptionSuffixes.Seconds);
        PlayerAutoStart = new NumberOptionItem("Lobby.PlayerAutoStart", "Players required to Auto-Start", OptionTabs.ModSettingsLobby, 15f, 1f, 15f, 1f);
        AutoStartTimer = new NumberOptionItem("Lobby.AutoStartTimer", "Auto-start Start Timer (in seconds)", OptionTabs.ModSettingsLobby, 5f, 1f, 30f, 1f, suffix: NumberOptionSuffixes.Seconds);
        GameSettingMenuPatch.NumberModSettings.Add(WaitAutoStart);
        GameSettingMenuPatch.NumberModSettings.Add(PlayerAutoStart);
        GameSettingMenuPatch.NumberModSettings.Add(AutoStartTimer);
    }
}