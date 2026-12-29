using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine;
using UnityEngine.Events;

public static class AdvancedPkg
{
    public static NumberOptionItem StealthRange;
    public static NumberOptionItem StealthBlindTimer;
    public static NumberOptionItem ValkyrieTimer;
    public static bool ValkyrieIsActive;
    public static PlayerControl ValkyrieTgt;
    public static float PuppetTargetKcd;
    public static CustomRoles PuppetTargetRole;
    public static PlayerControl JackalRecruit;
    public static void SetupCustomRoles()
    {
        var druid = new CustomRoles("Limeau.Druid", "Druid", "You can shapeshift into other players!", "The Druid is a Crewmate with the ability to Shapeshift into other players.", "#578a70", RoleTypes.Shapeshifter, RoleCategories.CrewmatePower);

        var valkyrie = new CustomRoles("Limeau.Valkyrie", "Valkyrie", "Kill your killer to stay alive!", "When the Valkyrie is killed, they will be teleported to another spot on the map. They have a certain amount of time to find their killer and kill them to stay alive.", "#fcc708", RoleTypes.Impostor, RoleCategories.CrewmateKilling);
        valkyrie.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            if (ValkyrieIsActive && target == ValkyrieTgt)
            {
                ValkyrieTgt = null;
                ValkyrieIsActive = false;
                Main.RealKillers[target.PlayerId] = killer.PlayerId;
                killer.MurderPlayer(target);
            }
        }), isKiller: true, allow: false);
        valkyrie.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            ValkyrieIsActive = true;
            ValkyrieTgt = killer;
            killer.RpcTeleport(Utils.GetRandomVent().transform.position);
            killer.RpcSetNameLocal("Hide from the Valkyrie!");
            target.RpcSetNameLocal($"You have {ValkyrieTimer.Value} seconds to kill {Main.PlayerNames[killer.PlayerId]}");
            _ = new LateTask(() =>
            {
                killer.SetNameWithRole();
                target.SetNameWithRole();
                if (ValkyrieIsActive)
                {
                    ValkyrieTgt = null;
                    ValkyrieIsActive = false;
                    Main.RealKillers[target.PlayerId] = killer.PlayerId;
                    target.MurderPlayer(target);
                }
            }, ValkyrieTimer.Value, "End Valkyrie action");
        }), isTarget: true, allow: false);
        valkyrie.SetupAdvancedNumberOption(ValkyrieTimer);
        
        var stealth = new CustomRoles("Limeau.Stealth", "Stealth", "Hide your kills from everyone in the room!", "When the Stealth kills, everyone around the Stealth will be blinded for a set amount of time.", "#ff1919", RoleTypes.Impostor, RoleCategories.ImpostorConcealing);
        StealthRange = new NumberOptionItem("Limeau.Stealth.Range", "Range of blindness", OptionTabs.RoleSetting, 1.5f, 0.5f, 5f, 0.5f,  suffix: NumberOptionSuffixes.Multiplier);
        StealthBlindTimer = new NumberOptionItem("Limeau.Stealth.BlindTimer", "Time that blindness lasts", OptionTabs.RoleSetting, 5f, 2f, 15f, 1f,  suffix: NumberOptionSuffixes.Seconds);
        stealth.SetupAdvancedNumberOption(StealthRange);
        stealth.SetupAdvancedNumberOption(StealthBlindTimer);
        stealth.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => !x.Data.IsDead && x != killer && Vector2.Distance(x.transform.position, target.transform.position) < StealthRange.Value))
            {
                var tmpvision = player.GetCustomRole().Basis.IsKillButton() ?  CustomGameOptionsManager.PlayerOptions[player].GetFloat(FloatOptionNames.ImpostorLightMod) : CustomGameOptionsManager.PlayerOptions[player].GetFloat(FloatOptionNames.CrewLightMod);
                player.SetVision(0);
                _ = new LateTask(() =>
                {
                    player.SetVision(tmpvision);
                }, StealthBlindTimer.Value, "Stealth Remove Blind");
            }
        }), isKiller: true);

        var puppet_target = new CustomRoles("Limeau.PuppeteerTarget", "Puppeteer Target", "Target of the Puppeteer", "Target of the Puppeteer", "#ff1919", RoleTypes.Impostor, RoleCategories.NeutralEvil, isHidden: true);
        var puppeteer = new CustomRoles("Limeau.Puppeteer", "Puppeteer", "Use other players to your advantage!", "The Puppeteer can use the kill button to force a player to murder someone else. If the player does not murder someone in time, they will die.", "#ff1919", RoleTypes.Impostor, RoleCategories.ImpostorKilling);
        puppeteer.SetupScreenshot();
        puppeteer.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            killer.ResetKillCooldown();
            PuppetTargetRole = Main.CustomRoles[target.PlayerId];
            Main.CustomRoles[target.PlayerId] = puppet_target;
            target.RpcSetNameLocal("Kill someone in 5 seconds to survive");
            target.RpcSetRoleBasis(RoleTypes.Impostor);
            PuppetTargetKcd = CustomGameOptionsManager.PlayerOptions[target].GetFloat(FloatOptionNames.KillCooldown);
            target.SetKillCooldown(0);

            _ = new LateTask(() =>
            {
                if (target.GetCustomRole() == puppet_target)
                {
                    Main.CustomRoles[target.PlayerId] = PuppetTargetRole;
                    target.RpcSetRoleBasis(PuppetTargetRole.Basis);
                    target.SetNameWithRole();
                    target.SetKillCooldown(PuppetTargetKcd);
                    Main.RealKillers[target.PlayerId] = killer.PlayerId;
                    target.MurderPlayer(target);
                }
            }, 5f, "Puppet End");
        }), isKiller: true, allow: false);
        puppet_target.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            Main.CustomRoles[killer.PlayerId] = PuppetTargetRole;
            killer.RpcSetRoleBasis(PuppetTargetRole.Basis);
            killer.SetNameWithRole();
            killer.SetKillCooldown(PuppetTargetKcd);
        }), isKiller: true);

        var god = new CustomRoles("Limeau.God", "God", "Control the entire game!", "The God is able to see everyone's roles. If the God survives until the end of the game, they will win alone. However, every meeting, every player will be informed of the God's presence.", "#DBAA16", RoleTypes.Crewmate, RoleCategories.NeutralChaos);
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
        
        var jackal = new CustomRoles("Limeau.Jackal", "Jackal", "Win the game on your own accord", "The Jackal needs to survive until the end and kill everyone to win. The first player the Jackal attempts to murder will be recruited to their team.", "#16C4DB", RoleTypes.Impostor, RoleCategories.NeutralKilling);
        var recruit = new CustomRoles("Limeau.Recruit", "Recruit", "Win the game on your own accord", "The Recruit is the Jackal's sidekick. The Recruit will win with the Jackal.", "#16C4DB", RoleTypes.Impostor, RoleCategories.Modifier, isHidden: true);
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
        
        var necroview = new CustomRoles("Limeau.Necroview", "Necroview", "See the teams of dead players!", "The Necroview can see colors on the names of dead players. Red means they were an Impostor, Cyan means they were a Crewmate, Purple means they were a Coven, and Gray means they were a Neutral.", "#3238a8", RoleTypes.Crewmate, RoleCategories.Modifier);
        necroview.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            foreach (var pc in PlayerControl.AllPlayerControls.ToArray().Where(x => x.Data.IsDead))
            {
                var s = "<color=";
                switch (pc.GetCustomRoleTeam())
                {
                    case Custom_Team.Impostor:
                        s += "#ff1919";
                        break;
                    case Custom_Team.Crewmate:
                        s += "#00ffff";
                        break;
                    case Custom_Team.Coven:
                        s += "#A634BF";
                        break;
                    case Custom_Team.Neutral:
                        s += "#808080";
                        break;
                }
                s += ">";
                s += Main.PlayerNames[pc.PlayerId];
                s += "</color>";
                player.RpcSetNameSpecific(pc, s);
            }
        }));
        necroview.AddOnAfterMeeting((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            foreach (var pc in PlayerControl.AllPlayerControls)
            {
                player.RpcSetNameSpecific(pc, Main.PlayerNames[pc.PlayerId]);
            }
        }));
        
        var egoist = new CustomRoles("Limeau.Egoist", "Egoist", "Win the game on your own and steal it from your team!", "When the Egoist wins the game, no one else on their team will. They will win alone.", "#16DB8C", RoleTypes.Crewmate, RoleCategories.Modifier);
        egoist.AddOnEndGame((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            if (!pc.Data.IsDead)
            {
                if (GameEndCheckerForNormal.Winners.Contains(pc.PlayerId)) 
                {
                    GameEndCheckerForNormal.Winners.Clear();
                    GameEndCheckerForNormal.Winners.Add(pc.PlayerId);
                } 
            }
        }));
    }
}