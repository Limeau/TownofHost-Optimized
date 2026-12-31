using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine.Events;

public static class NeutralIndependent
{
    public static PlayerControl ExeTarget;
    
    public static PlayerControl InnoTarget;
    
    public static int VectorCount;
    public static NumberOptionItem VectorVentsRequired;
    public static NumberOptionItem VectorCooldown;
    
    public static int VultureBodies;
    public static NumberOptionItem VultureBodiesToEat;
    public static void SetupCustomRoles()
    {
        var cultist = new CustomRoles("Limeau.Cultist", "Cultist", "Recruit players and outnumber everyone else!", "The Cultist can use the kill button to recruit a player. That player now belongs to their team. Recruit enough players to outnumber all of the other players. When all players have been outnumbered and there are no non-recruited Killers remaining, the Cultist wins.", "#9132a8", RoleTypes.Impostor, RoleCategories.NeutralIndependent);
        var charmed = new CustomRoles("Limeau.Charmed", "Charmed", "Charmed by the Cultist", "You have been recruited by the Cultist.\n\nThe Cultist can use the kill button to recruit a player. That player now belongs to their team. Recruit enough players to outnumber all of the other players. When all players have been outnumbered and there are no non-recruited Killers remaining, the Cultist wins.", "#9132a8", RoleTypes.Crewmate, RoleCategories.Modifier, isHidden: true, betrayalBase: cultist);
        
        cultist.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl pc, PlayerControl charmedplayer) =>
        {
            pc.ResetKillCooldown();
            charmedplayer.AddModifier(charmed);
        }), isKiller: true, allow: false);
        
        cultist.AddOnFixedUpdate((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            List<byte> cultPlayers = [];
            List<byte> nonCultPlayers = [];
            foreach (var player in PlayerControl.AllPlayerControls)
            {
                if (player.Data.IsDead) continue;
                if (Main.Modifiers[player.PlayerId].Contains(charmed) || player == a) cultPlayers.Add(player.PlayerId);
                else
                {
                    nonCultPlayers.Add(player.PlayerId);
                    if (player.IsPlayerCoven() || player.IsPlayerImpostor() || player.IsPlayerNeutralKiller()) return;
                }
            }

            if (cultPlayers.Count >= nonCultPlayers.Count)
            {
                Utils.WinTheGame(cultPlayers);
            }
        }));
        
        var executioner = new CustomRoles("Limeau.Executioner", "Executioner", "Get your target ejected!", "The Executioner wins if their assigned target gets ejected during a meeting. If their target dies in another fashion, they will be assigned a new target. The target will be marked with a ♦ symbol.", "#818d91", RoleTypes.Crewmate, RoleCategories.NeutralIndependent);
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
        
        var god = new CustomRoles("Limeau.God", "God", "Control the entire game!", "The God is able to see everyone's roles. If the God survives until the end of the game, they will win alone. However, every meeting, every player will be informed of the God's presence.", "#DBAA16", RoleTypes.Crewmate, RoleCategories.NeutralIndependent);
        god.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            GuessManager.BlacklistedGuessers.Add(player);
            
            if (!player.Data.IsDead)  PlayerControl.AllPlayerControls.ToArray().FirstOrDefault(x => !x.Data.IsDead).SendChatMessage("At the start of this meeting, the God is still alive!", "<color=DBAA16>Divine Intervention</color>", toAll: true);
            foreach (var pc in PlayerControl.AllPlayerControls)
            {
                player.SetNameWithRole(pc);
            }
        }));
        god.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl player) =>
        { 
            foreach (var pc in PlayerControl.AllPlayerControls) 
            { 
                player.SetNameWithRole(pc);
            }
        }));
        god.AddOnEndGame((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            if (!player.Data.IsDead)
            {
                GameEndCheckerForNormal.Winners.Clear();
                GameEndCheckerForNormal.Winners.Add(player.PlayerId);
            }
        }));
        
        var innocent = new CustomRoles("Limeau.Innocent", "Innocent", "Frame someone to win the game!", "As the Innocent, you can use your kill button on someone to make them kill you. If that player is ejected in the next meeting, you will win the game.", "#78613D", RoleTypes.Impostor, RoleCategories.NeutralIndependent);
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
        
        var jester = new CustomRoles("Limeau.Jester", "Jester", "Get ejected to win",
            "The Jester wins by being ejected from a meeting.", "#ff3385", RoleTypes.Crewmate, RoleCategories.NeutralIndependent);
        jester.AddOnEject((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            List<byte> win = [];
            win.Add(a.PlayerId);
            Utils.WinTheGame(win);
        }), true);
        jester.SetupScreenshot();
        
        var vector = new CustomRoles("Limeau.Vector", "Vector", "Vent enough times to win",
            "The Vector wins by venting a certain number times.", "#E38214", RoleTypes.Engineer, RoleCategories.NeutralIndependent);
        VectorVentsRequired = new NumberOptionItem("Limeau.Vector.VentsRequired", "Vents required to win", OptionTabs.RoleSetting, 50f, 5f, 100f, 5f,  suffix: NumberOptionSuffixes.Multiplier);
        VectorCooldown = new NumberOptionItem("Limeau.Vector.Cooldown", "Vent cooldown", OptionTabs.RoleSetting, 1f, 0f, 10f, 1f,  suffix: NumberOptionSuffixes.Seconds);
        vector.SetupAdvancedNumberOption(VectorVentsRequired);
        vector.SetupAdvancedNumberOption(VectorCooldown);
        vector.AddOnEnterVent((UnityAction<PlayerControl, Vent>)((PlayerControl a, Vent vent) =>
        {
            VectorCount++;

            if (VectorCount >= VectorVentsRequired.Value)
            {
                List<byte> win = [];
                win.Add(a.PlayerId);
                VectorCount = 0;
                Utils.WinTheGame(win);
            }
        }), true);
        vector.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            a.SetEngineerCooldown(VectorCooldown.Value);
        }));
        
        VultureBodiesToEat = new NumberOptionItem("Limeau.Vulture.BodiesToEat", "Bodies needed to win the game", OptionTabs.RoleSetting, 3f, 1f, 5f, 1f);
        var vulture = new CustomRoles("Limeau.Vulture", "Vulture", "Eat dead bodies", "The Vulture will win if they eat a certain amount of bodies (set by the host). Use the report button to eat a dead body. After a body is eaten, it cannot be reported.", "#81F55D", RoleTypes.Crewmate, RoleCategories.NeutralIndependent);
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
        
        var workaholic = new CustomRoles("Limeau.Workaholic", "Workaholic", "Complete your tasks, doesn't matter if you live or die!", "When the Workaholic completes their tasks, they will win the game alone, whether dead or alive. Everyone will be able to see who the Workaholic is.", "#c91646", RoleTypes.Engineer, RoleCategories.NeutralIndependent);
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
    }
}