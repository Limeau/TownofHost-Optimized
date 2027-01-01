using AmongUs.Data;
using AmongUs.GameOptions;
using Hazel;
using InnerNet;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Resources;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Rewired;
using TOHO.Modules;
using UnityEngine;
using UnityEngine.Events;
using Random = System.Random;

namespace TOHO;

public static class Utils
{
    public static void TryInvoke<TA, TB>(this UnityAction<TA, TB> action, TA param1, TB param2)
    {
        try
        {
            action.Invoke(param1, param2);
        }
        catch (Exception e)
        {
            Main.Logger.LogInfo($"Action invocation error: {e} (sent from {action.ToString()})");
        }
    }
    public static void TryInvoke<TA>(this UnityAction<TA> action, TA param1)
    {
        try
        {
            action.Invoke(param1);
        }
        catch (Exception e)
        {
            Main.Logger.LogInfo($"Action invocation error: {e} (sent from {action.ToString()})");
        }
    }
    public static T RandomElement<T>(this IList<T> collection)
    {
        if (collection.Count == 0) return default;
        return collection[new Random().Next(collection.Count)];
    }
    public static bool IsActive(SystemTypes type)
    {
        // if ShipStatus not have current SystemTypes, return false
        if (!ShipStatus.Instance.Systems.ContainsKey(type))
        {
            return false;
        }

        var mapName = (MapNames)GameOptionsManager.Instance.CurrentGameOptions.MapId;

        switch (type)
        {
            case SystemTypes.Electrical:
                {
                    if (mapName is MapNames.Fungle) return false; // if The Fungle return false
                    var SwitchSystem = ShipStatus.Instance.Systems[type].TryCast<SwitchSystem>();
                    return SwitchSystem != null && SwitchSystem.IsActive;
                }
            case SystemTypes.Reactor:
                {
                    if (mapName is MapNames.Polus) return false; // if Polus return false
                    else
                    {
                        var ReactorSystemType = ShipStatus.Instance.Systems[type].TryCast<ReactorSystemType>();
                        return ReactorSystemType != null && ReactorSystemType.IsActive;
                    }
                }
            case SystemTypes.Laboratory:
                {
                    if (mapName is not MapNames.Polus) return false; // Only Polus
                    var ReactorSystemType = ShipStatus.Instance.Systems[type].TryCast<ReactorSystemType>();
                    return ReactorSystemType != null && ReactorSystemType.IsActive;
                }
            case SystemTypes.HeliSabotage:
                {
                    if (mapName is not MapNames.Airship) return false; // Only Airhip
                    var HeliSabotageSystem = ShipStatus.Instance.Systems[type].TryCast<HeliSabotageSystem>();
                    return HeliSabotageSystem != null && HeliSabotageSystem.IsActive;
                }
            case SystemTypes.LifeSupp:
                {
                    if (mapName is MapNames.Polus or MapNames.Airship or MapNames.Fungle) return false; // Only Skeld & Dleks & Mira HQ
                    var LifeSuppSystemType = ShipStatus.Instance.Systems[type].TryCast<LifeSuppSystemType>();
                    return LifeSuppSystemType != null && LifeSuppSystemType.IsActive;
                }
            case SystemTypes.Comms:
                {
                    if (mapName is MapNames.MiraHQ or MapNames.Fungle) // Only Mira HQ & The Fungle
                    {
                        var HqHudSystemType = ShipStatus.Instance.Systems[type].TryCast<HqHudSystemType>();
                        return HqHudSystemType != null && HqHudSystemType.IsActive;
                    }
                    else
                    {
                        var HudOverrideSystemType = ShipStatus.Instance.Systems[type].TryCast<HudOverrideSystemType>();
                        return HudOverrideSystemType != null && HudOverrideSystemType.IsActive;
                    }
                }
            case SystemTypes.MushroomMixupSabotage:
                {
                    if (mapName is not MapNames.Fungle) return false; // Only The Fungle
                    var MushroomMixupSabotageSystem = ShipStatus.Instance.Systems[type].TryCast<MushroomMixupSabotageSystem>();
                    return MushroomMixupSabotageSystem != null && MushroomMixupSabotageSystem.IsActive;
                }
            default:
                return false;
        }
    }

    public static bool IsPlayerModerator(this PlayerControl player) => Options.ApplyModeratorList.Value && ListManager.ModList.Contains(player.FriendCode);
    public static bool IsPlayerVip(this PlayerControl player) => Options.ApplyVipList.Value && ListManager.VipList.Contains(player.FriendCode);
    public static bool IsPlayerDeveloper(this PlayerControl player) => Main.DeveloperList.Contains(player.FriendCode);
    public static bool IsPlayerBanned(this PlayerControl player) => Options.ApplyBanList.Value && ListManager.BanList.Contains(player.FriendCode);

    public static bool CanViewRole(PlayerControl seer, PlayerControl target)
    {
        if (seer.IsPlayerImpostor() && target.IsPlayerImpostor()) return true;
        if (seer.IsPlayerCoven() && target.IsPlayerCoven()) return true;
        if (IsSameBetrayalTeam(seer, target)) return true;
        return false;
    }

    public static bool IsSameBetrayalTeam(PlayerControl seer, PlayerControl target)
    {
        if (seer.GetCustomRole().BetrayalBase == null && target.GetCustomRole().BetrayalBase == null) return false;
        if (seer.GetCustomRole().BetrayalBase == target.GetCustomRole()) return true;
        if (target.GetCustomRole().BetrayalBase == seer.GetCustomRole()) return true;
        if (Main.Modifiers[seer.PlayerId].Any(x => x.BetrayalBase == target.GetCustomRole())) return true;
        if (Main.Modifiers[target.PlayerId].Any(x => x.BetrayalBase == seer.GetCustomRole())) return true;
        if (Main.Modifiers[seer.PlayerId].Any(x => Main.Modifiers[target.PlayerId].Contains(x.BetrayalBase))) return true;
        if (Main.Modifiers[target.PlayerId].Any(x => Main.Modifiers[seer.PlayerId].Contains(x.BetrayalBase))) return true;
        return false;
    }
    
