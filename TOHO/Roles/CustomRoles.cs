using System;
using System.Collections.Generic;
using AmongUs.GameOptions;
using UnityEngine.Events;
using Hazel;

namespace TOHO;

public class CustomRoles
{
    public bool IsOptionIninialized;
    public string RoleID;
    public string RoleName;
    public string ShortDescription;
    public List<string> ScreenshotPath = [];
    public string LongDescription;
    public string RoleColor;
    public CustomRoles BetrayalBase;
    public RoleTypes Basis;
    public RoleCategories Category;
    public bool IsHidden;
    
    public List<BooleanOptionItem> SubBooleanOptions = [];
    public List<NumberOptionItem> SubNumberOptions = [];
    public List<StringOptionItem> SubStringOptions = [];
    
    public RoleOptionItem Option;
    public NumberOptionItem SpawnOption;
    public bool Enabled;

    public CustomRoles(string roleID, string roleName, string shortDescription, string longDescription, string roleColor, RoleTypes basis, RoleCategories category, bool isHidden = false, CustomRoles betrayalBase = null)
    {
        RoleID = roleID;
        RoleName = roleName;
        ShortDescription = shortDescription;
        LongDescription = longDescription;
        RoleColor = roleColor;
        Basis = basis;
        Category = category;
        IsOptionIninialized = false;
        BetrayalBase = betrayalBase;
        
        SpawnOption = new NumberOptionItem($"{RoleID}.SpawnChance", "Spawn Chance", OptionTabs.RoleSetting, 5, 5, 100, 5, suffix: NumberOptionSuffixes.Percent);
        SetupAdvancedNumberOption(SpawnOption);
        
        Main.AllRoles.Add(roleName, this);

        IsHidden = isHidden;
    }

    /* Settings */

    public void SetupCustomOption()
    {
        if (IsHidden) return;
        Option = new RoleOptionItem(this, RoleID, $"<color={RoleColor}>{RoleName}</color>", Category);
        Utils.GetRoleOptionItemFromCategory(Category).Add(Option);
    }

    public void StopAdvancedOptions()
    {
        foreach (var option in SubBooleanOptions)
        {
            try
            {
                option.obj.SetActive(false);
            }
            catch (Exception e)
            {
                Main.Logger.LogInfo("StopAdvancedOptions failed: " + e.Message);
            }
        }
        foreach (var option in SubNumberOptions)
        {
            try
            {
                option.obj.SetActive(false);
            }
            catch (Exception e)
            {
                Main.Logger.LogInfo("StopAdvancedOptions failed: " + e.Message);
            }
        }
        foreach (var option in SubStringOptions)
        {
            try
            {
                option.obj.SetActive(false);
            }
            catch (Exception e)
            {
                Main.Logger.LogInfo("StopAdvancedOptions failed: " + e.Message);
            }
        }
    }
    public void StartAdvancedOptions(float y)
    {
        foreach (var option in SubBooleanOptions)
        {
            option.obj.SetActive(true);
            y -= 0.6f;
        }
        foreach (var option in SubNumberOptions)
        {
            option.obj.SetActive(true);
            y -= 0.6f;
        }
        foreach (var option in SubStringOptions)
        {
            option.obj.SetActive(true);
            y -= 0.6f;
        }
        
        GameSettingMenu.Instance.RoleSettingsTab.scrollBar.SetYBoundsMin(-2f + 2f);
        GameSettingMenu.Instance.RoleSettingsTab.scrollBar.SetYBoundsMax(-y - 1f);
    }
    
    public void SetupAdvancedOptions(float y)
    {
        foreach (var option in SubBooleanOptions)
        {
            option.SetupBooleanOption(y);
            y -= 0.6f;
        }
        foreach (var option in SubNumberOptions)
        {
            option.SetupNumberOption(y);
            y -= 0.6f;
        }

        foreach (var option in SubStringOptions)
        {
            option.SetupStringOption(y);
            y -= 0.6f;
        }
    }
    
    public void SetupAdvancedBooleanOption(BooleanOptionItem option)
    {
        SubBooleanOptions.Add(option);
    }
    public void SetupAdvancedNumberOption(NumberOptionItem option)
    {
        SubNumberOptions.Add(option);
    }
    public void SetupAdvancedStringOption(StringOptionItem option)
    {
        SubStringOptions.Add(option);
    }

