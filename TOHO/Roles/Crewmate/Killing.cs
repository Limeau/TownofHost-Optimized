using AmongUs.GameOptions;
using TOHO;
using UnityEngine.Events;

public static class CrewmateKilling
{
    public static NumberOptionItem AvengerDelay;

    public static PlayerControl BastionPlayer;
    public static Vent BastionVent;
    
    public static bool KnightHasKilled;

    public static NumberOptionItem SheriffCooldown;
    
    public static NumberOptionItem ValkyrieTimer;
    public static bool ValkyrieIsActive;
    public static PlayerControl ValkyrieTgt;
    
    public static void SetupCustomRoles()
    {
        var avenger = new CustomRoles("Andries.Avenger", "Avenger", "Take your killer down with you",
            "When the Avenger is killed, their killer is cursed and will die after a number of seconds set by the Host. The curse waits until any meeting that is in progress has ended.",
            "#C2185B", RoleTypes.Crewmate, RoleCategories.CrewmateKilling);
        AvengerDelay = new NumberOptionItem("Andries.Avenger.Delay", "Seconds until the curse kills", OptionTabs.RoleSetting, 20f, 5f, 60f, 5f,  suffix: NumberOptionSuffixes.Seconds);
        avenger.SetupAdvancedNumberOption(AvengerDelay);
        avenger.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            // Ignore self-kills (e.g. Altruist, Valkyrie) - there is no one to avenge on.
            if (killer == null || target == null || killer == target) return;

            killer.RpcSetNameLocal($"<color=#C2185B>The Avenger cursed you!\nYou die in {AvengerDelay.Value} seconds</color>");
            _ = new LateTask(() => { if (killer != null) killer.SetNameWithRole(); }, 5f, "Reset after Avenger curse notice");

            void Curse()
            {
                if (killer == null || killer.Data == null || killer.Data.IsDead || killer.Data.Disconnected) return;

                // Don't kill during a meeting; try again shortly after it ends.
                if (MeetingHud.Instance != null)
                {
                    _ = new LateTask(Curse, 1f, "Avenger Curse (retry)");
                    return;
                }

                Main.RealKillers[killer.PlayerId] = target.PlayerId;
                killer.MurderPlayer(killer);
            }

            _ = new LateTask(Curse, AvengerDelay.Value, "Avenger Curse");
        }), isTarget: true);
        
        var bastion = new CustomRoles("Limeau.Bastion", "Bastion", "Place bombs in vents", "The Bastion can vent to place a bomb. If anyone uses that vent, they will die. Only one bomb can be placed at a time.", "#32a4a8", RoleTypes.Engineer, RoleCategories.CrewmateKilling);
        bastion.AddOnEnterVent((UnityAction<PlayerControl, Vent>)((PlayerControl venter, Vent vent) =>
        {
            if (venter.GetCustomRole() == Main.AllRoles["Bastion"])
            {
                BastionVent = vent;
                BastionPlayer = venter;
            }
            else if (vent == BastionVent)
            {
                venter.MurderPlayer(venter);
                Main.RealKillers[venter.PlayerId] = BastionPlayer.PlayerId;
                BastionVent = null;
            }
        }), allow: true);
        
        var knight = new CustomRoles("Limeau.Knight", "Knight", "You can kill, but only once", "The Knight can kill any player in the game, but they can only kill one time.", "#84918e", RoleTypes.Impostor, RoleCategories.CrewmateKilling);
        knight.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            if (!KnightHasKilled)
            {
                killer.MurderPlayer(target);
                Main.RealKillers[target.PlayerId] = killer.PlayerId;
                KnightHasKilled = true;
            }
        }), isKiller: true, allow: false);
        knight.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            KnightHasKilled = false;
        }));
        
        var sheriff = new CustomRoles("Limeau.Sheriff", "Sheriff", "Kill evils as a Crewmate", "The Sheriff can use their kill button to kill a player. However, if the Sheriff tries to kill a Crewmate, they will die instead.", "#f5bf42", RoleTypes.Impostor, RoleCategories.CrewmateKilling);
        SheriffCooldown = new NumberOptionItem("Limeau.Sheriff.Cooldown", "Kill cooldown", OptionTabs.RoleSetting, 20f, 1f, 60f, 1f,  suffix: NumberOptionSuffixes.Seconds);
        sheriff.SetupAdvancedNumberOption(SheriffCooldown);
        sheriff.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            a.SetKillCooldown(SheriffCooldown.Value);
        }));
        sheriff.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            Main.Logger.LogInfo($"Target: {target.Data.PlayerName}");
            
            var targetRole = Main.CustomRoles[target.PlayerId];

            Main.Logger.LogInfo($"Role: {targetRole.RoleName}");
            Main.Logger.LogInfo($"Category: {targetRole.Category}");

            if (targetRole.Category == RoleCategories.CrewmateVanilla ||
                targetRole.Category == RoleCategories.CrewmateVanillaGhost ||
                targetRole.Category == RoleCategories.CrewmateHindering ||
                targetRole.Category == RoleCategories.CrewmateInvestigative ||
                targetRole.Category == RoleCategories.CrewmateKilling ||
                targetRole.Category == RoleCategories.CrewmatePower ||
                targetRole.Category == RoleCategories.CrewmateSupport ||
                targetRole.Category == RoleCategories.CrewmateGhosts)
            {
                killer.MurderPlayer(killer);
                Main.RealKillers[killer.PlayerId] = killer.PlayerId;
            }
            else
            {
                killer.MurderPlayer(target);
                Main.RealKillers[target.PlayerId] = killer.PlayerId;
                killer.ResetKillCooldown();
            }
        }), isKiller: true, allow: false);
        
        var valkyrie = new CustomRoles("Limeau.Valkyrie", "Valkyrie", "Kill your killer to stay alive!", "When the Valkyrie is killed, they will be teleported to another spot on the map. They have a certain amount of time to find their killer and kill them to stay alive.", "#fcc708", RoleTypes.Impostor, RoleCategories.CrewmateKilling);
        valkyrie.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            if (ValkyrieIsActive && target == ValkyrieTgt)
            {
                ValkyrieTgt = null;
                ValkyrieIsActive = false;
                Main.RealKillers[target.PlayerId] = killer.PlayerId;
                killer.MurderPlayer(target);
            }
        }), isKiller: true, allow: false);
        valkyrie.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl killer, PlayerControl target) =>
        {
            ValkyrieIsActive = true;
            ValkyrieTgt = killer;
            killer.RpcTeleport(Utils.GetRandomVent().transform.position);
            killer.RpcSetNameLocal("Hide from the Valkyrie!");
            target.RpcSetNameLocal($"You have {ValkyrieTimer.Value} seconds to kill {Main.PlayerNames[killer.PlayerId]}");
            _ = new LateTask(() =>
            {
                killer.SetNameWithRole();
                target.SetNameWithRole();
                if (ValkyrieIsActive)
                {
                    ValkyrieTgt = null;
                    ValkyrieIsActive = false;
                    Main.RealKillers[target.PlayerId] = killer.PlayerId;
                    target.MurderPlayer(target);
                }
            }, ValkyrieTimer.Value, "End Valkyrie action");
        }), isTarget: true, allow: false);
        valkyrie.SetupAdvancedNumberOption(ValkyrieTimer);
    }
}