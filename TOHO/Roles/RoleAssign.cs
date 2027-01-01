using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using Hazel;
using UnityEngine;
using Random = System.Random;

namespace TOHO;

// Thanks - https://github.com/Gurge44/EndlessHostRoles
// I was stuck on this for like a week lol

public static class RoleAssign
{
    public static bool RoleSet = false;
    
    public static List<CustomRoles> Crewmates = [];
    public static List<CustomRoles> Impostors = [];
    public static List<CustomRoles> NKs = [];
    public static List<CustomRoles> NNKs = [];
    public static List<CustomRoles> Covens = [];
    
    public static List<CustomRoles> ThisGameRoles = [];
    public static void AssignRoles()
    {
        RoleSet = true;
        Main.CustomRoles.Clear();
        
        Crewmates.Clear();
        Impostors.Clear();
        NKs.Clear();
        NNKs.Clear();
        Covens.Clear();
        ThisGameRoles.Clear();
        foreach (var kvp in Main.AllRoles.Where(x => x.Value != null && x.Value.Enabled))
        {
            var role = kvp.Value;
            switch (role.GetCustomRoleTeamFromRole())
            {
                case Custom_Team.Crewmate:
                    if (role.Category != RoleCategories.CrewmateVanillaGhost && role.Category != RoleCategories.CrewmateGhosts) Crewmates.AddRange(Enumerable.Repeat(role, Convert.ToInt32(role.SpawnOption.Value)));
                    break;
                case Custom_Team.Impostor:
                    if (role.Category != RoleCategories.ImpostorVanillaGhosts && role.Category != RoleCategories.ImpostorGhosts) Impostors.AddRange(Enumerable.Repeat(role, Convert.ToInt32(role.SpawnOption.Value)));
                    break;
                case Custom_Team.Neutral:
                    if (role.Category == RoleCategories.NeutralKilling) NKs.AddRange(Enumerable.Repeat(role, Convert.ToInt32(role.SpawnOption.Value)));
                    else if (role.Category != RoleCategories.NeutralGhosts) NNKs.AddRange(Enumerable.Repeat(role, Convert.ToInt32(role.SpawnOption.Value)));
                    break;
                case Custom_Team.Coven:
                    if (role.Category != RoleCategories.CovenGhosts) Covens.AddRange(Enumerable.Repeat(role, Convert.ToInt32(role.SpawnOption.Value)));
                    break;
            }
        }
        
        Main.Logger.LogInfo("Logs 1");
        
        var srandom = new Random();
        
        int impCount = 0;
        while (impCount < Options.NumImpostors.Value && Impostors.Count > 0)
        {
            var i = srandom.Next(Impostors.Count);
            ThisGameRoles.Add(Impostors[i]);
            Impostors.RemoveAll(x => x == Impostors[i]);
            impCount++;
        }
        int nkCount = 0;
        while (nkCount < Options.NumNeutralKillers.Value && NKs.Count > 0)
        {
            var i = srandom.Next(NKs.Count);
            ThisGameRoles.Add(NKs[i]);
            NKs.RemoveAll(x => x == NKs[i]);
            nkCount++;
        }
        int nnkCount = 0;
        while (nnkCount < Options.NumNeutralNonKillers.Value && NNKs.Count > 0)
        {
            var i = srandom.Next(NNKs.Count);
            ThisGameRoles.Add(NNKs[i]);
            NNKs.RemoveAll(x => x == NNKs[i]);
            nnkCount++;
        }
        int covCount = 0;
        while (covCount < Options.NumCoven.Value && Covens.Count > 0)
        {
            var i = srandom.Next(Covens.Count);
            ThisGameRoles.Add(Covens[i]);
            Covens.RemoveAll(x => x == Covens[i]);
            covCount++;
        }
                
        Main.Logger.LogInfo("Logs 2");

        var togo = PlayerControl.AllPlayerControls.Count - (covCount + impCount + nnkCount + nkCount);
        
        while (togo > 0 && Crewmates.Count > 0)
        {
            var i = srandom.Next(Crewmates.Count);
            ThisGameRoles.Add(Crewmates[i]);
            Crewmates.RemoveAll(x => x == Crewmates[i]);
            togo--;
        }
        
        while (togo > 0)
        {
            ThisGameRoles.Add(Main.AllRoles["Crewmate"]);
            togo--;
        }
        
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            if (!player.Data) continue;

            player.Data.Disconnected = true;
            player.Data.SendGameData();
            var role = Main.GM;
            if (!player.AmOwner || !Options.GameMaster.Value)
            { 
                role = ThisGameRoles[srandom.Next(ThisGameRoles.Count)];
                ThisGameRoles.Remove(role);
            }
            Main.CustomRoles[player.PlayerId] = role;

            _ = new LateTask(() =>
            {
                player.RpcSetRoleBasis(RoleTypes.Crewmate, toAll: true);
                player.SetNameWithRole();            
            }, 1.25f, $"Set crewmate role for {player.PlayerId}");
            
            _ = new LateTask(() =>
            {
                if (player || player.Data)
                {
                    player.Data.Disconnected = false;
                    player.Data.SendGameData();
                }
            }, 2.5f, $"Set disconnected false for {player.PlayerId}");
            
            _ = new LateTask(() =>
            { 
                player.RpcSetRoleBasis(role.Basis); 
                player.Set(); 
                role.OnGameStart(player);
                player.SetKillCooldown();
            }, 10f, $"Set real Roles for {player.PlayerId}");
            
        }
        