    public void SetupScreenshot(string path = null)
    {
        if (path == null) path = $"TOHO.Resources.RoleScreenshots.{RoleName}.png";
        ScreenshotPath.Add(path);
    }

    /*****----- Triggers -----*****/

    /* Non-Cancellable */

    // Game Start
    public UnityAction<PlayerControl> GameStartAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });

    public void OnGameStart(PlayerControl target)
    {
        GameStartAction.TryInvoke(target);
    }
    public void AddOnGameStart(UnityAction<PlayerControl> onGameStart)
    {
        GameStartAction = onGameStart;
    }
    // After Meeting
    public UnityAction<PlayerControl> AfterMeetingAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });

    public void OnAfterMeeting(PlayerControl target)
    {
        AfterMeetingAction.TryInvoke(target);
    }
    public void AddOnAfterMeeting(UnityAction<PlayerControl> onAfterMeeting)
    {
        AfterMeetingAction = onAfterMeeting;
    }
    
    // Fixed Update

    public UnityAction<PlayerControl> FixedUpdateAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });

    public void OnFixedUpdate(PlayerControl target)
    {
        FixedUpdateAction.TryInvoke(target);
    }
    public void AddOnFixedUpdate(UnityAction<PlayerControl> onFixedUpdate)
    {
        FixedUpdateAction = onFixedUpdate;
    }
    
    /* Cancellable */

    // Vote
    public UnityAction<PlayerControl, PlayerControl> VoteAction = (UnityAction<PlayerControl, PlayerControl>)((PlayerControl a, PlayerControl b) => { });
    public UnityAction<PlayerControl, PlayerControl> VoteAsTargetAction = (UnityAction<PlayerControl, PlayerControl>)((PlayerControl a, PlayerControl b) => { });
    public UnityAction<PlayerControl, PlayerControl> VoteAsSpectAction = (UnityAction<PlayerControl, PlayerControl>)((PlayerControl a, PlayerControl b) => { });

    public bool VoteBool = true;
    public bool VoteAsTargetBool = true;
    public bool VoteAsSpectBool = true;
    public bool OnVote(PlayerControl voter, PlayerControl target)
    {
        VoteAction.TryInvoke(voter, target);
        return VoteBool;
    }
    public bool OnVoteAsTarget(PlayerControl voter, PlayerControl target)
    {
        VoteAsTargetAction.TryInvoke(voter, target);
        return VoteAsTargetBool;
    }
    public bool OnVoteAsSpect(PlayerControl voter, PlayerControl target)
    {
        VoteAsSpectAction.TryInvoke(voter, target);
        return VoteAsSpectBool;
    }

    public void AddOnVote(UnityAction<PlayerControl, PlayerControl> onVote, bool isVoter = false, bool isTarget = false, bool allow = true)
    {
        if (isVoter)
        {
            VoteAction = onVote;
            VoteBool = allow;
        }
        else if (isTarget)
        {
            VoteAsTargetAction = onVote;
            VoteAsTargetBool = allow;
        }
        else
        {
            VoteAsSpectAction = onVote;
            VoteAsSpectBool = allow;
        }
    }

    // Send Chat
    
    public UnityAction<PlayerControl, string> SendChatAction = (UnityAction<PlayerControl, string>)((PlayerControl a, string msg) => { });
    public UnityAction<PlayerControl, string> SendChatAsSpectAction = (UnityAction<PlayerControl, string>)((PlayerControl a, string msg) => { });

    public bool SendChatBool = true;
    public bool SendChatAsSpectBool = true;
    public bool OnSendChat(PlayerControl target, string msg)
    {
        SendChatAction.TryInvoke(target, msg);
        return SendChatBool;
    }
    public bool OnSendChatAsSpect(PlayerControl target, string msg)
    {
        SendChatAsSpectAction.TryInvoke(target, msg);
        return SendChatAsSpectBool;
    }

    public void AddOnSendChat(UnityAction<PlayerControl, string> onSendChat, bool isTarget = false, bool allow = true)
    {
        if (isTarget)
        {
            SendChatAction = onSendChat;
            SendChatBool = allow;
        }
        else
        {
            SendChatAsSpectAction = onSendChat;
            SendChatAsSpectBool = allow;
        }
    }
    
    // Report Dead Body / Start Meeting
    public UnityAction<PlayerControl, PlayerControl> ReportDeadBodyAction = (UnityAction<PlayerControl, PlayerControl>)((PlayerControl a, PlayerControl b) => { });
    public UnityAction<PlayerControl, PlayerControl> ReportDeadBodyAsTargetAction = (UnityAction<PlayerControl, PlayerControl>)((PlayerControl a, PlayerControl b) => { });
    public UnityAction<PlayerControl, PlayerControl> ReportDeadBodyAsSpectAction = (UnityAction<PlayerControl, PlayerControl>)((PlayerControl a, PlayerControl b) => { });

    public bool ReportDeadBodyBool = true;
    public bool ReportDeadBodyAsTargetBool = true;
    public bool ReportDeadBodyAsSpectBool = true;
    public bool OnReportDeadBody(PlayerControl reporter, PlayerControl target)
    {
        ReportDeadBodyAction.TryInvoke(reporter, target);
        return ReportDeadBodyBool;
    }
    public bool OnReportDeadBodyAsSpect(PlayerControl reporter, PlayerControl target)
    {
        ReportDeadBodyAsSpectAction.TryInvoke(reporter, target);
        return ReportDeadBodyAsSpectBool;
    }
    public bool OnReportDeadBodyAsTarget(PlayerControl reporter, PlayerControl target)
    {
        ReportDeadBodyAsTargetAction.TryInvoke(reporter, target);
        return ReportDeadBodyAsTargetBool;
    }

    public void AddOnReportDeadBody(UnityAction<PlayerControl, PlayerControl> onReportDeadBody, bool isReporter = false, bool isTarget = false, bool allow = true)
    {
        if (isReporter)
        {
            ReportDeadBodyAction = onReportDeadBody; 
            ReportDeadBodyBool = allow;
        }
        else if (isTarget)
        {
            ReportDeadBodyAsTargetAction = onReportDeadBody;
            ReportDeadBodyAsTargetBool = allow;
        }
        else
        {
            ReportDeadBodyAsSpectAction = onReportDeadBody;
            ReportDeadBodyAsSpectBool = allow;
        }
    }
    
    public UnityAction<PlayerControl> CallMeetingAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });
    public UnityAction<PlayerControl> CallMeetingAsSpectAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });

    public bool CallMeetingBool = true;
    public bool CallMeetingAsSpectBool = true;
    public bool OnCallMeeting(PlayerControl target)
    {
        CallMeetingAction.TryInvoke(target);
        return CallMeetingBool;
    }
    public bool OnCallMeetingAsSpect(PlayerControl target)
    {
        CallMeetingAsSpectAction.TryInvoke(target);
        return CallMeetingAsSpectBool;
    }

    public void AddOnCallMeeting(UnityAction<PlayerControl> onCallMeeting, bool isTarget = false, bool allow = true)
    {
        if (isTarget)
        {
            CallMeetingAction = onCallMeeting;
            CallMeetingBool = allow;
        }
        else
        {
            CallMeetingAsSpectAction = onCallMeeting;
            CallMeetingAsSpectBool = allow;
        }
    }

    // Sabotage
    public UnityAction<PlayerControl> SabotageAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });
    public UnityAction<PlayerControl> SabotageAsSpectAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });

    public bool SabotageBool = true;
    public bool SabotageAsSpectBool = true;
    public bool OnSabotage(PlayerControl target)
    {
        SabotageAction.TryInvoke(target);
        return SabotageBool;
    }
    public bool OnSabotageAsSpect(PlayerControl target)
    {
        SabotageAsSpectAction.TryInvoke(target);
        return SabotageAsSpectBool;
    }

    public void AddOnSabotage(UnityAction<PlayerControl> onSabotage, bool isTarget = false, bool allow = true)
    {
        if (isTarget)
        {
            SabotageAction = onSabotage;
            SabotageBool = allow;
        }
        else
        {
            SabotageAsSpectAction = onSabotage;
            SabotageAsSpectBool = allow;
        }
    }

    // Phantom Vanish & Appear

    public UnityAction<PlayerControl> VanishAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });
    public UnityAction<PlayerControl> VanishAsSpectAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });

    public bool VanishBool = true;
    public bool VanishAsSpectBool = true;
    public bool OnVanish(PlayerControl target)
    {
        VanishAction.TryInvoke(target);
        return VanishBool;
    }
    public bool OnVanishAsSpect(PlayerControl target)
    {
        VanishAsSpectAction.TryInvoke(target);
        return VanishAsSpectBool;
    }

    public void AddOnVanish(UnityAction<PlayerControl> onVanish, bool isTarget = false, bool allow = true)
    {
        if (isTarget)
        {
            VanishAction = onVanish;
            VanishBool = allow;
        }
        else
        {
            VanishAsSpectAction = onVanish;
            VanishAsSpectBool = allow;
        }
    }
        
    public UnityAction<PlayerControl> AppearAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });
    public UnityAction<PlayerControl> AppearAsSpectAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });

    public bool AppearBool = true;
    public bool AppearAsSpectBool = true;
    public bool OnAppear(PlayerControl target)
    {
        AppearAction.TryInvoke(target);
        return AppearBool;
    }
    public bool OnAppearAsSpect(PlayerControl target)
    {
        AppearAsSpectAction.TryInvoke(target);
        return AppearAsSpectBool;
    }

    public void AddOnAppear(UnityAction<PlayerControl> onAppear, bool isTarget = false, bool allow = true)
    {
        if (isTarget)
        {
            AppearAction = onAppear;
            AppearBool = allow;
        }
        else
        {
            AppearAsSpectAction = onAppear;
            AppearAsSpectBool = allow;
        }
    }
    
    // End Game
    
    public UnityAction<PlayerControl> EndGameAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });

    public bool EndGameBool = true;
    public bool OnEndGame(PlayerControl pc)
    {
        EndGameAction.TryInvoke(pc);
        return EndGameBool;
    }

    public void AddOnEndGame(UnityAction<PlayerControl> onEndGame, bool allow = true)
    {
        EndGameAction = onEndGame;
        EndGameBool = allow;
    }  
    
    // Shapeshift

    public UnityAction<PlayerControl, PlayerControl> ShapeshiftAction = (UnityAction<PlayerControl, PlayerControl>)((PlayerControl a, PlayerControl b) => { });
    public UnityAction<PlayerControl, PlayerControl> ShapeshiftAsSpectAction = (UnityAction<PlayerControl, PlayerControl>)((PlayerControl a, PlayerControl b) => { });

    public bool ShapeshiftBool = true;
    public bool ShapeshiftAsSpectBool = true;
    public bool OnShapeshift(PlayerControl shifter, PlayerControl target)
    {
        ShapeshiftAction.TryInvoke(shifter, target);
        return ShapeshiftBool;
    }
    public bool OnShapeshiftAsSpect(PlayerControl shifter, PlayerControl target)
    {
        ShapeshiftAsSpectAction.TryInvoke(shifter, target);
        return ShapeshiftAsSpectBool;
    }

    public void AddOnShapeshift(UnityAction<PlayerControl, PlayerControl> onShapeshift, bool isTarget = false, bool allow = true)
    {
        if (isTarget)
        {
            ShapeshiftAction = onShapeshift;
            ShapeshiftBool = allow;
        }
        else
        {
            ShapeshiftAsSpectAction = onShapeshift;
            ShapeshiftAsSpectBool = allow;
        }
    }  
    
    public UnityAction<PlayerControl> UnshiftAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });
    public UnityAction<PlayerControl> UnshiftAsSpectAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });

    public bool UnshiftBool = true;
    public bool UnshiftAsSpectBool = true;
    public bool OnUnshift(PlayerControl target)
    {
        UnshiftAction.TryInvoke(target);
        return UnshiftBool;
    }
    public bool OnUnshiftAsSpect(PlayerControl target)
    {
        UnshiftAsSpectAction.TryInvoke(target);
        return UnshiftAsSpectBool;
    }

    public void AddOnUnshift(UnityAction<PlayerControl> onUnshift, bool isTarget = false, bool allow = true)
    {
        if (isTarget)
        {
            UnshiftAction = onUnshift;
            UnshiftBool = allow;
        }
        else
        {
            UnshiftAsSpectAction = onUnshift;
            UnshiftAsSpectBool = allow;
        }
    }

    // Complete Task
    public UnityAction<PlayerControl> CompleteTaskAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });
    public UnityAction<PlayerControl> CompleteTaskAsSpectAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });

    public bool CompleteTaskBool = true;
    public bool CompleteTaskAsSpectBool = true;
    public bool OnCompleteTask(PlayerControl target)
    {
        CompleteTaskAction.TryInvoke(target);
        return CompleteTaskBool;
    }
    public bool OnCompleteTaskAsSpect(PlayerControl target)
    {
        CompleteTaskAsSpectAction.TryInvoke(target);
        return CompleteTaskAsSpectBool;
    }

    public void AddOnCompleteTask(UnityAction<PlayerControl> onCompleteTask, bool isTarget = false, bool allow = true)
    {
        if (isTarget)
        {
            CompleteTaskAction = onCompleteTask;
            CompleteTaskBool = allow;
        }
        else
        {
            CompleteTaskAsSpectAction = onCompleteTask;
            CompleteTaskAsSpectBool = allow;
        }
    }

    // Murder
    public UnityAction<PlayerControl, PlayerControl> MurderAsKillerAction = (UnityAction<PlayerControl, PlayerControl>)((PlayerControl a, PlayerControl b) => { });
    public UnityAction<PlayerControl, PlayerControl> MurderAsTargetAction = (UnityAction<PlayerControl, PlayerControl>)((PlayerControl a, PlayerControl b) => { });
    public UnityAction<PlayerControl, PlayerControl> MurderAsSpectAction = (UnityAction<PlayerControl, PlayerControl>)((PlayerControl a, PlayerControl b) => { });
    public bool MurderAsKillerBool = true;
    public bool MurderAsTargetBool = true;
    public bool MurderAsSpectBool = true;
    public bool OnMurderAsKiller(PlayerControl killer, PlayerControl target)
    {
        MurderAsKillerAction.TryInvoke(killer, target);
        return MurderAsKillerBool;
    }
    public bool OnMurderAsTarget(PlayerControl killer, PlayerControl target)
    {
        MurderAsTargetAction.TryInvoke(killer, target);
        return MurderAsTargetBool;
    }
    public bool OnMurderAsSpect(PlayerControl killer, PlayerControl target)
    {
        MurderAsSpectAction.TryInvoke(killer, target);
        return MurderAsSpectBool;
    }

    public void AddOnMurder(UnityAction<PlayerControl, PlayerControl> onMurder, bool isKiller = false, bool isTarget = false, bool allow = true)
    {
        if (isKiller)
        {
            MurderAsKillerAction = onMurder;
            MurderAsKillerBool = allow;
        }
        else if (isTarget)
        {
            MurderAsTargetAction = onMurder;
            MurderAsTargetBool = allow;
        }
        else
        {
            MurderAsSpectAction = onMurder;
            MurderAsSpectBool = allow;
        }
    }

    // Protect

    public UnityAction<PlayerControl, PlayerControl> ProtectAsKillerAction = (UnityAction<PlayerControl, PlayerControl>)((PlayerControl a, PlayerControl b) => { });
    public UnityAction<PlayerControl, PlayerControl> ProtectAsTargetAction = (UnityAction<PlayerControl, PlayerControl>)((PlayerControl a, PlayerControl b) => { });
    public UnityAction<PlayerControl, PlayerControl> ProtectAsSpectAction = (UnityAction<PlayerControl, PlayerControl>)((PlayerControl a, PlayerControl b) => { });
    public bool ProtectAsKillerBool = true;
    public bool ProtectAsTargetBool = true;
    public bool ProtectAsSpectBool = true;
    public bool OnProtectAsKiller(PlayerControl killer, PlayerControl target)
    {
        ProtectAsKillerAction.TryInvoke(killer, target);
        return ProtectAsKillerBool;
    }
    public bool OnProtectAsTarget(PlayerControl killer, PlayerControl target)
    {
        ProtectAsTargetAction.TryInvoke(killer, target);
        return ProtectAsTargetBool;
    }
    public bool OnProtectAsSpect(PlayerControl killer, PlayerControl target)
    {
        ProtectAsSpectAction.TryInvoke(killer, target);
        return ProtectAsSpectBool;
    }

    public void AddOnProtect(UnityAction<PlayerControl, PlayerControl> onProtect, bool isKiller = false, bool isTarget = false, bool allow = true)
    {
        if (isKiller)
        {
            ProtectAsKillerAction = onProtect;
            ProtectAsKillerBool = allow;
        }
        else if (isTarget)
        {
            ProtectAsTargetAction = onProtect;
            ProtectAsTargetBool = allow;
        }
        else
        {
            ProtectAsSpectAction = onProtect;
            ProtectAsSpectBool = allow;
        }
    }

    // Enter, Exit Vent
    public UnityAction<PlayerControl, Vent> EnterVentAction = (UnityAction<PlayerControl, Vent>)((PlayerControl a, Vent vent) => { });
    public UnityAction<PlayerControl, Vent> EnterVentAsSpectAction = (UnityAction<PlayerControl, Vent>)((PlayerControl a, Vent vent) => { });
    public bool EnterVentBool = true;
    public bool EnterVentAsSpectBool = true;
    public bool OnEnterVent(PlayerControl target, Vent vent)
    {
        EnterVentAction.TryInvoke(target, vent);
        return EnterVentBool;
    }
    public bool OnEnterVentAsSpect(PlayerControl target, Vent vent)
    {
        EnterVentAsSpectAction.TryInvoke(target, vent);
        return EnterVentAsSpectBool;
    }

    public void AddOnEnterVent(UnityAction<PlayerControl, Vent> onEnterVent, bool isTarget = false, bool allow = true)
    {
        if (isTarget)
        {
            EnterVentAction = onEnterVent;
            EnterVentBool = allow;
        }
        else
        {
            EnterVentAsSpectAction = onEnterVent;
            EnterVentAsSpectBool = allow;
        }
    }
   
    public UnityAction<PlayerControl, Vent> ExitVentAsTargetAction = (UnityAction<PlayerControl, Vent>)((PlayerControl a, Vent vent) => { });
    public UnityAction<PlayerControl, Vent> ExitVentAsSpectAction = (UnityAction<PlayerControl, Vent>)((PlayerControl a, Vent vent) => { });
    public bool ExitVentAsTargetBool = true;
    public bool ExitVentAsSpectBool = true;
    public bool OnExitVentAsTarget(PlayerControl target, Vent vent)
    {
        ExitVentAsTargetAction.TryInvoke(target, vent);
        return ExitVentAsTargetBool;
    }
    public bool OnExitVentAsSpect(PlayerControl target, Vent vent)
    {
        ExitVentAsSpectAction.TryInvoke(target, vent);
        return ExitVentAsSpectBool;
    }

    public void AddOnExitVent(UnityAction<PlayerControl, Vent> onExitVent, bool isTarget = false, bool allow = true)
    {
        if (isTarget)
        {
            ExitVentAsTargetAction = onExitVent;
            ExitVentAsTargetBool = allow;
        }
        else
        {
            ExitVentAsSpectAction = onExitVent;
            ExitVentAsSpectBool = allow;
        }
    }


    // Ejection
    public UnityAction<PlayerControl> EjectAsTargetAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });
    public UnityAction<PlayerControl> EjectAsSpectAction = (UnityAction<PlayerControl>)((PlayerControl a) => { });
    public bool EjectAsTargetBool = true;
    public bool EjectAsSpectBool = true;
    public bool OnEjectAsTarget(PlayerControl target)
    {
        EjectAsTargetAction.TryInvoke(target);
        return EjectAsTargetBool;
    }
    public bool OnEjectAsSpect(PlayerControl target)
    {
        EjectAsSpectAction.TryInvoke(target);
        return EjectAsSpectBool;
    }

    public void AddOnEject(UnityAction<PlayerControl> onEject, bool isTarget = false, bool allow = true)
    {
        if (isTarget)
        {
            EjectAsTargetAction = onEject;
            EjectAsTargetBool = allow;
        }
        else
        {
            EjectAsSpectAction = onEject;
            EjectAsSpectBool = allow;
        }
    }
}