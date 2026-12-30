using AmongUs.GameOptions;
using TOHO;
using UnityEngine.Events;

public static class CrewmateSupport
{
    public static PlayerControl MedicProtect;
    public static void SetupCustomRoles()
    {
        var altruist = new CustomRoles("Limeau.Altruist", "Altruist", "Revive players!", "The Altruist can use the Report button to bring a player back to life. The Altruist themselves will die.", "#2f6106", RoleTypes.Crewmate, RoleCategories.CrewmateSupport);
        altruist.AddOnReportDeadBody((UnityAction<PlayerControl, PlayerControl>)((PlayerControl reporter, PlayerControl body) =>
        {
            reporter.MurderPlayer(reporter);
            body.RpcRevive();
        }), isTarget: true, allow: false); 
        altruist.SetupScreenshot();
        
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
        
        var medic = new CustomRoles("Limeau.Medic", "Medic", "Protect one player from being killed at a time", "The Medic can protect any player in the game, but can only protect one player at a time. A shield only lasts for one attempted kill.", "#32a4a8", RoleTypes.Impostor, RoleCategories.CrewmateSupport);
        medic.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            if (MedicProtect == null) MedicProtect = target;
            killer.ResetKillCooldown();
        }), isKiller: true, allow: false);
        medic.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            if (MedicProtect == target) MedicProtect = null;
            else
            {
                killer.MurderPlayer(target);
                Main.RealKillers[target.PlayerId] = killer.PlayerId;
            }
            killer.ResetKillCooldown();
        }), allow: false);
    }
}