using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine;
using UnityEngine.Events;
using Random = System.Random;

public static class NeutralKilling
{
    public static List<PlayerControl> ArsonistDoused = [];
    
    public static NumberOptionItem FuryRageTime;
    
    public static List<PlayerControl> Glitched = [];
    public static NumberOptionItem GlitchDuration;

    public static PlayerControl JackalRecruit;
    
    public static List<PlayerControl> PelicanEaten = [];
    
    public static NumberOptionItem WerewolfRange;
    public static void SetupCustomRoles()
    {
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
        
        var fury = new CustomRoles("Limeau.Fury", "Fury", "Go on a killing spree!", "The Fury can use the Vanish button to rage. During rage, they have no kill cooldown and are twice as fast. Everyone will be alerted when the Fury is in Rage.", "#ff1919", RoleTypes.Phantom, RoleCategories.ImpostorKilling);
        FuryRageTime = new NumberOptionItem("Limeau.Fury.RageTime", "Rage Time", OptionTabs.RoleSetting, 5f, 3f, 15f, 2f,  suffix: NumberOptionSuffixes.Seconds);
        fury.SetupAdvancedNumberOption(FuryRageTime);
        fury.AddOnVanish((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            var kcd = CustomGameOptionsManager.PlayerOptions[player].GetFloat(FloatOptionNames.KillCooldown);
            player.SetKillCooldown(0);
            player.SetSpeed(CustomGameOptionsManager.PlayerOptions[player].GetFloat(FloatOptionNames.PlayerSpeedMod) * 2);
            foreach (var pc in PlayerControl.AllPlayerControls)
            {
                pc.RpcSetNameLocal("The Fury is enraged!");
            }

            _ = new LateTask(() =>
            {
                player.SetKillCooldown(kcd);
                player.SetSpeed(CustomGameOptionsManager.PlayerOptions[player].GetFloat(FloatOptionNames.PlayerSpeedMod) / 2);
                foreach (var pc in PlayerControl.AllPlayerControls)
                {
                    pc.SetNameWithRole();
                }
            }, FuryRageTime.Value, "Fury End");
        }), isTarget: true, allow: false);
        
        var glitch = new CustomRoles("Limeau.Glitch", "Glitch", "Prevent players from calling a meeting!", "The Glitch can shapeshift into someone to temporarily prevent them from calling any meetings.", "#00ff00", RoleTypes.Shapeshifter, RoleCategories.NeutralKilling);
        glitch.SetupScreenshot("TOHO.Resources.RoleScreenshots.glitch1.png");
        glitch.SetupScreenshot("TOHO.Resources.RoleScreenshots.glitch2.png");
        glitch.SetupScreenshot("TOHO.Resources.RoleScreenshots.glitch3.png");
        glitch.SetupScreenshot("TOHO.Resources.RoleScreenshots.glitch4.png");
        glitch.SetupScreenshot("TOHO.Resources.RoleScreenshots.glitch5.png");
        glitch.SetupScreenshot("TOHO.Resources.RoleScreenshots.glitch6.png");
        glitch.SetupScreenshot("TOHO.Resources.RoleScreenshots.glitch7.png");
        glitch.SetupScreenshot("TOHO.Resources.RoleScreenshots.glitch8.png");
        glitch.SetupScreenshot("TOHO.Resources.RoleScreenshots.glitch9.png");
        GlitchDuration = new NumberOptionItem("Limeau.Glitch.Duration", "Glitch Duration", OptionTabs.RoleSetting, 10f, 5f, 20f, 1f,  suffix: NumberOptionSuffixes.Seconds);
        glitch.SetupAdvancedNumberOption(GlitchDuration);
        glitch.AddOnShapeshift((UnityAction<PlayerControl, PlayerControl>)((PlayerControl ss, PlayerControl target) =>
        {
            if (!Glitched.Contains(target))
            {
                Glitched.Add(target);
                _ = new LateTask(() =>
                {
                    Glitched.Remove(target);
                }, GlitchDuration.Value, "Remove Glitch");
            }
        }), isTarget: true, allow: false);
        glitch.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            Glitched.Clear();
        }));
        glitch.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            if (!Glitched.Contains(player)) player.RpcCallEmergencyMeeting(null);
        }), allow: false);
        glitch.AddOnReportDeadBody((UnityAction<PlayerControl, PlayerControl>)((PlayerControl player, PlayerControl info) =>
        {
            if (!Glitched.Contains(player)) player.RpcCallEmergencyMeeting(info.Data);
        }), allow: false);

        
        var jackal = new CustomRoles("Limeau.Jackal", "Jackal", "Win the game on your own accord", "The Jackal needs to survive until the end and kill everyone to win. The first player the Jackal attempts to murder will be recruited to their team.", "#16C4DB", RoleTypes.Impostor, RoleCategories.NeutralKilling);
        var recruit = new CustomRoles("Limeau.Recruit", "Recruit", "Win the game on your own accord", "The Recruit is the Jackal's sidekick. The Recruit will win with the Jackal.", "#16C4DB", RoleTypes.Impostor, RoleCategories.Modifier, isHidden: true, betrayalBase: jackal);
        jackal.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            JackalRecruit = null;
        }));
        jackal.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            if (JackalRecruit == null) 
            {
                killer.ResetKillCooldown();
                Main.Modifiers[target.PlayerId].Add(recruit);
                target.SetNameWithRole(killer);
                killer.SetNameWithRole(target);
            }
            else
            {
                Main.RealKillers[target.PlayerId] = killer.PlayerId;
                killer.MurderPlayer(target);
                killer.ResetKillCooldown();
            }
        }), isKiller: true, allow: false);
        jackal.AddOnEndGame((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            if (GameEndCheckerForNormal.Winners.Contains(player.PlayerId))
            {
                GameEndCheckerForNormal.Winners.Add(JackalRecruit.PlayerId);
            }
        }));
        
        var pelican = new CustomRoles("Limeau.Pelican", "Pelican", "Eat players to kill them!", "The Pelican can use its kill button to kill a player without a body, eating them. But if the Pelican dies, everyone who was eaten during the round comes back to life, exploding out of the pelican's body!", "#e8f556", RoleTypes.Impostor, RoleCategories.NeutralKilling);
        pelican.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            PelicanEaten.Add(target);
            target.Vaporize();
            killer.ResetKillCooldown();
            Main.RealKillers[target.PlayerId] = killer.PlayerId;
        }), isKiller: true, allow: false);
        pelican.AddOnFixedUpdate((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            if (player.Data.IsDead && PelicanEaten.Any())
            {
                foreach (var vomit in PelicanEaten)
                {
                    vomit.RpcRevive();
                }
                PelicanEaten.Clear();
            }
        })); 
        pelican.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            PelicanEaten.Clear();
        }));
        pelican.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            PelicanEaten.Clear();
        }));
        
        var vaporizer = new CustomRoles("Limeau.Vaporizer", "Vaporizer", "Vaporize players!", "The Vaporizer can use the kill button to erase a player from a game, effectively killing them without them leaving a body.", "#16FAA2", RoleTypes.Impostor, RoleCategories.NeutralKilling);
        vaporizer.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            target.Vaporize();
            killer.ResetKillCooldown();
            Main.RealKillers[target.PlayerId] = killer.PlayerId;
        }), isKiller: true, allow: false);
        vaporizer.SetupScreenshot();
        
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
    }
}