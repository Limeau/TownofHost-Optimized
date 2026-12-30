using AmongUs.GameOptions;
using TOHO;
using UnityEngine.Events;

public static class CrewmateHindering
{
    public static void SetupCustomRoles()
    {
        var deputy = new CustomRoles("Limeau.Deputy", "Deputy", "Reset kill cooldowns of evil players",
            "The Deputy can use their kill button to reset the kill cooldown of another player, 'handcuffing' them.",
            "#E09410", RoleTypes.Impostor, RoleCategories.CrewmateHindering);
        deputy.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            killer.SetKillCooldown();
            target.SetKillCooldown();
        }), allow: false, isKiller: true);
    }
}