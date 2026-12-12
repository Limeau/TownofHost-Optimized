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
    public static void SetupCustomRoles()
    {
        var druid = new CustomRoles("Limeau.Druid", "Druid", "You can shapeshift into other players!", "The Druid is a Crewmate with the ability to Shapeshift into other players.", "#578a70", RoleTypes.Shapeshifter,
            RoleCategories.CrewmatePower);
        
        var stealth = new CustomRoles("Limeau.Stealth", "Stealth", "Hide your kills from everyone in the room!", "When the Stealth kills, everyone around the Stealth will be blinded for a set amount of time.", "#ff1919", RoleTypes.Shapeshifter, RoleCategories.ImpostorConcealing);
        StealthRange = new NumberOptionItem("Limea.Stealth.Range", "Range of blindness", OptionTabs.RoleSetting, 1.5f, 0.5f, 5f, 0.5f);
        StealthBlindTimer = new NumberOptionItem("Limea.Stealth.BlindTimer", "Time that blindness lasts", OptionTabs.RoleSetting, 5f, 2f, 15f, 1f);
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
    }
}