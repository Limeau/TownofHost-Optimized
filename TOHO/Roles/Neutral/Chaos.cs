using System.Collections.Generic;
using System.Linq;
using AmongUs.GameOptions;
using TOHO;
using UnityEngine.Events;

public static class NeutralChaos
{
    public static PlayerControl InnoTarget;

    public static void SetupCustomRoles()
    {
        var god = new CustomRoles("Limeau.God", "God", "Control the entire game!", "The God is able to see everyone's roles. If the God survives until the end of the game, they will win alone. However, every meeting, every player will be informed of the God's presence.", "#DBAA16", RoleTypes.Crewmate, RoleCategories.NeutralChaos);
        god.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            GuessManager.BlacklistedGuessers.Add(player);
            
            if (!player.Data.IsDead)  PlayerControl.AllPlayerControls.ToArray().FirstOrDefault(x => !x.Data.IsDead).SendChatMessage("At the start of this meeting, the God is still alive!", "<color=DBAA16>Divine Intervention</color>", toAll: true);
            foreach (var pc in PlayerControl.AllPlayerControls)
            {
                player.SetNameWithRole(pc);
            }
        }));
        god.AddOnCallMeeting((UnityAction<PlayerControl>)((PlayerControl player) =>
        { 
            foreach (var pc in PlayerControl.AllPlayerControls) 
            { 
                player.SetNameWithRole(pc);
            }
        }));
        god.AddOnEndGame((UnityAction<PlayerControl>)((PlayerControl player) =>
        {
            if (!player.Data.IsDead)
            {
                GameEndCheckerForNormal.Winners.Clear();
                GameEndCheckerForNormal.Winners.Add(player.PlayerId);
            }
        }));
        
        var innocent = new CustomRoles("Limeau.Innocent", "Innocent", "Frame someone to win the game!", "As the Innocent, you can use your kill button on someone to make them kill you. If that player is ejected in the next meeting, you will win the game.", "#78613D", RoleTypes.Impostor, RoleCategories.NeutralChaos);
        innocent.AddOnGameStart((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            InnoTarget = null;
        }));
        innocent.AddOnMurder((UnityAction<PlayerControl, PlayerControl>)((PlayerControl pc, PlayerControl framed) =>
        {
            InnoTarget = framed;
            framed.MurderPlayer(pc);
        }), isKiller: true, allow: false);
        innocent.AddOnEject((UnityAction<PlayerControl>)((PlayerControl a) =>
        {
            if (a == InnoTarget)
            {
                List<byte> win = [];
                foreach (var player in PlayerControl.AllPlayerControls.ToArray().Where(x => Main.CustomRoles[x.PlayerId].RoleName == "Innocent")) win.Add(player.PlayerId);
                Utils.WinTheGame(win);
            }
            else InnoTarget = null;
        }));
    }
}