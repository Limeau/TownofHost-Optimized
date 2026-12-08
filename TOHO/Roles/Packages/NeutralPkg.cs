using System;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using TOHO;
using UnityEngine.Events;

public static class NeutralPkg
{
    public static PlayerControl ExeTarget;
    public static void SetupCustomRoles()
    {
        var executioner = new CustomRoles("Limeau.Executioner", "Executioner", "Get your target ejected!", "The Executioner wins if their assigned target gets ejected during a meeting. If their target dies in another fashion, they will be assigned a new target. The target will be marked with a ♦ symbol.", "#818d91", RoleTypes.Crewmate, RoleCategories.NeutralEvil);
        executioner.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            if (ExeTarget == null || ExeTarget.Data.IsDead)
            {
                a.RpcSetNameSpecific(ExeTarget, Main.PlayerNames[ExeTarget.PlayerId]);
                List<PlayerControl> rand = [];
                foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => Main.CustomRoles[x.PlayerId].RoleName != "Executioner")) rand.Add(player);
                var rng = new Random();
                ExeTarget = rand[rng.Next(rand.Count)];
                string s = Main.PlayerNames[ExeTarget.PlayerId];
                s += " <color=#818d91>♦</color>";
                a.RpcSetNameSpecific(ExeTarget, s);
            }
        }));
        executioner.AddOnEject((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            if (a == ExeTarget)
            {
                List<PlayerControl> win = [];
                foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => Main.CustomRoles[x.PlayerId].RoleName == "Executioner")) win.Add(player);
                Utils.WinTheGame(win);
            }
        }));
    }
}