    public static int GetImpostorCount()
    {
        var n = 0;

        foreach (var Player in PlayerControl.AllPlayerControls)
        {
            if (Player.Data.IsDead) continue;
            if (Player.IsPlayerImpostor()) n += 1;
        }

        return n;
    }    
    public static int GetNKcount()
    {
        var n = 0;

        foreach (var Player in PlayerControl.AllPlayerControls)
        {
            if (Player.Data.IsDead) continue;
            if (Player.GetCustomRole().Category == RoleCategories.NeutralKilling) n += 1;
        }

        return n;
    }    
    public static int GetCovenCount()
    {
        var n = 0;

        foreach (var Player in PlayerControl.AllPlayerControls)
        {
            if (Player.Data.IsDead) continue;
            if (Player.IsPlayerCoven()) n += 1;
        }

        return n;
    }    
    public static void RpcSetNameLocal(this PlayerControl player, string name)
    {
        var sender = new CustomRpcSender("RpcSetNameLocal", SendOption.Reliable, false);
        sender.RpcSetName(player, name, player);
        sender.SendMessage();
    }
    public static void RpcSetNameSpecific(this PlayerControl seer, PlayerControl target, string name)
    {
        var sender = new CustomRpcSender("RpcSetNameLocal", SendOption.Reliable, false);
        sender.RpcSetName(target, name, seer);
        sender.SendMessage();
    }
    
    public static void SendInfoInGame(string text, Sprite sprite = null, Color? textColor = null, int sound = 0)
    {
        NotificationPopper np = NotificationPopperHolder.Instance;

        if (np)
        {
            text = $"<b>{text}</b>";
            
            LobbyNotificationMessage newMessage = UnityEngine.Object.Instantiate(np.notificationMessageOrigin, Vector3.zero, Quaternion.identity, np.transform);
            newMessage.transform.localPosition = new(0f, 0f, -2f);
            newMessage.SetUp(text, sprite ?? np.playerDisconnectSprite, textColor ?? np.settingsChangeColor, (Action)(() => np.OnMessageDestroy(newMessage)));
            np.ShiftMessages();
            np.AddMessageToQueue(newMessage);

            switch (sound)
            {
                case 1:
                    SoundManager.Instance.PlaySoundImmediate(np.playerDisconnectSound, false);
                    break;
                case 2:
                    SoundManager.Instance.PlaySoundImmediate(np.settingsChangeSound, false);
                    break;
                case 3:
                    SoundManager.Instance.PlaySoundImmediate(BeanNinja.GetKillSound(), false);
                    break;
            }
        }
    }

    public static string GetTeamColor(this Custom_Team team)
    {
        switch (team)
        {
            case Custom_Team.Impostor:
                return "#ff1919";
            case Custom_Team.Crewmate:
                return "#00ffff";
            case Custom_Team.Neutral:
                return ColorToHex(Color.gray);
            case Custom_Team.Coven:
                return "#9933ff";
            default:
                return "#ffffff";
        }
    }
    
    public static void RpcResetAbilityCooldown(this PlayerControl player)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        
        if (player.AmOwner)
        {
            player.Data.Role.SetCooldown();
        }
        else
        {
            MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(player.NetId, (byte)RpcCalls.ProtectPlayer, SendOption.Reliable, player.OwnerId);
            writer.WriteNetObject(player);
            writer.Write(0);
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
    }
    
    public static bool GetKeysDown(params KeyCode[] keys)
    {
        if (keys.Any(Input.GetKeyDown) && keys.All(Input.GetKey))
        {
            return true;
        }
        return false;
    }
    public static void RpcSetNameToAll(this PlayerControl player, string name)
    {
        var sender = new CustomRpcSender("RpcSetName", SendOption.Reliable, false);
        sender.RpcSetName(player, name);
        sender.SendMessage();
    }

    public static List<String> TriviaList = 
    [
    "You shouldn't be seeing this question. If you are, it's a bug, go report it.",
    "What was the first role to be added to TOHO?"
    ];
    public static string GetTriviaAnswer(int id)
    {
        var s = "Congratulations, you answered a question that doesn't even exist correctly. Smart-ass.";
        switch (id)
        {
            case 1:
                s = "Valkyrie";
                break;
        }
        return s.ToLower();
    }

    public static void NameNotify(this PlayerControl player, string name, float time = 3f)
    {
        player.RpcSetNameLocal(name);
        _ = new LateTask(() =>
        {
            player.SetNameWithRole();
        }, time);
    }
    
    public static void AddModifier(this PlayerControl player, CustomRoles modifier)
    {
        if (modifier.Category != RoleCategories.Modifier) return;
        Main.Modifiers[player.PlayerId].Add(modifier);
        player.SetNameWithRole();
    }
    
    public static void RemoveModifier(this PlayerControl player, CustomRoles modifier)
    {
        if (modifier.Category != RoleCategories.Modifier) return;
        if (Main.Modifiers[player.PlayerId]?.Contains(modifier) == true) Main.Modifiers[player.PlayerId].Remove(modifier);
        player.SetNameWithRole();
    }
    
