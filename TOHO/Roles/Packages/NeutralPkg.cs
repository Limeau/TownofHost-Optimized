using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine;
using UnityEngine.Events;
using Random = System.Random;

public static class NeutralPkg
{
    public static PlayerControl ExeTarget;
    public static PlayerControl LawyerTarget;
    public static PlayerControl InnoTarget;
    public static int VultureBodies;
    public static NumberOptionItem VultureBodiesToEat;
    public static NumberOptionItem WerewolfRange;
    public static List<PlayerControl> ArsonistDoused = [];
    public static void SetupCustomRoles()
    {
        var executioner = new CustomRoles("Limeau.Executioner", "Executioner", "Get your target ejected!", "The Executioner wins if their assigned target gets ejected during a meeting. If their target dies in another fashion, they will be assigned a new target. The target will be marked with a ♦ symbol.", "#818d91", RoleTypes.Crewmate, RoleCategories.NeutralEvil);
        executioner.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            List<PlayerControl> rand = [];
            foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => Main.CustomRoles[x.PlayerId].RoleName != "Executioner")) rand.Add(player);
            var rng = new Random();
            ExeTarget = rand[rng.Next(rand.Count)];
            string s = Main.PlayerNames[ExeTarget.PlayerId];
            s += " <color=#58a388>♦</color>";
            a.RpcSetNameSpecific(ExeTarget, s);
        }));
        executioner.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            if (ExeTarget == null || ExeTarget.Data.IsDead)
            {
                a.RpcSetNameSpecific(ExeTarget, Main.PlayerNames[ExeTarget.PlayerId]);
                List<PlayerControl> rand = [];
                foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => Main.CustomRoles[x.PlayerId].RoleName != "Executioner")) rand.Add(player);
                var rng = new Random();
                ExeTarget = rand[rng.Next(rand.Count)];
            }
            a.SendChatMessage($"Reminder: Your target is {Main.PlayerNames[ExeTarget.PlayerId]}", "Executioner Message");
        }));
        executioner.AddOnAfterMeeting((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            if (ExeTarget == null || ExeTarget.Data.IsDead)
            {
                a.RpcSetNameSpecific(ExeTarget, Main.PlayerNames[ExeTarget.PlayerId]);
                List<PlayerControl> rand = [];
                foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => Main.CustomRoles[x.PlayerId].RoleName != "Executioner")) rand.Add(player);
                var rng = new Random();
                ExeTarget = rand[rng.Next(rand.Count)];
            }
        }));
        executioner.AddOnEject((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            if (a == ExeTarget)
            {
                List<byte> win = [];
                foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => Main.CustomRoles[x.PlayerId].RoleName == "Executioner")) win.Add(player.PlayerId);
                Utils.WinTheGame(win);
            }
        }));
        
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
        
        var opportunist = new CustomRoles("Limeau.Opportunist", "Opportunist", "Stay alive until the end...", "The Opportunist will win if they are alive at the end of the game.", "#81F55D", RoleTypes.Crewmate, RoleCategories.NeutralBenign);
        opportunist.AddOnEndGame((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            if (!pc.Data.IsDead)
            {
                if (!GameEndCheckerForNormal.Winners.Contains(pc.PlayerId)) GameEndCheckerForNormal.Winners.Add(pc.PlayerId);
            } 
        }));

        VultureBodiesToEat = new NumberOptionItem("Limeau.Vulture.BodiesToEat", "Bodies needed to win the game", OptionTabs.RoleSetting, 3f, 1f, 5f, 1f);
        var vulture = new CustomRoles("Limeau.Vulture", "Vulture", "Eat dead bodies", "The Vulture will win if they eat a certain amount of bodies (set by the host). Use the report button to eat a dead body. After a body is eaten, it cannot be reported.", "#81F55D", RoleTypes.Crewmate, RoleCategories.NeutralEvil);
        vulture.SetupAdvancedNumberOption(VultureBodiesToEat);
        vulture.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            VultureBodies = 0;
        }));
        vulture.AddOnReportDeadBody((UnityAction<PlayerControl, PlayerControl>)((PlayerControl pc, PlayerControl deadBody) =>
        {
            VultureBodies++;
            PlayerControlPatch.UnreportableBodies.Add(deadBody.PlayerId);
            if (VultureBodies >= VultureBodiesToEat.Value)
            {
                List<byte> a = [];
                a.Add(pc.PlayerId);
                Utils.WinTheGame(a);
            }
        }), isReporter: true, allow: false);

        var innocent = new CustomRoles("Limeau.Innocent", "Innocent", "Frame someone to win the game!", "As the Innocent, you can use your kill button on someone to make them kill you. If that player is ejected in the next meeting, you will win the game.", "#78613D", RoleTypes.Impostor, RoleCategories.NeutralChaos);
        innocent.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            InnoTarget = null;
        }));
        innocent.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl pc, PlayerControl framed) =>
        {
            InnoTarget = framed;
            framed.MurderPlayer(pc);
        }), isKiller: true, allow: false);
        innocent.AddOnEject((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            if (a == InnoTarget)
            {
                List<byte> win = [];
                foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => Main.CustomRoles[x.PlayerId].RoleName == "Innocent")) win.Add(player.PlayerId);
                Utils.WinTheGame(win);
            }
            else InnoTarget = null;
        }));

        WerewolfRange = new NumberOptionItem("Limeau.Werewolf.Range", "Explosion Radius", OptionTabs.RoleSetting, 1f, 0.25f, 2f, 0.25f,  suffix: NumberOptionSuffixes.Multiplier);
        var werewolf = new CustomRoles("Limeau.Werewolf", "Werewolf", "Murder players in bursts", "When the Werewolf kills someone, everyone witin a certain range of the kill (except the Werewolf) will die.", "#4233CC", RoleTypes.Impostor, RoleCategories.NeutralKilling);
        werewolf.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => !x.Data.IsDead && x != killer && Vector2.Distance(x.transform.position, target.transform.position) < WerewolfRange.Value))
            {
                player.MurderPlayer(player);
                Main.RealKillers[player.PlayerId] = killer.PlayerId;
            }
        }), isKiller: true);
        werewolf.SetupAdvancedNumberOption(WerewolfRange);
        
        var workaholic = new CustomRoles("Limeau.Workaholic", "Workaholic", "Complete your tasks, doesn't matter if you live or die!", "When the Workaholic completes their tasks, they will win the game alone, whether dead or alive. Everyone will be able to see who the Workaholic is.", "#c91646", RoleTypes.Engineer, RoleCategories.NeutralEvil);
        workaholic.AddOnCompleteTask((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            if (a.AllTasksCompleted())
            {
                List<byte> win = [];
                win.Add(a.PlayerId);
                Utils.WinTheGame(win);
            }
        }), isTarget: true);
        workaholic.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            a.SetNameWithRole(toAll: true);
        }));
        workaholic.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            a.SetNameWithRole(toAll: true);
        }));

        var arsonist = new CustomRoles("Limeau.Arsonist", "Arsonist", "Light everyone on fire!", "The Arsonist can use the kill button to douse a player. All doused players will die after the Arsonist presses the Vanish button.", "#c96416", RoleTypes.Phantom, RoleCategories.NeutralKilling);
        arsonist.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            killer.ResetKillCooldown();
            if (!ArsonistDoused.Contains(target)) ArsonistDoused.Add(target);
        }), isKiller: true, allow: false);
        arsonist.AddOnVanish((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            foreach (var burntToACrisp in ArsonistDoused)
            {
                burntToACrisp.MurderPlayer(burntToACrisp);
                Main.RealKillers[burntToACrisp.PlayerId] = a.PlayerId;
            }
            ArsonistDoused.Clear();
        }), isTarget: true, allow: false);
        arsonist.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            ArsonistDoused.Clear();
        }));
    }
}