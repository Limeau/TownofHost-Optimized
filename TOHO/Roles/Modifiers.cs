using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using InnerNet;
using TOHO;
using UnityEngine;
using UnityEngine.Events;
using Random = System.Random;

namespace TOHO;

public static class Modifiers
{
    public static NumberOptionItem ReachDistance;
    public static NumberOptionItem BeartrapTimer;
    public static NumberOptionItem AmenderCooldownChange;
    public static NumberOptionItem FlashSpeed;
    public static NumberOptionItem LuckyChance;
    public static NumberOptionItem WindySpeed;
    public static NumberOptionItem WindyRange;
    public static float WindyAloneSpeed;
    public static NumberOptionItem AdrenalineBoost;
    public static NumberOptionItem AdrenalineDuration;
    public static Dictionary<byte, float> AdrenalineBaseSpeed = [];
    public static Dictionary<byte, int> AdrenalineToken = [];
    public static float WindyAccompaniedSpeed;

    public static void SetupCustomRoles()
    {
        var bait = new CustomRoles("Limeau.Bait", "Bait", "Have your body instantly reported when someone kills you",
            "When the Bait is killed, the killer will instantly self report.", "#00ffff", RoleTypes.Crewmate, RoleCategories.Modifier);
        bait.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl reporter, PlayerControl target) =>
        {
            _ = new LateTask(() =>
            {
                if (target.Data.IsDead) reporter.CmdReportDeadBody(target.Data);
            }, 1f, "Bait Self Report");
        }), isTarget: true);
        
        var guesser = new CustomRoles("Limeau.Guesser", "Guesser", "Be able to guess a player's role!",
            "The Guesser can use a command to guess a player's role. If they guess correctly, said player dies. If they guess incorrectly, the Guesser will die. An example of this command would be /bt [playerid] [role name], or /bt 3 crewmate.", "#EDBB47", RoleTypes.Crewmate, RoleCategories.Modifier);
        guesser.SetupScreenshot();
        guesser.AddOnSendChat((UnityAction<PlayerControl, string>)((PlayerControl sender, string message) =>
        {
            string[] args = message.Trim().Split(' ');
            if (args[0].ToLower() == "/bt" && args.Length >= 2)
            { 
                ChatCommands.SendChatHistory();
                sender.TryGuess(args);
            }
        }));
        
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
        evader.SetupScreenshot();
        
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
        
        var reach = new CustomRoles("Limeau.Reach", "Reach", "You have a longer kill distance",
            "The Reach's kill distance is longer than usual.", "#2ed1be", RoleTypes.Crewmate, RoleCategories.Modifier);
        ReachDistance = new NumberOptionItem("Limeau.Reach.Distance", "Kill Distance", OptionTabs.RoleSetting, 3f, 2f,
            5f, 1f,  suffix: NumberOptionSuffixes.Multiplier);
        reach.SetupAdvancedNumberOption(ReachDistance);
        reach.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            pc.SetKillDistance((int)ReachDistance.Value);
        }));

        var disregarded = new CustomRoles("Limeau.Disregarded", "Disregarded", "You cannot be reported",
            "The Disregarded's body cannot be reported.", "#d1542e", RoleTypes.Crewmate, RoleCategories.Modifier);
        disregarded.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            PlayerControlPatch.UnreportableBodies.Add(pc.PlayerId);
        }));
        disregarded.AddOnAfterMeeting((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            PlayerControlPatch.UnreportableBodies.Add(pc.PlayerId);
        }));

        var fragile = new CustomRoles("Limeau.Fragile", "Fragile",
            "When anyone uses an action against you, you will die.",
            "When any action is used against the Fragile, they will die.", "#999c9e", RoleTypes.Crewmate,
            RoleCategories.Modifier);
        fragile.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            killer.MurderPlayer(target);
            Main.RealKillers[target.PlayerId] = killer.PlayerId;
        }), isTarget: true, allow: false);

        var beartrap = new CustomRoles("Limeau.Beartrap", "Beartrap", "Trap your killer!",
            "When the Beartrap is killed, the killer will be stuck on the body for a certain amount of time decided by the Host.",
            "#4e86d4", RoleTypes.Crewmate, RoleCategories.Modifier);
        BeartrapTimer =
            new NumberOptionItem("Limeau.Beartrap.Timer", "Trap Timer", OptionTabs.RoleSetting, 5f, 3f, 15f, 1f,  suffix: NumberOptionSuffixes.Seconds);
        beartrap.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            var tmpSpeed = CustomGameOptionsManager.PlayerOptions[killer].GetFloat(FloatOptionNames.PlayerSpeedMod);
            killer.SetSpeed(0);
            _ = new LateTask(() => { killer.SetSpeed(tmpSpeed); }, BeartrapTimer.Value, "Beartrap Reset");
        }), isTarget: true);

        var amender = new CustomRoles("Limeau.Amender", "Amender", "Change your killer's kill cooldown",
            "When the Amender is killed, their killer's kill cooldown will be increaced or reduced by an amount set by the Host.",
            "#B8E0E0", RoleTypes.Crewmate, RoleCategories.Modifier);
        AmenderCooldownChange = new NumberOptionItem("Limeau.Amender.CooldownChange", "Change killer cooldown by",
            OptionTabs.RoleSetting, 5f, -15f, 15f, 1f,  suffix: NumberOptionSuffixes.Seconds);
        amender.SetupAdvancedNumberOption(AmenderCooldownChange);
        amender.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            killer.SetKillCooldown(CustomGameOptionsManager.PlayerOptions[killer].GetFloat(FloatOptionNames.KillCooldown) + AmenderCooldownChange.Value);
        }), isTarget: true);

        var flash = new CustomRoles("Limeau.Flash", "Flash", "You have higher speed",
            "The Flash will have a different speed than everyone else, usually much faster.", "#D2ED13",
            RoleTypes.Crewmate, RoleCategories.Modifier);
        FlashSpeed = new NumberOptionItem("Limeau.Flash.Speed", "Speed", OptionTabs.RoleSetting, 3f, 2f, 5f, 0.25f, suffix: NumberOptionSuffixes.Seconds);
        flash.SetupAdvancedNumberOption(FlashSpeed);
        flash.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl pc) => { pc.SetSpeed(FlashSpeed.Value); }));
        flash.SetupScreenshot();
        
        var lucky = new CustomRoles("Limeau.Lucky", "Lucky", "You have a chance to evade a kill!",
            "The Lucky has a chance to evade an attack.", "#02CF4D", RoleTypes.Crewmate, RoleCategories.Modifier);
        LuckyChance = new NumberOptionItem("Limeau.Lucky.Chance", "Chance to evade an attack", OptionTabs.RoleSetting,
            20f, 5f, 35f, 5f,  suffix: NumberOptionSuffixes.Percent);
        lucky.SetupAdvancedNumberOption(LuckyChance);
        lucky.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            if (new Random().Next(100) > LuckyChance.Value)
            {
                Main.RealKillers[target.PlayerId] = killer.PlayerId;
                killer.MurderPlayer(target);
            }

            killer.ResetKillCooldown();
        }), isTarget: true, allow: false);

        var windy = new CustomRoles("Limeau.Windy", "Windy", "Your speed is different around others!",
            "When the Windy is around another player, their speed will be increased or reduced, depending on the Host's settings.",
            "#47E2ED", RoleTypes.Crewmate, RoleCategories.Modifier);
        WindySpeed = new NumberOptionItem("Limeau.Windy.Speed", "Speed change", OptionTabs.RoleSetting, 20f, 5f, 35f, 5f,  suffix: NumberOptionSuffixes.Multiplier);
        windy.SetupAdvancedNumberOption(WindySpeed);
        WindyRange = new NumberOptionItem("Limeau.Windy.Range", "Range to do a speed change", OptionTabs.RoleSetting, 1.5f, 2.5f, 0.5f, 0.5f,  suffix: NumberOptionSuffixes.Multiplier);
        windy.SetupAdvancedNumberOption(WindySpeed);
        windy.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            WindyAloneSpeed = CustomGameOptionsManager.PlayerOptions[pc].GetFloat(FloatOptionNames.KillCooldown);
            WindyAccompaniedSpeed = CustomGameOptionsManager.PlayerOptions[pc].GetFloat(FloatOptionNames.KillCooldown) + WindySpeed.Value;
        }));
        windy.AddOnFixedUpdate((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            if (MeetingHud.Instance) return;
            var accomp = false;
            if (PlayerControl.AllPlayerControls.ToArray().Where(x => !x.Data.IsDead && x != pc && Vector2.Distance(x.transform.position, pc.transform.position) <= WindyRange.Value).ToList().Any()) accomp = true;
            if (accomp && !Mathf.Approximately(CustomGameOptionsManager.PlayerOptions[pc].GetFloat(FloatOptionNames.KillCooldown) + WindySpeed.Value, WindyAccompaniedSpeed)) pc.SetSpeed(WindyAccompaniedSpeed);
            else if (!Mathf.Approximately(CustomGameOptionsManager.PlayerOptions[pc].GetFloat(FloatOptionNames.KillCooldown) + WindySpeed.Value, WindyAloneSpeed)) pc.SetSpeed(WindyAloneSpeed);
        }));

        var adrenaline = new CustomRoles("Andries.Adrenaline", "Adrenaline", "Finishing a task makes you run faster",
            "Every time the Adrenaline completes a task, they gain a burst of speed for a number of seconds set by the Host.",
            "#FF7043", RoleTypes.Crewmate, RoleCategories.Modifier);
        AdrenalineBoost = new NumberOptionItem("Andries.Adrenaline.Boost", "Speed added", OptionTabs.RoleSetting, 1f, 0.25f, 2f, 0.25f,  suffix: NumberOptionSuffixes.Multiplier);
        AdrenalineDuration = new NumberOptionItem("Andries.Adrenaline.Duration", "Boost duration", OptionTabs.RoleSetting, 5f, 2f, 15f, 1f,  suffix: NumberOptionSuffixes.Seconds);
        adrenaline.SetupAdvancedNumberOption(AdrenalineBoost);
        adrenaline.SetupAdvancedNumberOption(AdrenalineDuration);
        adrenaline.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            AdrenalineBaseSpeed.Remove(pc.PlayerId);
            AdrenalineToken[pc.PlayerId] = 0;
        }));
        adrenaline.AddOnCompleteTask((UnityAction<PlayerControl>)((PlayerControl pc) =>
        {
            if (pc == null || pc.Data == null || pc.Data.IsDead) return;

            // Remember the speed the player had before any boost (respects Flash, etc.).
            if (!AdrenalineBaseSpeed.ContainsKey(pc.PlayerId))
            {
                AdrenalineBaseSpeed[pc.PlayerId] = CustomGameOptionsManager.PlayerOptions.ContainsKey(pc)
                    ? CustomGameOptionsManager.PlayerOptions[pc].GetFloat(FloatOptionNames.PlayerSpeedMod)
                    : 1f;
            }
            var baseSpeed = AdrenalineBaseSpeed[pc.PlayerId];

            // A token lets a newer boost cancel the reset of an older one.
            var token = AdrenalineToken.GetValueOrDefault(pc.PlayerId) + 1;
            AdrenalineToken[pc.PlayerId] = token;

            pc.SetSpeed(baseSpeed + AdrenalineBoost.Value);
            _ = new LateTask(() =>
            {
                if (AdrenalineToken.GetValueOrDefault(pc.PlayerId) != token) return;
                pc.SetSpeed(baseSpeed);
            }, AdrenalineDuration.Value, "Adrenaline Reset");
        }), isTarget: true);
    }
}