using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine;
using UnityEngine.Events;

public static class ImpostorKilling
{
    public static PlayerControl BountyTarget;
    public static NumberOptionItem BountyMinCd;
    public static NumberOptionItem BountyMaxCd;
    
    public static PlayerControl DetonatorTarget;
    public static NumberOptionItem DetonatorBombRange;
    
    public static bool KamikazeRoundActive;
    public static List<PlayerControl> KamikazeDeathList = [];
    
    public static float PuppetTargetKcd;
    public static CustomRoles PuppetTargetRole;
    
    public static NumberOptionItem VampireCooldown;
    public static NumberOptionItem VampireTimer;
    
    public static List<PlayerControl> WitchCurseList = [];
    public static void SetupCustomRoles()
    {
        BountyMinCd = new NumberOptionItem("Limeau.BountyHunter.MinCd", "Kill cooldown after killing Bounty", OptionTabs.RoleSetting, 10f, 1f, 30f, 1f,  suffix: NumberOptionSuffixes.Seconds);
        BountyMaxCd = new NumberOptionItem("Limeau.BountyHunter.MaxCd", "Kill cooldown after killing another player", OptionTabs.RoleSetting, 45f, 20f, 90f, 1f,  suffix: NumberOptionSuffixes.Seconds);
        
        var bountyhunter = new CustomRoles("Limeau.BountyHunter", "Bounty Hunter", "Kill your bounty and keep a low kill cooldown!", "When the Bounty Hunter kills their target, they will not have a full kill cooldown. When they kill someone else, they will have an extremely high kill cooldown. The target will be marked with a red star.", "#ff1919", RoleTypes.Impostor, RoleCategories.ImpostorKilling);
        bountyhunter.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl hunter) =>
        {
            var i = new System.Random().Next(PlayerControl.AllPlayerControls.ToArray().Where(x => !x.IsPlayerImpostor() && !x.Data.IsDead).Count());
            BountyTarget = PlayerControl.AllPlayerControls.ToArray().Where(x => !x.IsPlayerImpostor() && !x.Data.IsDead).ElementAt(i);
            hunter.RpcSetNameSpecific(BountyTarget, Main.PlayerNames[BountyTarget.PlayerId] + " <color=#ff1919>★</color>");
        }));
        bountyhunter.SetupAdvancedNumberOption(BountyMinCd);
        bountyhunter.SetupAdvancedNumberOption(BountyMaxCd);
        bountyhunter.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl hunter, PlayerControl target) =>
        {
            if (target == BountyTarget) hunter.SetKillCooldown(BountyMinCd.Value);
            else hunter.SetKillCooldown(BountyMaxCd.Value);
            var i = new System.Random().Next(PlayerControl.AllPlayerControls.ToArray().Where(x => !x.IsPlayerImpostor() && !x.Data.IsDead).Count());
            BountyTarget = PlayerControl.AllPlayerControls.ToArray().Where(x => !x.IsPlayerImpostor() && !x.Data.IsDead).ElementAt(i);
            hunter.RpcSetNameSpecific(BountyTarget, Main.PlayerNames[BountyTarget.PlayerId] + " <color=#ff1919>★</color>");
        }), isKiller: true);
        
        var detonator = new CustomRoles("Limeau.Detonator", "Detonator", "Use a player as a Bomb to set off!", "Using your kill button, you can mark a player. Using your Vanish button, you can set the marked player off as a bomb. Everyone near the marked player will die. You cannot kill normally.", "#ff1919", RoleTypes.Phantom, RoleCategories.ImpostorKilling);
        DetonatorBombRange = new NumberOptionItem("Limeau.Detonator.BombRange", "Explosion Radius", OptionTabs.RoleSetting, 1f, 0.25f, 2f, 0.25f,  suffix: NumberOptionSuffixes.Multiplier);
        detonator.SetupAdvancedNumberOption(DetonatorBombRange);
        detonator.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            killer.ResetKillCooldown();
            DetonatorTarget = target;
        }), isKiller: true, allow: false);
        detonator.AddOnVanish((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            if (DetonatorTarget != null && !DetonatorTarget.Data.IsDead)
            {
                DetonatorTarget.MurderPlayer(DetonatorTarget);
                foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => !x.Data.IsDead && Vector2.Distance(x.transform.position, DetonatorTarget.transform.position) < DetonatorBombRange.Value))
                {
                    player.MurderPlayer(player);
                    Main.RealKillers[player.PlayerId] = pc.PlayerId;
                }
                pc.ResetKillCooldown();
            }
        }), isTarget: true, allow: false);
        
        var kamikaze = new CustomRoles("Limeau.Kamikaze", "Kamikaze", "Select players to be sacrificed when you die!", "The Kamikaze can Shapeshift into a player to add them to a list. After the Kamikaze dies, everyone on the list will also die.", "#ff1919", RoleTypes.Shapeshifter, RoleCategories.ImpostorKilling);
        kamikaze.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl kamikazePlayer) =>
        {
            KamikazeDeathList.Clear();
            KamikazeRoundActive = true;
        }));
        kamikaze.AddOnAfterMeeting((UnityAction<PlayerControl>)((PlayerControl kamikazePlayer) =>
        {
            if (kamikazePlayer.Data.IsDead)
            {
                foreach (var death in KamikazeDeathList)
                {
                    death.MurderPlayer(death);
                    Main.RealKillers[death.PlayerId] = kamikazePlayer.PlayerId;
                }
            }
            else
                KamikazeRoundActive = true;
        }));
        kamikaze.AddOnShapeshift((UnityAction<PlayerControl, PlayerControl>)((PlayerControl shifter,
            PlayerControl target) =>
        {
            if (KamikazeRoundActive)
            {
                KamikazeDeathList.Add(target);
                KamikazeRoundActive = false;
            }
        }), isTarget: true, allow: false);
        
        var puppet_target = new CustomRoles("Limeau.PuppeteerTarget", "Puppeteer Target", "Target of the Puppeteer", "Target of the Puppeteer", "#ff1919", RoleTypes.Impostor, RoleCategories.NeutralIndependent, isHidden: true);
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
        
        var sun = new CustomRoles("Limeau.Sun", "Sun", "Random players die as long as you survive!", "When the Sun is alive, after each meeting, a random player (that is not an Impostor) will die.", "#ff1919", RoleTypes.Impostor, RoleCategories.ImpostorKilling);
        sun.AddOnAfterMeeting((UnityAction<PlayerControl>)((PlayerControl theSun) =>
        {
            if (!theSun.Data.IsDead)
            {
                List<PlayerControl> ripToYou = [];
                foreach (var death in PlayerControl.AllPlayerControls.ToArray().Where(x => !x.Data.IsDead && !x.IsPlayerImpostor()))
                {
                    ripToYou.Add(death);
                }

                var i = new System.Random().Next(ripToYou.Count);
                ripToYou[i].Vaporize();
                Main.RealKillers[ripToYou[i].PlayerId] = theSun.PlayerId;
            }
        }));
        sun.SetupScreenshot();
        
        VampireCooldown = new NumberOptionItem("Limeau.Vampire.Cooldown", "Kill cooldown", OptionTabs.RoleSetting, 20f, 1f, 60f, 1f,  suffix: NumberOptionSuffixes.Seconds);
        VampireTimer = new NumberOptionItem("Limeau.Vampire.Timer", "Delay Timer", OptionTabs.RoleSetting, 10f, 1f, 20f, 1f,  suffix: NumberOptionSuffixes.Seconds);
        var vampire = new CustomRoles("Limeau.Vampire", "Vampire", "Kill with a delay", "When the Vampire kills, their kill will be delayed by a certain amount of time before it takes place.", "#ff1919", RoleTypes.Impostor, RoleCategories.ImpostorKilling);
        vampire.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            a.SetKillCooldown(VampireCooldown.Value);
        }));
        vampire.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            killer.ResetKillCooldown();
            _ = new LateTask(() =>
            {
                target.MurderPlayer(target);
                Main.RealKillers[target.PlayerId] = killer.PlayerId;
            }, VampireTimer.Value, "Vampire Kill");
        }), isKiller: true, allow: false);
        
        var vipershifter = new CustomRoles("Limeau.Vipershifter", "Vipershifter", "Use the abilities of Viper and Shapeshifter!", "When the Vipershifter kills, the kill will have a Viper effect. The viper can also Shapeshift.", "#ff1919", RoleTypes.Shapeshifter, RoleCategories.ImpostorKilling);
        vipershifter.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            killer.ViperKill(target);
            Main.RealKillers[target.PlayerId] = killer.PlayerId;
            killer.ResetKillCooldown();
        }), isKiller: true, allow: false);
        
        var witch = new CustomRoles("Limeau.Witch", "Witch", "Curse players for them to meet their Doom!", "Using your kill button, you can curse a player. When they are cursed, everyone will receive a message in the meeting on who was cursed. After the meeting is over, if you are still alive, everyone who was cursed will die. You cannot kill normally.", "#ff1919", RoleTypes.Impostor, RoleCategories.ImpostorKilling);
        witch.SetupScreenshot();
        witch.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            killer.ResetKillCooldown();
            WitchCurseList.Add(target);
        }), isKiller: true, allow: false);
        witch.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            if (!pc.Data.IsDead)
            {
                var text = "<b>The Witch has cursed one or more Players!</b>\nIf the Witch is not dead at the end of the meeting, everyone on this list will die!\nThe Cursed Players are:";
                foreach (var playerb in WitchCurseList)
                {
                    text += "\n";
                    text += Main.PlayerNames[playerb.PlayerId];
                }
                if (WitchCurseList.Any()) foreach (var player in PlayerControl.AllPlayerControls)
                {
                    player.SendChatMessage(text);
                }
            }
        }));
        witch.AddOnAfterMeeting((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            if (!pc.Data.IsDead)
            {
                foreach (var cursed in WitchCurseList)
                {
                    cursed.Vaporize();
                    Main.RealKillers[cursed.PlayerId] = pc.PlayerId;
                }
            }
            WitchCurseList.Clear();
        }));
    }
}