        ModifierAssign.AssignModifiers();
        GhostRoleAssign.AssignGhostRoles();
    }
    
    public static void SendGameData(this NetworkedPlayerInfo playerInfo)
    {
        if (!playerInfo) return;
        MessageWriter writer = MessageWriter.Get(SendOption.Reliable);
        writer.StartMessage(5);
        writer.Write(AmongUsClient.Instance.GameId);
        writer.StartMessage(1);
        writer.WritePacked(playerInfo.NetId);
        playerInfo.Serialize(writer, false);
        writer.EndMessage();
        writer.EndMessage();
        AmongUsClient.Instance.SendOrDisconnect(writer);
        writer.Recycle();
    }
}

public static class ModifierAssign
{
    public static List<CustomRoles> Modifiers = [];

    public static void AssignModifiers()
    {
        Modifiers.Clear();
        Main.Modifiers.Clear();

        if (Options.ModifiersPerPlayer.Value == 0) return;
        
        foreach (var kvp in Main.AllRoles.Where(x => x.Value.Enabled && x.Value.Category == RoleCategories.Modifier))
        {
            var role = kvp.Value;
            Modifiers.AddRange(Enumerable.Repeat(role, Convert.ToInt32(role.SpawnOption.Value)));
        }

        Modifiers.Shuffle();
        
        var srandom = new Random();
        Dictionary<PlayerControl, int> active = [];
        List<PlayerControl> activeL = [];
        foreach (var player in PlayerControl.AllPlayerControls)
        {
            active[player] = 0;
            activeL.Add(player);
            Main.Modifiers[player.PlayerId] = [];
        }

        List<CustomRoles> assignedModifiers = [];
        foreach (var modifier in Modifiers)
        {
            if (!activeL.Any()) continue;
            if (assignedModifiers.Contains(modifier)) continue;
            
            assignedModifiers.Add(modifier);
            
            var r = srandom.Next(activeL.Count);
            var pc = activeL[r];

            active[pc] += 1;

            Main.Modifiers[pc.PlayerId].Add(modifier);

            if (active[pc] >= Options.ModifiersPerPlayer.Value)
            {
                activeL.Remove(pc);
            }
        }
        
        if (Main.CustomRoles.Values.Any(x => x.IsRoleCoven()))
        {
            List<PlayerControl> covenPlayers = [];
            foreach (var kvp in Main.CustomRoles.Where(x => x.Value.IsRoleCoven()))
            {
                covenPlayers.Add(kvp.Key.GetPlayerById());
            }

            var necroholder = covenPlayers[new System.Random().Next(0, covenPlayers.Count)];
            CovenManager.NecronomiconHolder = necroholder.PlayerId;
            necroholder.AddModifier(CovenManager.Necronomicon);
        }
    }
}

