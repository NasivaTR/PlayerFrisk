using System.Collections.Generic;
using Rocket.API;
using Rocket.Unturned.Player;

namespace PlayerFrisk.Commands
{
    public class FriskAcceptCommand : IRocketCommand
    {
        private static readonly List<string> CommandAliases = new List<string>();
        private static readonly List<string> CommandPermissions = new List<string> { "playerfrisk.accept" };

        public AllowedCaller AllowedCaller => AllowedCaller.Player;
        public string Name => "friskaccept";
        public string Help => "Accept a pending consent search request.";
        public string Syntax => "/friskaccept";
        public List<string> Aliases => CommandAliases;
        public List<string> Permissions => CommandPermissions;

        public void Execute(IRocketPlayer caller, string[] command)
        {
            if (caller is UnturnedPlayer target)
            {
                PlayerFriskPlugin.Instance?.Coordinator?.AcceptFriskRequest(target);
            }
        }
    }
}