    public static void SetNameWithRole(this PlayerControl seer, PlayerControl player = null, bool toAll = false, bool overrideToLivingRole = false)
    {
        CustomRoles role = null;

        if (player == null) player = seer;
        
        role = player.Data.IsDead && player.GetGhostRole() != Main.AllRoles["Crewmate Ghost"] && player.GetGhostRole() != Main.AllRoles["Impostor Ghost"] && player.GetGhostRole() != Main.AllRoles["Neutral Ghost"] && player.GetGhostRole() != Main.AllRoles["Coven Ghost"] ? player.GetGhostRole() : player.GetCustomRole();

        if (overrideToLivingRole) role = player.GetCustomRole();
        else role = player.Data.IsDead ? player.GetGhostRole() : player.GetCustomRole();

        var k = "";
        if (Main.Modifiers.ContainsKey(player.PlayerId)) foreach (var modifier in Main.Modifiers[player.PlayerId])
        {
            k += $" <color={modifier.RoleColor}>";
            k += "(";
            k += modifier.RoleName;
            k += ")";
            k += "</color>";
        }
        
        if (player.AmOwner)
        {
            if (role == null)
            {
                player.cosmetics.nameText.text = Main.PlayerNames[player.PlayerId];
                return;
            }   
            var h = "";
            
            h += $"<color={role.RoleColor}>";
            h += "<size=70%>";
            h += role.RoleName;
            h += "</color>";
            h += k;
            h += "</size>";
            h += $" <color={role.RoleColor}>";
            h += Main.PlayerNames[player.PlayerId];
            
            player.cosmetics.nameText.text = h;
            return;
        }

        if (role == null)
        {
            if (toAll) player.RpcSetNameToAll(Main.PlayerNames[player.PlayerId]);
            else if (player == seer) player.RpcSetNameLocal(Main.PlayerNames[player.PlayerId]);
            else seer.RpcSetNameSpecific(player, Main.PlayerNames[player.PlayerId]);
            return;
        }
        
        var s = "";
            
        s += $"<color={role.RoleColor}>";
        s += "<size=70%>";
        s += role.RoleName;
        s += "</color>";
        s += k;
        s += "</size>";
        s += $" <color={role.RoleColor}>";
        s += Main.PlayerNames[player.PlayerId];
        
        if (toAll) player.RpcSetNameToAll(s);
        else if (player == seer)
        {
            player.RpcSetNameLocal(s);
            if (player.GetCustomRoleTeam() == Custom_Team.Impostor)
            {
                foreach (var pc in PlayerControl.AllPlayerControls)
                {
                    if (pc.GetCustomRoleTeam() == Custom_Team.Impostor) pc.RpcSetNameSpecific(player, s);
                }
            }
            if (player.GetCustomRoleTeam() == Custom_Team.Coven)
            {
                foreach (var pc in PlayerControl.AllPlayerControls)
                {
                    if (pc.GetCustomRoleTeam() == Custom_Team.Coven) pc.RpcSetNameSpecific(player, s);
                }
            }
            foreach (var pc in PlayerControl.AllPlayerControls)
            {
                if (IsSameBetrayalTeam(player, pc)) pc.RpcSetNameSpecific(player, s);
            }
        }
        else seer.RpcSetNameSpecific(player, s);
    }
    
    public static IEnumerable<T> Shuffle<T>(this IEnumerable<T> collection)
    {
        var random = new Random();
        var list = collection.ToList();
        int n = list.Count;
        while (n > 1)
        {
            n--;
            int k = random.Next(n + 1);
            (list[n], list[k]) = (list[k], list[n]);
        }
        return list;
    }
    
