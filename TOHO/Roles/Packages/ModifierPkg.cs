using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine;
using UnityEngine.Events;
using Random = System.Random;

public static class ModifierPkg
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