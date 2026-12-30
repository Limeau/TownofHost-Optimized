using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine.Events;

public static class ImpostorSupport
{
    public static int TimeThiefTime;

    public static void SetupCustomRoles()
    {
        var timeThief = new CustomRoles("Limeau.TimeThief", "Time Thief", "Chop off time in meetings!", "When the Time Thief is alive, meetings will slowly have less and less time!", "#ff1919", RoleTypes.Impostor, RoleCategories.ImpostorSupport);
        timeThief.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            if (PlayerControl.AllPlayerControls.ToArray().Where(x => !x.Data.IsDead && Main.CustomRoles[x.PlayerId] == Main.AllRoles["Time Thief"]).Any())
            {
                TimeThiefTime += 10;
                GameOptionsManager.Instance.CurrentGameOptions.SetInt(Int32OptionNames.VotingTime, GameOptionsManager.Instance.CurrentGameOptions.GetInt(Int32OptionNames.VotingTime) - 10);
            }
            else
            {
                GameOptionsManager.Instance.CurrentGameOptions.SetInt(Int32OptionNames.VotingTime, GameOptionsManager.Instance.CurrentGameOptions.GetInt(Int32OptionNames.VotingTime) + TimeThiefTime);
                TimeThiefTime = 0;
            };
        }));
        
        var agent = new CustomRoles("Limeau.Agent", "Agent", "Recruit players with your impressive work", "When a body killed by the Agent is reported, the reporter will become a Madmate.", "#ff1919", RoleTypes.Impostor, RoleCategories.ImpostorSupport);
        agent.AddOnReportDeadBody((UnityAction<PlayerControl, PlayerControl>)((PlayerControl reporter, PlayerControl target) =>
        {
            if (Main.RealKillers[target.PlayerId].GetPlayerById().GetCustomRole().RoleName == "Agent") reporter.AddModifier(Main.AllRoles["Madmate"]);
        }));
    }
}