using System.Collections.Generic;
using Rocket.API;
using Rocket.Unturned.Player;

namespace PlayerFrisk.Commands
{
    public class FriskDenyCommand : IRocketCommand
    {
        private static readonly List<string> CommandAliases = new List<string>();
        private static readonly List<string> CommandPermissions = new List<string> { "playerfrisk.deny" };

        public AllowedCaller AllowedCaller => AllowedCaller.Player;
        public string Name => "friskdeny";
        public string Help => "Decline a pending consent search request.";
        public string Syntax => "/friskdeny";
        public List<string> Aliases => CommandAliases;
        public List<string> Permissions => CommandPermissions;

        public void Execute(IRocketPlayer caller, string[] command)
        {
            if (caller is UnturnedPlayer target)
            {
                PlayerFriskPlugin.Instance?.Coordinator?.DenyFriskRequest(target);
            }
        }
    }
}
