using System.Linq;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine;
using UnityEngine.Events;

public static class ImpostorHindering
{
    public static NumberOptionItem BaneTrapTime; 
    public static NumberOptionItem BaneTrapRadius; 
    public static Vector2 BaneTrap = new Vector2(0, 0);
    
    public static bool EraserAbility;
    
    public static void SetupCustomRoles()
    {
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
            if (MeetingHud.Instance || BaneTrap == new Vector2(0, 0)) return;
            foreach (var pc in PlayerControl.AllPlayerControls.ToArray().Where(x => x != player && Vector2.Distance(x.transform.position, BaneTrap) <= BaneTrapRadius.Value))
            {
                pc.MurderPlayer(pc);
                Main.RealKillers[pc.PlayerId] = player.PlayerId;
            }
        }));
        
        var eraser = new CustomRoles("Limeau.Eraser", "Eraser", "Erase someone's role",
            "When the Eraser votes for someone, their role will be erased, meaning they will become a vanilla role. Neutrals will revert to becoming Crewmates, and Coven will not be affected.",
            "#ff1919", RoleTypes.Impostor, RoleCategories.ImpostorHindering);
        eraser.SetupScreenshot();
        eraser.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl player) => EraserAbility = false));
        eraser.AddOnVote((UnityAction<PlayerControl, PlayerControl>)((PlayerControl player, PlayerControl target) =>
        {
            if (EraserAbility)
            {
                player.RpcCastVote(target.PlayerId);
                return;
            }
            switch (target.GetCustomRoleTeam())
            {
                case Custom_Team.Impostor:
                    Main.CustomRoles[target.PlayerId] = Main.AllRoles["Impostor"];
                    break;
                case Custom_Team.Crewmate:
                case Custom_Team.Neutral:
                    Main.CustomRoles[target.PlayerId] = Main.AllRoles["Crewmate"];
                    break;
            }
            target.SetCustomRole(Main.CustomRoles[target.PlayerId]);
            EraserAbility = true;
        }), isVoter: true, allow: false);
    }
}