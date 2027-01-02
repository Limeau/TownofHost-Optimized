using System.Collections.Generic;
using System.Linq;
using TOHO;

public static class GuessManager
{
    public static List<PlayerControl> BlacklistedGuessers = [];
    public static bool CanIGuess(this PlayerControl player)
    {
        if (BlacklistedGuessers.Contains(player)) return false;
        
        if (player.GetCustomRoleTeam() == Custom_Team.Crewmate && Options.CrewCanGuess.Value) return true;
        if (player.GetCustomRoleTeam() == Custom_Team.Impostor && Options.ImpsCanGuess.Value) return true;
        if (player.GetCustomRoleTeam() == Custom_Team.Neutral && Options.NeutralsCanGuess.Value) return true;
        if (player.GetCustomRoleTeam() == Custom_Team.Coven && Options.CovenCanGuess.Value) return true;
        return false;
    }
    public static void TryGuess(this PlayerControl sender, string[] args)
    {
        if (!sender.CanIGuess()) return;
        if (int.TryParse(args[1], out int playerId))
        {
            var player = Utils.GetPlayerById(playerId);
            if (Main.AllRoles.ContainsKey(args[2].ToLower()) && player != null)
            {
                if (args[2].ToLower() == player.GetCustomRole().RoleName.ToLower())
                {
                    player.Vaporize();
                    Main.RealKillers[player.PlayerId] = sender.PlayerId;
                    PlayerControl.AllPlayerControls.ToArray().FirstOrDefault(x => !x.Data.IsDead).SendChatMessage($"{Main.PlayerNames[player.PlayerId]} was guessed", toAll: true);
                }
                else
                {
                    sender.Vaporize();
                    Main.RealKillers[sender.PlayerId] = sender.PlayerId;
                    PlayerControl.AllPlayerControls.ToArray().FirstOrDefault(x => !x.Data.IsDead).SendChatMessage($"{Main.PlayerNames[sender.PlayerId]} has misguessed", toAll: true);
                }
            }
            else
            {
                sender.SendChatMessage("Incorrectly used guesser command. The player is either null or you did not type a role.");
            }
        }
        else
        {
            sender.SendChatMessage("Incorrectly used guesser command. No PlayerId found from the command you entered.");
        }
    }
}