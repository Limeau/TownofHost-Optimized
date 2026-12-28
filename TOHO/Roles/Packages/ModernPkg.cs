using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using InnerNet;
using TOHO;
using UnityEngine;
using UnityEngine.Events;

public static class ModernPkg
{
    public static NumberOptionItem FuryRageTime; 
    public static NumberOptionItem BaneTrapTime; 
    public static NumberOptionItem BaneTrapRadius; 
    public static Vector2 BaneTrap = new Vector2(0, 0);
    public static void SetupCustomRoles()
    {
        var altruist = new CustomRoles("Limeau.Altruist", "Altruist", "Revive players!", "The Altruist can use the Report button to bring a player back to life. The Altruist themselves will die.", "#2f6106", RoleTypes.Crewmate, RoleCategories.CrewmateSupport);
        altruist.AddOnReportDeadBody((UnityAction<PlayerControl, PlayerControl>)((PlayerControl reporter, PlayerControl body) =>
        {
            reporter.MurderPlayer(reporter);
            body.RpcRevive();
        }), isTarget: true, allow: false); 
        altruist.SetupScreenshot("TOHO.Resources.RoleScreenshots.Altruist.png");
        
        var firefighter = new CustomRoles("Limeau.Firefighter", "Firefighter", "Put out fires!", "When the Firefighter does a task, any active critical Sabotages will cease.", "#f55a33", RoleTypes.Crewmate, RoleCategories.CrewmateSupport);
        firefighter.AddOnCompleteTask((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            if (Utils.IsActive(SystemTypes.Laboratory))
            {
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Laboratory, 67);
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Laboratory, 66);
            }
            if (Utils.IsActive(SystemTypes.LifeSupp)) 
            {
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.LifeSupp, 67);
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.LifeSupp, 66);
            }
            if (Utils.IsActive(SystemTypes.Reactor))  
            {
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Reactor, 16);
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Reactor, 17);
            }
            if (Utils.IsActive(SystemTypes.Comms)) 
            {
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Comms, 16);
                ShipStatus.Instance.RpcUpdateSystem(SystemTypes.Comms, 17);
            }
        }), isTarget: true);
        
        var bane = new CustomRoles("Limeau.Bane", "Bane", "Kill players by placing landmines!", "The Bane can place a temporary landmine anywhere on the map. If any player (except the Bane) steps on the landmine before it expires, they will die.", "#ff1919", RoleTypes.Phantom, RoleCategories.ImpostorHindering);
        BaneTrapTime = new NumberOptionItem("Limeau.Bane.TrapTime", "Trap Time", OptionTabs.RoleSetting, 10f, 5f, 25f, 1f,  suffix: NumberOptionSuffixes.Seconds);
        BaneTrapRadius = new NumberOptionItem("Limeau.Bane.Radius", "Trap Radius", OptionTabs.RoleSetting, 1f, 0.25f, 2f, 0.25f,  suffix: NumberOptionSuffixes.Multiplier);
        bane.AddOnVanish((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            if (BaneTrap != new Vector2(0, 0)) return;
            BaneTrap = player.transform.position;
            _ = new LateTask(() =>
            {
                BaneTrap = new Vector2(0, 0);
            }, BaneTrapTime.Value, "Take away Bane trap");
        }), isTarget: true, allow: false);
        bane.AddOnFixedUpdate((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            if (BaneTrap == new Vector2(0, 0)) return;
            foreach (var pc in PlayerControl.AllPlayerControls.ToArray().Where(x => x != player && Vector2.Distance(x.transform.position, BaneTrap) <= BaneTrapRadius.Value))
            {
                pc.MurderPlayer(pc);
                Main.RealKillers[pc.PlayerId] = player.PlayerId;
            }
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

        var revenant = new CustomRoles("Limeau.Revenant", "Revenant", "Find another role, this one sucks", "When the Revenant is killed, they will instead kill their killer and take the role of the killer.", "#FA9F16", RoleTypes.Crewmate, RoleCategories.NeutralBenign);
        revenant.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            target.SetCustomRole(killer.GetCustomRole());
            killer.SetCustomRole(revenant);
            target.MurderPlayer(killer);
            Main.RealKillers[target.PlayerId] = target.PlayerId;
        }), isTarget: true, allow: false);
        
        var vaporizer = new CustomRoles("Limeau.Vaporizer", "Vaporizer", "Vaporize players!", "The Vaporizer can use the kill button to erase a player from a game, effectively killing them without them leaving a body.", "#16FAA2", RoleTypes.Impostor, RoleCategories.NeutralKilling);
        vaporizer.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            target.Vaporize();
            killer.ResetKillCooldown();
            Main.RealKillers[target.PlayerId] = killer.PlayerId;
        }), isKiller: true, allow: false);

        var radar = new CustomRoles("Limeau.Radar", "Radar", "See where the nearest person is!", "The Radar will be alerted on where the nearest player is.", "#00ff00", RoleTypes.Crewmate, RoleCategories.Modifier);
        radar.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            RadarLoop(player);
        }));
        radar.AddOnAfterMeeting((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            RadarLoop(player);
        }));
        void RadarLoop(PlayerControl player)
        {
            if (MeetingHud.Instance != null || AmongUsClient.Instance.GameState != InnerNetClient.GameStates.Started || player.Data.IsDead || !PlayerControl.AllPlayerControls.ToArray().Any(x => !x.Data.IsDead && x != player)) return;
            var pos = (Vector2)player.transform.position;
            Vector2 secondPos = new(10384830, 2948739875823957585);

            foreach (var pc in PlayerControl.AllPlayerControls.ToArray().Where(x => !x.Data.IsDead && x != player))
            {
                if (Mathf.Approximately(secondPos.y, 2948739875823957585))
                {
                    secondPos = pc.transform.position;
                    continue;
                }
                if (Vector2.Distance(secondPos, pos) < Vector2.Distance(pc.transform.position, pos)) secondPos = pc.transform.position;
            }
            
            var arrow = pos.GetArrow(secondPos);
            
            player.RpcSetNameLocal($"<color=#00ff00>{arrow}</color>");

            _ =  new LateTask(() =>
            {
                player.SetNameWithRole();
            }, 2f);
            _ =  new LateTask(() =>
            {
                RadarLoop(player);
            }, 4f);
        }
        
        var evader = new CustomRoles("Limeau.Evader", "Evader", "You are immune to ejections!", "The Evader cannot be voted in meetings.", "#e08036", RoleTypes.Crewmate, RoleCategories.Modifier);
        evader.AddOnVote((UnityAction<PlayerControl, PlayerControl>)((PlayerControl voter, PlayerControl target) => { }), isTarget: true, allow: false);
        evader.SetupScreenshot("TOHO.Resources.RoleScreenshots.Evader.png");
    }
}

