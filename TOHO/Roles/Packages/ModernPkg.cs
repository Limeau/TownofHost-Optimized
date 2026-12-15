using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine;
using UnityEngine.Events;

public static class ModernPkg
{
    public static void SetupCustomRoles()
    {
        var altruist = new CustomRoles("Limeau.Altruist", "Altruist", "Revive players!", "The Altruist can use the Report button to bring a player back to life. The Altruist themselves will die.", "#2f6106", RoleTypes.Crewmate, RoleCategories.CrewmateSupport);
        altruist.AddOnReportDeadBody((UnityAction<PlayerControl, PlayerControl>)((PlayerControl reporter, PlayerControl body) =>
        {
            reporter.MurderPlayer(reporter);
            body.RpcRevive();
        }), isTarget: true);        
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
    }
}