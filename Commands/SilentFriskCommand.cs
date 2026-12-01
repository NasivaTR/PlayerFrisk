using System.Collections.Generic;
using PlayerFrisk.Services;
using Rocket.API;
using Rocket.Unturned.Player;
using UnityEngine;

namespace PlayerFrisk.Commands
{
    public class SilentFriskCommand : IRocketCommand
    {
        private static readonly List<string> CommandAliases = new List<string>();
        private static readonly List<string> CommandPermissions = new List<string> { "playerfrisk.admin" };

        public AllowedCaller AllowedCaller => AllowedCaller.Player;
        public string Name => "friskadmin";
        public string Help => "Open a hidden search on any online player.";
        public string Syntax => "/friskadmin <player>";
        public List<string> Aliases => CommandAliases;
        public List<string> Permissions => CommandPermissions;

        public void Execute(IRocketPlayer caller, string[] command)
        {
            PlayerFriskPlugin plugin = PlayerFriskPlugin.Instance;
            if (plugin?.Coordinator == null || caller is not UnturnedPlayer viewer)
            {
                return;
            }

            if (command == null || command.Length < 1 || string.IsNullOrWhiteSpace(command[0]))
            {
                plugin.Coordinator.SendRichMessage(viewer.Player, plugin.Translate("admin_usage"), Color.white, plugin.Configuration.Instance.ChatIcon, viewer.Player?.channel?.owner);
                return;
            }

            string query = string.Join(" ", command).Trim();
            UnturnedPlayer target = FriskCoordinator.FindOnlinePlayer(query);

            if (target?.Player == null)
            {
                string safeQuery = FriskCoordinator.SanitizeRichText(query);
                plugin.Coordinator.SendRichMessage(viewer.Player, plugin.Translate("player_not_found", safeQuery), Color.red, plugin.Configuration.Instance.ChatIcon, viewer.Player?.channel?.owner);
                return;
            }

            plugin.Coordinator.TryFriskSpecific(viewer, target, silentAdmin: true);
        }
    }
}
