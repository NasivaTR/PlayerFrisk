using System.Collections.Generic;
using PlayerFrisk.Services;
using Rocket.API;
using Rocket.Unturned.Player;
using UnityEngine;

namespace PlayerFrisk.Commands
{
    public class FriskCommand : IRocketCommand
    {
        private static readonly List<string> CommandAliases = new List<string>();
        private static readonly List<string> CommandPermissions = new List<string> { "playerfrisk.check" };

        public AllowedCaller AllowedCaller => AllowedCaller.Player;
        public string Name => "frisk";
        public string Help => "Pat down the player in your crosshair or send a consent search request.";
        public string Syntax => "/frisk [player]";
        public List<string> Aliases => CommandAliases;
        public List<string> Permissions => CommandPermissions;

        public void Execute(IRocketPlayer caller, string[] command)
        {
            PlayerFriskPlugin plugin = PlayerFriskPlugin.Instance;
            if (plugin?.Coordinator == null || caller is not UnturnedPlayer viewer)
            {
                return;
            }

            if (command == null || command.Length == 0)
            {
                plugin.Coordinator.TryFriskLookTarget(viewer);
                return;
            }

            string query = string.Join(" ", command).Trim();
            if (string.IsNullOrEmpty(query))
            {
                plugin.Coordinator.TryFriskLookTarget(viewer);
                return;
            }

            UnturnedPlayer target = FriskCoordinator.FindOnlinePlayer(query);
            if (target?.Player == null)
            {
                string safeQuery = FriskCoordinator.SanitizeRichText(query);
                plugin.Coordinator.SendRichMessage(viewer.Player, plugin.Translate("player_not_found", safeQuery), Color.red, plugin.Configuration.Instance.ChatIcon, viewer.Player?.channel?.owner);
                return;
            }

            plugin.Coordinator.SendFriskRequest(viewer, target);
        }
    }
}
