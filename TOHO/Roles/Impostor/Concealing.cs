using System.Linq;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine;
using UnityEngine.Events;

public static class ImpostorConcealing
{
    public static NumberOptionItem StealthRange;
    public static NumberOptionItem StealthBlindTimer;
    
    public static void SetupCustomRoles()
    {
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
        
        var cleaner = new CustomRoles("Limeau.Cleaner", "Cleaner", "Make bodies unreportable!", "When the Cleaner makes a kill, the body will not be able to be reported by anyone.", "#ff1919", RoleTypes.Impostor, RoleCategories.ImpostorConcealing);
        cleaner.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer,
            PlayerControl target) =>
        {
            PlayerControlPatch.UnreportableBodies.Add(target.PlayerId);
        }), isKiller: true);
    }
}