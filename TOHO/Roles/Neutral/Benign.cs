using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine.Events;

public static class NeutralBenign
{
    public static PlayerControl LawyerTarget;
    public static void SetupCustomRoles()
    {
        var lawyer = new CustomRoles("Limeau.Lawyer", "Lawyer", "Stick with your target until the end!", "The Lawyer will win with their target, no matter what. The target will be marked with a ♦ symbol.", "#58a388", RoleTypes.Crewmate, RoleCategories.NeutralBenign);
        lawyer.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            List<PlayerControl> rand = [];
            foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => Main.CustomRoles[x.PlayerId].RoleName != "Lawyer")) rand.Add(player);
            var rng = new Random();
            LawyerTarget = rand[rng.Next(rand.Count)];
        }));
        lawyer.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            if (LawyerTarget != null) a.SendChatMessage($"Reminder: Your target is {Main.PlayerNames[LawyerTarget.PlayerId]}", "Lawyer Message");
        }));
        lawyer.AddOnEndGame((UnityAction<PlayerControl>)((PlayerControl law) =>
        {
            if (LawyerTarget == null || !GameEndCheckerForNormal.Winners.Contains(LawyerTarget.PlayerId))
            {
                if (GameEndCheckerForNormal.Winners.Contains(law.PlayerId)) GameEndCheckerForNormal.Winners.Remove(law.PlayerId);
            } 
            else if (GameEndCheckerForNormal.Winners.Contains(LawyerTarget.PlayerId))
            {
                if (!GameEndCheckerForNormal.Winners.Contains(law.PlayerId)) GameEndCheckerForNormal.Winners.Add(law.PlayerId);
            } 
        }));
        lawyer.SetupScreenshot();
        
        var opportunist = new CustomRoles("Limeau.Opportunist", "Opportunist", "Stay alive until the end...", "The Opportunist will win if they are alive at the end of the game.", "#81F55D", RoleTypes.Crewmate, RoleCategories.NeutralBenign);
        opportunist.AddOnEndGame((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            if (!pc.Data.IsDead)
            {
                if (!GameEndCheckerForNormal.Winners.Contains(pc.PlayerId)) GameEndCheckerForNormal.Winners.Add(pc.PlayerId);
            } 
        }));
        
        var revenant = new CustomRoles("Limeau.Revenant", "Revenant", "Find another role, this one sucks", "When the Revenant is killed, they will instead kill their killer and take the role of the killer.", "#FA9F16", RoleTypes.Crewmate, RoleCategories.NeutralBenign);
        revenant.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            target.SetCustomRole(killer.GetCustomRole());
            killer.SetCustomRole(revenant);
            target.MurderPlayer(killer);
            Main.RealKillers[target.PlayerId] = target.PlayerId;
        }), isTarget: true, allow: false);
    }
}