public static class GhostRoleAssign
{
    
    public static List<CustomRoles> Crewmates = [];
    public static List<CustomRoles> Impostors = [];
    public static List<CustomRoles> Neutrals = [];
    public static List<CustomRoles> Covens = [];
    public static void AssignGhostRoles()
    {
        Crewmates.Clear();
        Impostors.Clear();
        Neutrals.Clear();
        Covens.Clear();
        
        Main.GhostRoles.Clear();
        
        foreach (var kvp in Main.AllRoles.Where(x => x.Value.Enabled))
        {
            var role = kvp.Value;
            switch (role.GetCustomRoleTeamFromRole())
            {
                case Custom_Team.Crewmate:
                    if (role.Category == RoleCategories.CrewmateVanillaGhost || role.Category == RoleCategories.CrewmateGhosts) Crewmates.AddRange(Enumerable.Repeat(role, Convert.ToInt32(role.SpawnOption.Value)));
                    break;
                case Custom_Team.Impostor:
                    if (role.Category == RoleCategories.ImpostorVanillaGhosts || role.Category == RoleCategories.ImpostorGhosts) Impostors.AddRange(Enumerable.Repeat(role, Convert.ToInt32(role.SpawnOption.Value)));
                    break;
                case Custom_Team.Neutral:
                    if (role.Category == RoleCategories.NeutralGhosts) Neutrals.AddRange(Enumerable.Repeat(role, Convert.ToInt32(role.SpawnOption.Value)));
                    break;
                case Custom_Team.Coven:
                    if (role.Category == RoleCategories.CovenGhosts) Covens.AddRange(Enumerable.Repeat(role, Convert.ToInt32(role.SpawnOption.Value)));
                    break;
            }
        }

        var srandom = new Random();

        foreach (var kvp in Main.CustomRoles)
        {
            switch (kvp.Value.GetCustomRoleTeamFromRole())
            {
                case Custom_Team.Crewmate:
                    if (!Crewmates.Any())
                    {
                        var ncm = Main.AllRoles["Crewmate Ghost"];
                        Main.GhostRoles.Add(kvp.Key, ncm);
                        break;
                    }
                    var i = srandom.Next(Crewmates.Count);
                    var cm = Crewmates[i];
                    Crewmates.RemoveAll(x => x == cm);
                    Main.GhostRoles.Add(kvp.Key, cm);
                    break;
                case Custom_Team.Impostor:
                    if (!Impostors.Any())
                    {
                        var ncm = Main.AllRoles["Impostor Ghost"];
                        Main.GhostRoles.Add(kvp.Key, ncm);
                        break;
                    }
                    var n = srandom.Next(Impostors.Count);
                    var im = Impostors[n];
                    Impostors.RemoveAll(x => x == im);
                    Main.GhostRoles.Add(kvp.Key, im);
                    break;
                case Custom_Team.Neutral:
                    if (!Neutrals.Any())
                    {
                        var ncm = Main.AllRoles["Neutral Ghost"];
                        Main.GhostRoles.Add(kvp.Key, ncm);
                        break;
                    }
                    var z = srandom.Next(Neutrals.Count);
                    var nt = Neutrals[z]; 
                    Neutrals.RemoveAll(x => x == nt);                   
                    Main.GhostRoles.Add(kvp.Key, nt);
                    break;
                case Custom_Team.Coven:
                    if (!Covens.Any())
                    {
                        var ncm = Main.AllRoles["Coven Ghost"];
                        Main.GhostRoles.Add(kvp.Key, ncm);
                        break;
                    }
                    var y = srandom.Next(Covens.Count);
                    var cv = Covens[y]; 
                    Covens.RemoveAll(x => x == cv);             
                    Main.GhostRoles.Add(kvp.Key, cv);
                    break;
            }
        }
    }
}