using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine;
using UnityEngine.Events;

public static class ImpostorPkg
{
    public static PlayerControl BountyTarget;
    public static NumberOptionItem BountyMinCd;
    public static NumberOptionItem BountyMaxCd;
    public static int TimeThiefTime;
    public static bool KamikazeRoundActive;
    public static List<PlayerControl> KamikazeDeathList = [];
    public static List<PlayerControl> WitchCurseList = [];
    public static PlayerControl DetonatorTarget;
    public static NumberOptionItem DetonatorBombRange;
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
            else KamikazeRoundActive = true;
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
        sun.SetupScreenshot("TOHO.Resources.RoleScreenshots.Sun.png");
        
        var cleaner = new CustomRoles("Limeau.Cleaner", "Cleaner", "Make bodies unreportable!", "When the Cleaner makes a kill, the body will not be able to be reported by anyone.", "#ff1919", RoleTypes.Impostor, RoleCategories.ImpostorConcealing);
        cleaner.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer,
            PlayerControl target) =>
        {
            PlayerControlPatch.UnreportableBodies.Add(target.PlayerId);
        }), isKiller: true);
        
        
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

        var witch = new CustomRoles("Limeau.Witch", "Witch", "Curse players for them to meet their Doom!", "Using your kill button, you can curse a player. When they are cursed, everyone will receive a message in the meeting on who was cursed. After the meeting is over, if you are still alive, everyone who was cursed will die. You cannot kill normally.", "#ff1919", RoleTypes.Impostor, RoleCategories.ImpostorKilling);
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
    }
}