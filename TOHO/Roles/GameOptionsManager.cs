using System.Collections.Generic;
using AmongUs.GameOptions;
using Hazel;
using InnerNet;
using TOHO;

public static class CustomGameOptionsManager
{
    public static Dictionary<PlayerControl, IGameOptions> PlayerOptions = [];
    
    public static void Set(this PlayerControl player)
    {
        PlayerOptions[player] = GameOptionsManager.Instance.currentNormalGameOptions.Cast<ILogger>().Cast<IGameOptions>();
        PlayerOptions[player].SetFloat(FloatOptionNames.GuardianAngelCooldown, Options.StartingAngelCooldown.Value);
        foreach (var component in GameManager.Instance.LogicComponents.GetEnumerator()._list)
        {
            LogicOptions logicOptions = component.TryCast<LogicOptions>();
            if (logicOptions != null) logicOptions.SetGameOptions(PlayerOptions[player]);
        }
    }

    public static void SetVision(this PlayerControl player, float vision)
    {
        if (player == null || player.Data == null || player.Data.Disconnected) return;

        if (!PlayerOptions.ContainsKey(player)) PlayerOptions[player] = new NormalGameOptionsV12(new UnityLogger().Cast<ILogger>()).Cast<IGameOptions>();
        
        var options = PlayerOptions[player];

        options.SetFloat(FloatOptionNames.CrewLightMod, vision);
        options.SetFloat(FloatOptionNames.ImpostorLightMod, vision);
        
        PlayerOptions[player] = options;
        
        foreach (var component in GameManager.Instance.LogicComponents.GetEnumerator()._list)
        {
            LogicOptions logicOptions = component.TryCast<LogicOptions>();
            if (logicOptions != null) logicOptions.SetGameOptions(options);
        }
    }
    
    public static void SetEngineerCooldown(this PlayerControl player, float cooldown)
    {
        if (player == null || player.Data == null || player.Data.Disconnected) return;

        if (!PlayerOptions.ContainsKey(player)) PlayerOptions[player] = new NormalGameOptionsV12(new UnityLogger().Cast<ILogger>()).Cast<IGameOptions>();
        
        var options = PlayerOptions[player];

        options.SetFloat(FloatOptionNames.EngineerCooldown, cooldown);
        
        PlayerOptions[player] = options;
        
        foreach (var component in GameManager.Instance.LogicComponents.GetEnumerator()._list)
        {
            LogicOptions logicOptions = component.TryCast<LogicOptions>();
            if (logicOptions != null) logicOptions.SetGameOptions(options);
        }
    }
    
    public static void SetKillDistance(this PlayerControl player, int dist)
    {
        if (player == null || player.Data == null || player.Data.Disconnected) return;

        if (!PlayerOptions.ContainsKey(player)) PlayerOptions[player] = new NormalGameOptionsV12(new UnityLogger().Cast<ILogger>()).Cast<IGameOptions>();
        
        var options = PlayerOptions[player];

        options.SetInt(Int32OptionNames.KillDistance, dist);
        
        PlayerOptions[player] = options;
        
        foreach (var component in GameManager.Instance.LogicComponents.GetEnumerator()._list)
        {
            LogicOptions logicOptions = component.TryCast<LogicOptions>();
            if (logicOptions != null) logicOptions.SetGameOptions(options);
        }
    }
    public static void SetSpeed(this PlayerControl player, float speed)
    {
        if (player == null || player.Data == null || player.Data.Disconnected) return;

        if (!PlayerOptions.ContainsKey(player)) PlayerOptions[player] = new NormalGameOptionsV12(new UnityLogger().Cast<ILogger>()).Cast<IGameOptions>();
        
        var options = PlayerOptions[player];

        options.SetFloat(FloatOptionNames.PlayerSpeedMod, speed);
        
        PlayerOptions[player] = options;
        
        foreach (var component in GameManager.Instance.LogicComponents.GetEnumerator()._list)
        {
            LogicOptions logicOptions = component.TryCast<LogicOptions>();
            if (logicOptions != null) logicOptions.SetGameOptions(options);
        }
    }

    public static void SetKillCooldown(this PlayerControl player, float cooldown = -1f)
    {
        if (player == null || player.Data == null || player.Data.Disconnected) return;

        if (!PlayerOptions.ContainsKey(player)) PlayerOptions[player] = new NormalGameOptionsV12(new UnityLogger().Cast<ILogger>()).Cast<IGameOptions>();
        
        var options = PlayerOptions[player];

        if (cooldown >= 0) options.SetFloat(FloatOptionNames.KillCooldown, cooldown);
        
        PlayerOptions[player] = options;
        
        foreach (var component in GameManager.Instance.LogicComponents.GetEnumerator()._list)
        {
            LogicOptions logicOptions = component.TryCast<LogicOptions>();
            if (logicOptions != null) logicOptions.SetGameOptions(options);
        }
        
        MessageWriter writer = MessageWriter.Get(SendOption.Reliable);

        AmongUsClient.Instance.SendOrDisconnect(writer);
        writer.Recycle();
        
        player.ResetKillCooldown();
    }
}