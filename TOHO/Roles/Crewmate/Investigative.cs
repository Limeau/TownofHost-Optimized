using System.Linq;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine.Events;

public static class CrewmateInvestigative
{
    public static bool SnitchActive;

    public static void SetupCustomRoles()
    {
        var doctor = new CustomRoles("Limeau.Doctor", "Doctor", "See which role killed players",
            "The Doctor can see the role that dead players were killed by.", "#32a89d", RoleTypes.Scientist,
            RoleCategories.CrewmateInvestigative);
        doctor.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl seer) =>
        {
            foreach (var pc in PlayerControl.AllPlayerControls)
            {
                if (pc.Data.IsDead)
                {
                    var s = Main.PlayerNames[pc.PlayerId];
                    s += "\n<size=70%>";
                    if (Main.RealKillers.ContainsKey(pc.PlayerId))
                    {
                        var role = Utils.GetPlayerById(Main.RealKillers[pc.PlayerId]).GetCustomRole();
                        s += $"<color={role.RoleColor}>";
                        s += role.RoleName;
                        s += "</color>";
                    }
                    else s += "(No killer)";

                    s += "</size>";
                    seer.RpcSetNameSpecific(pc, s);
                }
            }
        }));
        doctor.AddOnAfterMeeting((UnityAction<PlayerControl>)((PlayerControl seer) =>
        {
            foreach (var pc in PlayerControl.AllPlayerControls)
            {
                if (pc.Data.IsDead)
                {
                    seer.RpcSetNameSpecific(pc, Main.PlayerNames[pc.PlayerId]);
                }
            }
        }));
        
        var snitch = new CustomRoles("Limeau.Snitch", "Snitch", "Find the Impostors alone",
            "The Snitch can finish their tasks to be instantly aware of which players are Impostors. They must call a meeting to receive their information. Be careful, because when the Snitch completes their tasks, Impostors will get an alert!",
            "#7FDB5A", RoleTypes.Crewmate, RoleCategories.CrewmateInvestigative);
        snitch.SetupScreenshot($"TOHO.Resources.RoleScreenshots.Snitch-v2.png");
        snitch.AddOnCompleteTask((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            if (player.AllTasksCompleted())
            {
                foreach (var playerb in PlayerControl.AllPlayerControls.ToArray().Where(x => x.GetCustomRoleTeam() == Custom_Team.Impostor && !x.Data.IsDead))
                {
                    playerb.RpcSetNameLocal($"<color=#7fdb5a>Find the Snitch\nKill {Main.PlayerNames[player.PlayerId]}</color>");
                    _ = new LateTask(() =>
                    {
                        playerb.SetNameWithRole();
                    }, 5f, "Reset after Snitch");
                }
                SnitchActive = true;
            }
        }), isTarget: true);
        snitch.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            var text = "Congratulations on finding the Impostors!\nThe Impostors are:";
            foreach (var playerb in PlayerControl.AllPlayerControls.ToArray().Where(x => x.GetCustomRoleTeam() == Custom_Team.Impostor))
            {
                text += "\n";
                text += Main.PlayerNames[playerb.PlayerId];
            }
            if (SnitchActive) player.SendChatMessage(text);
        }));
        snitch.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            SnitchActive = false;
        }));
    }
}