    public static Dictionary<string, Sprite> CachedSprites = [];
    public static Sprite LoadSprite(string path, float pixelsPerUnit = 1f)
    {
        try
        {
            if (CachedSprites.TryGetValue(path + pixelsPerUnit, out var sprite)) return sprite;
            Texture2D texture = LoadTextureFromResources(path);
            sprite = Sprite.Create(texture, new(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
            sprite.hideFlags |= HideFlags.HideAndDontSave | HideFlags.DontSaveInEditor;
            return CachedSprites[path + pixelsPerUnit] = sprite;
        }
        catch (Exception e)
        {
            Main.Logger.LogInfo($"Failed to read Texture： {path}, error: {e.Message}");
        }
        return null;
    }
    public static Texture2D LoadTextureFromResources(string path)
    {
        try
        {
            var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(path);
            if (stream == null) throw new MissingManifestResourceException($"Resource not found: {path}");

            var texture = new Texture2D(1, 1, TextureFormat.ARGB32, false);
            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            texture.LoadImage(ms.ToArray(), false);
            return texture;
        }
        catch (Exception e)
        {
            Main.Logger.LogInfo($"Failed to read Texture： {path}, error: {e.Message}");
        }
        return null;
    }

        public static byte MsgToColor(string text, bool isHost = false)
    {
        text = text.ToLowerInvariant();
        text = text.Replace("色", string.Empty);
        int color;
        try { color = int.Parse(text); } catch { color = -1; }
        switch (text)
        {
            case "0":
            case "红":
            case "紅":
            case "red":
            case "Red":
            case "vermelho":
            case "Vermelho":
            case "крас":
            case "Крас":
            case "красн":
            case "Красн":
            case "красный":
            case "Красный":
                color = 0; break;
            case "1":
            case "蓝":
            case "藍":
            case "深蓝":
            case "blue":
            case "Blue":
            case "azul":
            case "Azul":
            case "син":
            case "Син":
            case "синий":
            case "Синий":
                color = 1; break;
            case "2":
            case "绿":
            case "綠":
            case "深绿":
            case "green":
            case "Green":
            case "verde-escuro":
            case "Verde-Escuro":
            case "Зел":
            case "зел":
            case "Зелёный":
            case "Зеленый":
            case "зелёный":
            case "зеленый":
                color = 2; break;
            case "3":
            case "粉红":
            case "pink":
            case "Pink":
            case "rosa":
            case "Rosa":
            case "Роз":
            case "роз":
            case "Розовый":
            case "розовый":
                color = 3; break;
            case "4":
            case "橘":
            case "orange":
            case "Orange":
            case "laranja":
            case "Laranja":
            case "оранж":
            case "Оранж":
            case "оранжевый":
            case "Оранжевый":
                color = 4; break;
            case "5":
            case "黄":
            case "黃":
            case "yellow":
            case "Yellow":
            case "amarelo":
            case "Amarelo":
            case "Жёлт":
            case "Желт":
            case "жёлт":
            case "желт":
            case "Жёлтый":
            case "Желтый":
            case "жёлтый":
            case "желтый":
                color = 5; break;
            case "6":
            case "黑":
            case "black":
            case "Black":
            case "preto":
            case "Preto":
            case "Чёрн":
            case "Черн":
            case "Чёрный":
            case "Черный":
            case "чёрный":
            case "черный":
                color = 6; break;
            case "7":
            case "白":
            case "white":
            case "White":
            case "branco":
            case "Branco":
            case "Белый":
            case "белый":
                color = 7; break;
            case "8":
            case "紫":
            case "purple":
            case "Purple":
            case "roxo":
            case "Roxo":
            case "Фиол":
            case "фиол":
            case "Фиолетовый":
            case "фиолетовый":
                color = 8; break;
            case "9":
            case "棕":
            case "brown":
            case "Brown":
            case "marrom":
            case "Marrom":
            case "Корич":
            case "корич":
            case "Коричневый":
            case "коричевый":
                color = 9; break;
            case "10":
            case "青":
            case "cyan":
            case "Cyan":
            case "ciano":
            case "Ciano":
            case "Голуб":
            case "голуб":
            case "Голубой":
            case "голубой":
                color = 10; break;
            case "11":
            case "黄绿":
            case "黃綠":
            case "浅绿":
            case "lime":
            case "Lime":
            case "verde-claro":
            case "Verde-Claro":
            case "Лайм":
            case "лайм":
            case "Лаймовый":
            case "лаймовый":
                color = 11; break;
            case "12":
            case "红褐":
            case "紅褐":
            case "深红":
            case "maroon":
            case "Maroon":
            case "bordô":
            case "Bordô":
            case "vinho":
            case "Vinho":
            case "Борд":
            case "борд":
            case "Бордовый":
            case "бордовый":
                color = 12; break;
            case "13":
            case "玫红":
            case "玫紅":
            case "浅粉":
            case "rose":
            case "Rose":
            case "rosa-claro":
            case "Rosa-Claro":
            case "Светло роз":
            case "светло роз":
            case "Светло розовый":
            case "светло розовый":
            case "Сирень":
            case "сирень":
            case "Сиреневый":
            case "сиреневый":
                color = 13; break;
            case "14":
            case "焦黄":
            case "焦黃":
            case "淡黄":
            case "banana":
            case "Banana":
            case "Банан":
            case "банан":
            case "Банановый":
            case "банановый":
                color = 14; break;
            case "15":
            case "灰":
            case "gray":
            case "Gray":
            case "cinza":
            case "Cinza":
            case "grey":
            case "Grey":
            case "Сер":
            case "сер":
            case "Серый":
            case "серый":
                color = 15; break;
            case "16":
            case "茶":
            case "tan":
            case "Tan":
            case "bege":
            case "Bege":
            case "Загар":
            case "загар":
            case "Загаровый":
            case "загаровый":
                color = 16; break;
            case "17":
            case "珊瑚":
            case "coral":
            case "Coral":
            case "salmão":
            case "Salmão":
            case "Корал":
            case "корал":
            case "Коралл":
            case "коралл":
            case "Коралловый":
            case "коралловый":
                color = 17; break;

            case "18": case "隐藏": case "?": color = 18; break;
        }
        return !isHost && color == 18 ? byte.MaxValue : color is < 0 or > 18 ? byte.MaxValue : Convert.ToByte(color);
    }
    
    public static PlayerControl GetPlayerById(this byte PlayerId)
    {
        foreach (var pc in PlayerControl.AllPlayerControls)
        {
            if (pc.PlayerId == PlayerId) return pc;
        }

        return null;
    }

    public static string GetString(string key)
    {
        switch (Main.CurrentLanguageId)
        {
            default:
                var val = English.Strings[key];
                if (val != null) return val;
                break;
        }
        return string.Empty;
    }
    
    public static string GetRegionName(IRegionInfo region = null)
    {
        try
        {
            region ??= ServerManager.Instance.CurrentRegion;
        }

        catch (Exception e)
        {
            Main.Logger.LogInfo($"{e}");
        }

        string name = "";
        try
        {
            name = region.Name;
        }
        
        catch (Exception e)
        {
            Main.Logger.LogInfo($"{e}");
        }

        if (AmongUsClient.Instance.NetworkMode != NetworkModes.OnlineGame)
        {
            name = "Local Games";
            return name;
        }

        if (region.PingServer.EndsWith(".among.us", StringComparison.Ordinal))
        {
            // Official Server
            if (name == "North America") name = "NA";
            else if (name == "Europe") name = "EU";
            else if (name == "Asia") name = "AS";

            return name;
        } 
        var Ip = region.Servers.FirstOrDefault()?.Ip ?? string.Empty;

        if (Ip.Contains("aumods.us", StringComparison.Ordinal) || Ip.Contains("duikbo.at", StringComparison.Ordinal))
        {
            // Official Modded Server
            if (Ip.Contains("au-eu")) name = "MEU";
            else if (Ip.Contains("au-as")) name = "MAS";
            else if (Ip.Contains("www.")) name = "MNA";

            return name;
        }

        if (Ip.Contains("moddedamong.us", StringComparison.Ordinal))
        {
            // MAUL Server
            if (Ip.Contains("au")) name = "MAUL NA";
            else if (Ip.Contains("eu")) name = "MAUL EU";

            return name;
        }

        if (Ip.Contains("gurge44.eu", StringComparison.Ordinal))
        {
            // EHR Server
            if (Ip.Contains("play-hu")) name = "GG HU";
            else if (Ip.Contains("play-us")) name = "GG US";

            return name;
        }

        if (name.Contains("nikocat233", StringComparison.OrdinalIgnoreCase))
        {
            name = name.Replace("nikocat233", "Niko233", StringComparison.OrdinalIgnoreCase);
        }

        return name;
    }
    public static void DestroyTranslator(this GameObject obj)
    {
        var translator = obj.GetComponent<TextTranslatorTMP>();
        if (translator != null)
        {
            UnityEngine.Object.Destroy(translator);
        }
    }
    public static void DestroyTranslator(this MonoBehaviour obj) => obj.gameObject.DestroyTranslator();

    public static BooleanOptionItem GetBooleanOptionItemFromId(string id)
    {
        foreach (var option in Main.AllBooleanOptionItems.Where(x => x.Id == id)) return option;
        return null;
    }

    public static void SyncSettings(this PlayerControl player)
    {
        
    }
    
    public static NumberOptionItem GetNumberOptionItemFromId(string id)
    {
        foreach (var option in Main.AllNumberOptionItems.Where(x => x.Id == id)) return option;
        return null;
    }

    public static List<RoleOptionItem> GetRoleOptionItemFromCategory(this RoleCategories category)
    {
        switch (category)
        {
            case RoleCategories.CrewmateVanilla:
            case RoleCategories.CrewmateVanillaGhost:        
            case RoleCategories.CrewmateHindering:
            case RoleCategories.CrewmateGhosts:
            case RoleCategories.CrewmateInvestigative:         
            case RoleCategories.CrewmateKilling:
            case RoleCategories.CrewmatePower:           
            case RoleCategories.CrewmateSupport:             
                return GameSettingMenuPatch.CrewmateSettings;
            case RoleCategories.ImpostorGhosts:
            case RoleCategories.ImpostorConcealing:
            case RoleCategories.ImpostorHindering:
            case RoleCategories.ImpostorKilling:
            case RoleCategories.ImpostorSupport:
            case RoleCategories.ImpostorVanilla:
            case RoleCategories.ImpostorVanillaGhosts:
                return GameSettingMenuPatch.ImpostorSettings;
            case RoleCategories.NeutralBenign:
            case RoleCategories.NeutralIndependent:
            case RoleCategories.NeutralGhosts:
            case RoleCategories.NeutralKilling:
                return GameSettingMenuPatch.NeutralSettings;
            case RoleCategories.CovenTrickery:
            case RoleCategories.CovenUtility:
            case RoleCategories.CovenKilling:
            case RoleCategories.CovenPower:
            case RoleCategories.CovenGhosts:
                return GameSettingMenuPatch.CovenSettings;
            case RoleCategories.Modifier:
                return GameSettingMenuPatch.ModifierSettings;
        }
        return null;
    }

    public static bool IsKillButton(this RoleTypes role)
    {
        if (role == RoleTypes.Impostor) return true;
        if (role == RoleTypes.Shapeshifter) return true;
        if (role == RoleTypes.Viper) return true;
        if (role == RoleTypes.Phantom) return true;
        return false;
    }
    
    public static PlayerControl GetPlayerById(int PlayerId)
    {
        return PlayerControl.AllPlayerControls.ToArray().FirstOrDefault(pc => pc.PlayerId == PlayerId) ?? null;
    }
    
    public static void DumpLog()
    {
        string f = $"{Main.TohoData}/LOGS/";;
        string t = DateTime.Now.ToString("yyyy-MM-dd_HH.mm.ss");
        string filename = $"{f}TOHO-v{Main.DisplayVersion}{Main.DisplaySuffix}-{t}.log";
        if (!Directory.Exists(f)) Directory.CreateDirectory(f);
        FileInfo file = new(@$"{Environment.CurrentDirectory}/BepInEx/LogOutput.log");
        file.CopyTo(@filename);
        
        SendChatMessage(PlayerControl.LocalPlayer, "Log dumped in your folder.");

        ProcessStartInfo psi = new("Explorer.exe") { Arguments = "/e,/select," + @filename.Replace("/", "\\") };
        Process.Start(psi);
    }

    public static CustomRoles GetCustomRole(this PlayerControl player)
    {
        if (player == null || !Main.CustomRoles.ContainsKey(player.PlayerId)) return null;
        var role = Main.CustomRoles[player.PlayerId];
        if (role != null) return role;
        return null;
    }
    public static CustomRoles GetActiveRole(this PlayerControl player)
    {
        if (player.Data.IsDead) return player.GetGhostRole();
        else return player.GetCustomRole();
    }
    public static CustomRoles GetGhostRole(this PlayerControl player)
    {
        if (player == null || !Main.GhostRoles.ContainsKey(player.PlayerId)) return null;
        var role = Main.GhostRoles[player.PlayerId];
        if (role != null) return role;
        return null;
    }

    public static void SetCustomRole(this PlayerControl player, CustomRoles role)
    {
        if (player == null) return;
        Main.CustomRoles[player.PlayerId] = role;
        player.RpcSetRoleBasis(role.Basis);
    }
    
    public static bool IsPlayerCrewmate(this PlayerControl player)
    {
        if (Main.Modifiers.TryGetValue(player.PlayerId, out var list)) foreach (var modifier in list)
        {
            if (modifier.RoleName == "Admired") return true;
            if (modifier.RoleName == "Madmate") return false;
            if (modifier.RoleName == "Covener") return false;
        }

        if (player.IsPlayerRecruited()) return false;
        
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.CrewmateVanilla) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.CrewmateVanillaGhost) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.CrewmateHindering) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.CrewmateInvestigative) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.CrewmateKilling) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.CrewmatePower) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.CrewmateSupport) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.CrewmateGhosts) return true;
        return false;
    }
    public static bool IsPlayerImpostor(this PlayerControl player)
    {
        if (Main.Modifiers.TryGetValue(player.PlayerId, out var list)) foreach (var modifier in list)
        {
            if (modifier.RoleName == "Admired") return false;
            if (modifier.RoleName == "Madmate") return true;
            if (modifier.RoleName == "Covener") return false;
        }
        if (player.IsPlayerRecruited()) return false;

        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.ImpostorVanilla) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.ImpostorConcealing) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.ImpostorGhosts) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.ImpostorVanillaGhosts) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.ImpostorHindering) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.ImpostorKilling) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.ImpostorSupport) return true;
        return false;
    }

    public static bool IsPlayerNeutralKiller(this PlayerControl player)
    {
        if (Main.Modifiers.TryGetValue(player.PlayerId, out var list)) foreach (var modifier in list)
        {
            if (modifier.RoleName == "Admired") return false;
            if (modifier.RoleName == "Madmate") return false;
            if (modifier.RoleName == "Covener") return false;
        }
        if (player.IsPlayerRecruited()) return false;

        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.NeutralKilling) return true;
        return false;
    }
    public static bool IsPlayerNeutral(this PlayerControl player)
    {
        if (Main.Modifiers.TryGetValue(player.PlayerId, out var list)) foreach (var modifier in list)
        {
            if (modifier.RoleName == "Admired") return false;
            if (modifier.RoleName == "Madmate") return false;
            if (modifier.RoleName == "Covener") return false;
        }
        if (player.IsPlayerRecruited()) return true;

        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.NeutralBenign) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.NeutralIndependent) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.NeutralGhosts) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.NeutralKilling) return true;
        return false;
    }
    public static bool IsPlayerCoven(this PlayerControl player)
    {        
        if (Main.Modifiers.TryGetValue(player.PlayerId, out var list)) foreach (var modifier in list)
        {
            if (modifier.RoleName == "Admired") return false;
            if (modifier.RoleName == "Madmate") return false;
            if (modifier.RoleName == "Covener") return true;
        }
        if (player.IsPlayerRecruited()) return false;

        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.CovenUtility) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.CovenTrickery) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.CovenPower) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.CovenKilling) return true;
        if (player.GetCustomRole() != null && player.GetCustomRole().Category == RoleCategories.CovenGhosts) return true;
        return false;
    }

    public static bool IsPlayerRecruited(this PlayerControl player)
    {
        if (Main.Modifiers.TryGetValue(player.PlayerId, out var list)) foreach (var modifier in list)
        {
            if (modifier.BetrayalBase != null) return true;
        }

        if (player.GetCustomRole() == null) return false;
        if (player.GetCustomRole().BetrayalBase != null) return true;
        return false;
    }
    
    public static void Vaporize(this PlayerControl target)
    {
        target.Data.IsDead = true;
        MessageWriter writer = AmongUsClient.Instance.StartRpcImmediately(target.NetId, (byte)RpcCalls.Exiled, SendOption.None, target.OwnerId);
        AmongUsClient.Instance.FinishRpcImmediately(writer);
    }

    public static void RpcGuardAndKill(this PlayerControl killer, PlayerControl target = null)
    {
        if (!AmongUsClient.Instance.AmHost) return;

        if (target == null) target = killer;

        // Host
        if (killer.AmOwner)
        {
            killer.MurderPlayer(target, MurderResultFlags.FailedProtected);
        }
        // Other Clients
        else
        {
            var writer = AmongUsClient.Instance.StartRpcImmediately(killer.NetId, (byte)RpcCalls.MurderPlayer, SendOption.Reliable, killer.Data.ClientId);
            writer.WriteNetObject(target);
            writer.Write((int)MurderResultFlags.FailedProtected);
            AmongUsClient.Instance.FinishRpcImmediately(writer);
        }
    }
    
    public static Vent GetRandomVent()
    {
        var vents = ShipStatus.Instance.AllVents;
        int i = new Random().Next(vents.Count);
        var vent = vents[i];
        return vent;
    }
    
    public static void ResetKillCooldown(this PlayerControl player)
    {
        if (CustomGameOptionsManager.PlayerOptions.ContainsKey(player)) player.SetKillTimer(CustomGameOptionsManager.PlayerOptions[player].GetFloat(FloatOptionNames.KillCooldown));
        player.RpcGuardAndKill();
    }
    
    public static void ViperKill(this PlayerControl killer, PlayerControl target)
    {
        killer.RpcSetRoleBasis(RoleTypes.Viper, toAll: true);
        killer.MurderPlayer(target);
        killer.RpcSetRoleBasis(RoleTypes.Crewmate, toAll: false);
        killer.RpcSetRoleBasis(Main.CustomRoles[target.PlayerId].Basis);
    }
    
    public static void MurderPlayer(this PlayerControl killer, PlayerControl target)
    {
        killer.RpcMurderPlayer(target, true);
        target.RpcSetRoleBasis(Main.GhostRoles[target.PlayerId].Basis);
    }

    public static void RpcRevive(this PlayerControl player)
    {
        player.RpcSetRoleBasis(Main.CustomRoles[player.PlayerId].Basis);
        player.ResetKillCooldown();
    }

    public static void WinTheGame(List<byte> winners)
    {
        GameEndCheckerForNormal.IsGameEnd = true;
        GameEndCheckerForNormal.Winners = winners;
    }
    
    public static Custom_Team GetCustomRoleTeam(this PlayerControl player)
    {
        if (IsPlayerCrewmate(player)) return Custom_Team.Crewmate;
        if (IsPlayerImpostor(player)) return Custom_Team.Impostor;
        if (IsPlayerNeutral(player)) return Custom_Team.Neutral;
        if (IsPlayerCoven(player)) return Custom_Team.Coven;
        return Custom_Team.Unknown;
    }
    public static bool IsRoleCrewmate(this CustomRoles role)
    {
        if (role.Category == RoleCategories.CrewmateVanilla) return true;
        if (role.Category == RoleCategories.CrewmateVanillaGhost) return true;
        if (role.Category == RoleCategories.CrewmateHindering) return true;
        if (role.Category == RoleCategories.CrewmateInvestigative) return true;
        if (role.Category == RoleCategories.CrewmateKilling) return true;
        if (role.Category == RoleCategories.CrewmatePower) return true;
        if (role.Category == RoleCategories.CrewmateSupport) return true;
        if (role.Category == RoleCategories.CrewmateGhosts) return true;
        return false;
    }
    public static bool IsRoleImpostor(this CustomRoles role)
    {
        if (role.Category == RoleCategories.ImpostorVanilla) return true;
        if (role.Category == RoleCategories.ImpostorConcealing) return true;
        if (role.Category == RoleCategories.ImpostorGhosts) return true;
        if (role.Category == RoleCategories.ImpostorHindering) return true;
        if (role.Category == RoleCategories.ImpostorKilling) return true;
        if (role.Category == RoleCategories.ImpostorSupport) return true;
        if (role.Category == RoleCategories.ImpostorVanillaGhosts) return true;
        return false;
    }
    public static bool IsRoleNeutral(this CustomRoles role)
    {
        if (role.Category == RoleCategories.NeutralBenign) return true;
        if (role.Category == RoleCategories.NeutralIndependent) return true;
        if (role.Category == RoleCategories.NeutralGhosts) return true;
        if (role.Category == RoleCategories.NeutralKilling) return true;
        return false;
    }
    public static bool IsRoleCoven(this CustomRoles role)
    {        
        if (role.Category == RoleCategories.CovenUtility) return true;
        if (role.Category == RoleCategories.CovenTrickery) return true;
        if (role.Category == RoleCategories.CovenPower) return true;
        if (role.Category == RoleCategories.CovenKilling) return true;
        if (role.Category == RoleCategories.CovenGhosts) return true;
        return false;
    }

    public static Custom_Team GetCustomRoleTeamFromRole(this CustomRoles role)
    {
        if (IsRoleCrewmate(role)) return Custom_Team.Crewmate;
        if (IsRoleImpostor(role)) return Custom_Team.Impostor;
        if (IsRoleNeutral(role)) return Custom_Team.Neutral;
        if (IsRoleCoven(role)) return Custom_Team.Coven;
        return Custom_Team.Unknown;
    }
    
    public static float GetDirection(this Vector2 v, Vector2 other)
    {
        Vector2 direction = other - v;
        return MathF.Atan2(direction.y, direction.x) * (180f / MathF.PI);
    }

    public static string GetArrow(this Vector2 v, Vector2 other)
    {
        if (Vector2.Distance(v, other) < 0.5f) return "・";
        
        // ↑ - 90
        // ↗ - 45
        // → - 0
        // ↘ - 315
        // ↓ - 270
        // ↙ - 225
        // ← - 180
        // ↖ - 135
        
        var dir = v.GetDirection(other);
        if (dir > 337.5f) return "→";
        if (dir > 292.5f) return "↘";
        if (dir > 247.5f) return "↓";
        if (dir > 202.5f) return "↙";
        if (dir > 157.5f) return "←";
        if (dir > 112.5f) return "↖";
        if (dir > 67.5f) return "↑";
        if (dir > 22.5f) return "↗";
        
        return "→";
    }

    public static void SendChatMessage(this PlayerControl sendTo, string text, string title = "", bool toAll = false)
    {
        if (!AmongUsClient.Instance.AmHost) return;
        if (title == "") title = "<color=#aaaaff>System Message</color>";
        if (title.Count(x => x == '\u2605') == 2 && !title.Contains('\n'))
        {
            if (title.Contains('<') && title.Contains('>') && title.Contains('#'))
                title = $"{title[..(title.IndexOf('>') + 1)]}\u27a1{title.Replace("\u2605", "")[..(title.LastIndexOf('<') - 2)]}\u2b05";
            else title = "\u27a1" + title.Replace("\u2605", "") + "\u2b05";
        }

        text = text.Replace("color=", string.Empty);

        if (text.Length > 100) text += "\n<size=0%>.</size>";
        
        if (text.Length > 981)
        {
            var msg = text.Substring(0, 981);
            int lastSpace = msg.LastIndexOf(' ');
            msg = msg.Substring(0, lastSpace);
            msg += "\n<size=0%>.</size>";
            var excess = text.Substring(lastSpace);

            if (toAll) sendTo.RpcSendChatMessage(msg, title, toAll: true);
            else sendTo.RpcSendChatMessage(msg, title);
            sendTo.SendChatMessage(excess, title, toAll);
            return;
        };

        if (toAll) sendTo.RpcSendChatMessage(text, title, toAll: true);
        else sendTo.RpcSendChatMessage(text, title);
    }
    
    public static string ColorToHex(Color color)
    {
        Color32 color32 = (Color32)color;
        return $"#{color32.r:X2}{color32.g:X2}{color32.b:X2}{color32.a:X2}";
    }

    public static string GradientText(string text, Color start, Color end)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;
        StringBuilder sb = new StringBuilder();

        for (int i = 0; i < text.Length; i++)
        {
            float t = (float)i / (text.Length - 1);
            Color blended = Color.Lerp(start, end, t);

            string hexColor = ColorUtility.ToHtmlStringRGB(blended);
            sb.Append($"<color=#{hexColor}>{text[i]}</color>");
        }

        return sb.ToString();
    }
    
    public static string GradientColorText(string text, int ColorId)
    {
        if (string.IsNullOrEmpty(text)) return string.Empty;

        Color start = Color.white;
        Color end = Color.white;

        switch (ColorId)
        {
            case 0:
                start = new Color32(215, 30, 34, byte.MaxValue);
                end = new Color32(122, 8, 56, byte.MaxValue);
                break;
            case 1:
                start = new Color32(29, 60, 233, byte.MaxValue);
                end = new Color32(9, 21, 142, byte.MaxValue);
                break;
            case 2:
                start = new Color32(27, 145, 62, byte.MaxValue);
                end = new Color32(10, 77, 46, byte.MaxValue);
                break;
            case 3:
                start = new Color32(255, 9, 212, byte.MaxValue);
                end = new Color32(172, 43, 174, byte.MaxValue);
                break;
            case 4:
                start = new Color32(255, 141, 28, byte.MaxValue);
                end = new Color32(180, 62, 21, byte.MaxValue);
                break;
            case 5:
                start = new Color32(195, 136, 24, byte.MaxValue);
                end = new Color32(255, 255, 103, byte.MaxValue);
                break;
            case 6:
                start = new Color32(74, 86, 94, byte.MaxValue);
                end = new Color32(30, 31, 38, byte.MaxValue);
                break;
            case 7:
                start = new Color32(233, 247, 255, byte.MaxValue);
                end = new Color32(132, 149, 192, byte.MaxValue);
                break;
            case 8:
                start = new Color32(120, 62, 210, byte.MaxValue);
                end = new Color32(59, 23, 124, byte.MaxValue);
                break;
            case 9:
                start = new Color32(128, 88, 45, byte.MaxValue);
                end = new Color32(94, 38, 21, byte.MaxValue);
                break;
            case 10:
                start = new Color32(68, 255, 247, byte.MaxValue);
                end = new Color32(36, 169, 191, byte.MaxValue);
                break;
            case 11:
                start = new Color32(91, 254, 75, byte.MaxValue);
                end = new Color32(21, 167, 66, byte.MaxValue);
                break;
            case 12:
                start = new Color32(108, 43, 61, byte.MaxValue);
                end = new Color32(65, 15, 26, byte.MaxValue);
                break;
            case 13:
                start = new Color32(255, 214, 236, byte.MaxValue);
                end = new Color32(222, 146, 179, byte.MaxValue);
                break;
            case 14:
                start = new Color32(255, 255, 190, byte.MaxValue);
                end = new Color32(210, 188, 37, byte.MaxValue);
                break;
            case 15:
                start = new Color32(131, 151, 167, byte.MaxValue);
                end = new Color32(70, 86, 100, byte.MaxValue);
                break;
            case 16:
                start = new Color32(159, 153, 137, byte.MaxValue);
                end = new Color32(81, 65, 62, byte.MaxValue);
                break;
            case 17:
                start = new Color32(236, 117, 120, byte.MaxValue);
                end = new Color32(180, 67, 98, byte.MaxValue);
                break;
        }
        
        StringBuilder sb = new StringBuilder();

        for (int i = 0; i < text.Length; i++)
        {
            float t = (float)i / (text.Length - 1);
            Color blended = Color.Lerp(start, end, t);

            string hexColor = ColorUtility.ToHtmlStringRGB(blended);
            sb.Append($"<color=#{hexColor}>{text[i]}</color>");
        }

        return sb.ToString();
    }
    public static string ColorText(int ColorId)
    {
        switch (ColorId)
        {
            case 0:
                return Utils.ColorToHex(new Color32(215, 30, 34, byte.MaxValue));
            case 1:
                return Utils.ColorToHex(new Color32(29, 60, 233, byte.MaxValue));
            case 2:
                return Utils.ColorToHex(new Color32(27, 145, 62, byte.MaxValue));
            case 3:
                return Utils.ColorToHex(new Color32(255, 9, 212, byte.MaxValue));
            case 4:
                return Utils.ColorToHex(new Color32(255, 141, 28, byte.MaxValue));
            case 5:
                return Utils.ColorToHex(new Color32(195, 136, 24, byte.MaxValue));
            case 6:
                return Utils.ColorToHex(new Color32(74, 86, 94, byte.MaxValue));
            case 7:
                return Utils.ColorToHex(new Color32(233, 247, 255, byte.MaxValue));
            case 8:
                return Utils.ColorToHex(new Color32(120, 62, 210, byte.MaxValue));
            case 9:
                return Utils.ColorToHex(new Color32(128, 88, 45, byte.MaxValue));
            case 10:
                return Utils.ColorToHex(new Color32(68, 255, 247, byte.MaxValue));
            case 11:
                return Utils.ColorToHex(new Color32(91, 254, 75, byte.MaxValue));
            case 12:
                return Utils.ColorToHex(new Color32(108, 43, 61, byte.MaxValue));
            case 13:
                return Utils.ColorToHex(new Color32(255, 214, 236, byte.MaxValue));
            case 14:
                return Utils.ColorToHex(new Color32(255, 255, 190, byte.MaxValue));
            case 15:
                return Utils.ColorToHex(new Color32(131, 151, 167, byte.MaxValue));
            case 16:
                return Utils.ColorToHex(new Color32(159, 153, 137, byte.MaxValue));
            case 17:
                return Utils.ColorToHex(new Color32(236, 117, 120, byte.MaxValue));
        }
        return "#ffffff"; 
    }
}

public enum Custom_Team
{
    Crewmate,
    Impostor,
    Neutral,
    Coven,
    Unknown
}