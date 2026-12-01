using System;
using HarmonyLib;
using PlayerFrisk.Patches;
using PlayerFrisk.Services;
using Rocket.API.Collections;
using Rocket.Core.Plugins;
using Rocket.Unturned;
using Rocket.Unturned.Events;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using Logger = Rocket.Core.Logging.Logger;

namespace PlayerFrisk
{
    public class PlayerFriskPlugin : RocketPlugin<PlayerFriskConfiguration>
    {
        private const string HarmonyId = "PlayerFrisk.RocketMod";

        public static PlayerFriskPlugin Instance { get; private set; }
        public FriskCoordinator Coordinator { get; private set; }

        private Harmony _harmony;
        private bool _watchdogRunning;

        public override TranslationList DefaultTranslations => new TranslationList
        {
            { "no_target", "<color=#f87171><b>[PlayerFrisk]</b></color> <color=#e2e8f0>Look directly at a player within range to search their inventory.</color>" },
            { "too_far", "<color=#f87171><b>[PlayerFrisk]</b></color> <color=#e2e8f0>The target player is too far away.</color>" },
            { "must_be_cuffed", "<color=#f87171><b>[PlayerFrisk]</b></color> <color=#e2e8f0>Restrain this player before searching.</color>" },
            { "must_raise_hands", "<color=#f87171><b>[PlayerFrisk]</b></color> <color=#e2e8f0>Wait until this player raises their hands.</color>" },
            { "must_cuff_or_surrender", "<color=#f87171><b>[PlayerFrisk]</b></color> <color=#e2e8f0>Search requires restraints or a surrender.</color>" },
            { "cooldown", "<color=#facc15><b>[PlayerFrisk]</b></color> <color=#e2e8f0>Next search available in</color> <color=#38bdf8><b>{0}</b></color><color=#e2e8f0>s.</color>" },
            { "already_inspecting", "<color=#facc15><b>[PlayerFrisk]</b></color> <color=#e2e8f0>You already have a search open.</color>" },
            { "target_occupied", "<color=#facc15><b>[PlayerFrisk]</b></color> <color=#e2e8f0>Someone else is already searching them.</color>" },
            { "no_space", "<color=#facc15><b>[PlayerFrisk]</b></color> <color=#e2e8f0>The target player's inventory does not have enough space.</color>" },
            { "opened_viewer", "<color=#4ade80><b>[PlayerFrisk]</b></color> <color=#e2e8f0>Search started on</color> <color=#38bdf8><b>{0}</b></color><color=#e2e8f0>.</color>" },
            { "opened_target", "<color=#facc15><b>[PlayerFrisk]</b></color> <color=#38bdf8><b>{0}</b></color> <color=#e2e8f0>started searching you.</color>" },
            { "closed", "<color=#94a3b8><b>[PlayerFrisk]</b></color> <color=#e2e8f0>Search ended.</color>" },
            { "take_not_allowed", "<color=#f87171><b>[PlayerFrisk]</b></color> <color=#e2e8f0>Taking items is disabled for this search.</color>" },
            { "put_not_allowed", "<color=#f87171><b>[PlayerFrisk]</b></color> <color=#e2e8f0>Placing items requires permission or an accepted frisk request.</color>" },
            { "request_sent", "<color=#38bdf8><b>[PlayerFrisk]</b></color> <color=#e2e8f0>Consent search request sent to</color> <color=#facc15><b>{0}</b></color><color=#e2e8f0>.</color>" },
            { "request_already_pending", "<color=#facc15><b>[PlayerFrisk]</b></color> <color=#e2e8f0>A consent search request is already pending for</color> <color=#facc15><b>{0}</b></color><color=#e2e8f0>.</color>" },
            { "request_received", "<color=#38bdf8><b>[PlayerFrisk]</b></color> <color=#facc15><b>{0}</b></color> <color=#e2e8f0>wants to search your inventory. If you accept, they can take or place items and</color> <color=#4ade80><b>police will not be alerted</b></color><color=#e2e8f0>. Type</color> <color=#4ade80>/friskaccept</color> <color=#e2e8f0>or</color> <color=#f87171>/friskdeny</color><color=#e2e8f0>.</color>" },
            { "request_none", "<color=#facc15><b>[PlayerFrisk]</b></color> <color=#e2e8f0>You have no active search request.</color>" },
            { "request_too_far", "<color=#f87171><b>[PlayerFrisk]</b></color> <color=#e2e8f0>Move closer to accept or send a search request.</color>" },
            { "request_accepted_target", "<color=#4ade80><b>[PlayerFrisk]</b></color> <color=#e2e8f0>You accepted</color> <color=#38bdf8><b>{0}</b></color><color=#e2e8f0>'s consent search (police not alerted).</color>" },
            { "request_denied_target", "<color=#94a3b8><b>[PlayerFrisk]</b></color> <color=#e2e8f0>You declined the search request.</color>" },
            { "request_denied_requester", "<color=#f87171><b>[PlayerFrisk]</b></color> <color=#facc15><b>{0}</b></color> <color=#e2e8f0>declined your search request.</color>" },
            { "police_alert_location", "<color=#ef4444><b>[Police Alert]</b></color> <color=#38bdf8><b>{0}</b></color> <color=#e2e8f0>is robbing</color> <color=#facc15><b>{1}</b></color> <color=#94a3b8>near</color> <color=#4ade80><b>{2}</b></color><color=#94a3b8>.</color>" },
            { "police_alert_plain", "<color=#ef4444><b>[Police Alert]</b></color> <color=#38bdf8><b>{0}</b></color> <color=#e2e8f0>is robbing</color> <color=#facc15><b>{1}</b></color><color=#94a3b8>.</color>" },
            { "staff_notify_location", "<color=#f59e0b><b>[Staff Alert]</b></color> <color=#38bdf8><b>{0}</b></color> <color=#e2e8f0>is searching</color> <color=#facc15><b>{1}</b></color> <color=#94a3b8>near</color> <color=#4ade80><b>{2}</b></color><color=#94a3b8>.</color>" },
            { "staff_notify_plain", "<color=#f59e0b><b>[Staff Alert]</b></color> <color=#38bdf8><b>{0}</b></color> <color=#e2e8f0>is searching</color> <color=#facc15><b>{1}</b></color><color=#94a3b8>.</color>" },
            { "admin_usage", "<color=#a855f7><b>[PlayerFrisk Admin]</b></color> <color=#e2e8f0>Usage:</color> <color=#38bdf8>/friskadmin &lt;player&gt;</color>" },
            { "player_not_found", "<color=#f87171><b>[PlayerFrisk]</b></color> <color=#e2e8f0>Player</color> <color=#facc15><b>{0}</b></color> <color=#e2e8f0>was not found.</color>" },
            { "cannot_inspect_self", "<color=#facc15><b>[PlayerFrisk Admin]</b></color> <color=#e2e8f0>You cannot inspect yourself.</color>" },
            { "opened_admin", "<color=#a855f7><b>[PlayerFrisk Admin]</b></color> <color=#e2e8f0>Silently inspecting</color> <color=#38bdf8><b>{0}</b></color><color=#e2e8f0>'s inventory.</color>" }
        };

        protected override void Load()
        {
            Instance = this;
            Coordinator = new FriskCoordinator(this);

            _harmony = new Harmony(HarmonyId);
            _harmony.PatchAll(typeof(FriskStoragePatches).Assembly);
            FriskStoragePatches.Attach();

            U.Events.OnPlayerDisconnected += OnPlayerDisconnected;
            UnturnedPlayerEvents.OnPlayerDeath += OnPlayerDeath;
            PlayerAnimator.OnGestureChanged_Global += OnPlayerGestureChanged;

            if (!Configuration.Instance.SilentMode)
            {
                Logger.Log($"[PlayerFrisk] v{Assembly.GetName().Version} loaded.", ConsoleColor.Green);
            }
        }

        protected override void Unload()
        {
            CancelInvoke(nameof(WatchdogTick));
            _watchdogRunning = false;

            U.Events.OnPlayerDisconnected -= OnPlayerDisconnected;
            UnturnedPlayerEvents.OnPlayerDeath -= OnPlayerDeath;
            PlayerAnimator.OnGestureChanged_Global -= OnPlayerGestureChanged;

            FriskStoragePatches.Detach();
            Coordinator?.Shutdown();
            Coordinator = null;

            _harmony?.UnpatchAll(HarmonyId);
            _harmony = null;

            Instance = null;

            if (!Configuration.Instance.SilentMode)
            {
                Logger.Log("[PlayerFrisk] Unloaded.", ConsoleColor.Yellow);
            }
        }

        internal void EnsureWatchdogState()
        {
            bool shouldRun = Coordinator != null && Coordinator.HasActiveSessions;
            if (shouldRun && !_watchdogRunning)
            {
                _watchdogRunning = true;
                InvokeRepeating(nameof(WatchdogTick), 0.3f, 0.3f);
            }
            else if (!shouldRun && _watchdogRunning)
            {
                _watchdogRunning = false;
                CancelInvoke(nameof(WatchdogTick));
            }
        }

        private void WatchdogTick()
        {
            Coordinator?.ValidateActiveSessions();
        }

        private void OnPlayerDisconnected(UnturnedPlayer player)
        {
            if (player != null)
            {
                Coordinator?.HandlePlayerDisconnected(player.CSteamID.m_SteamID);
            }
        }

        private void OnPlayerDeath(UnturnedPlayer player, EDeathCause cause, ELimb limb, CSteamID murderer)
        {
            if (player != null)
            {
                Coordinator?.HandlePlayerDied(player.CSteamID.m_SteamID);
            }
        }

        private void OnPlayerGestureChanged(PlayerAnimator animator, EPlayerGesture gesture)
        {
            if (gesture != EPlayerGesture.SURRENDER_START || !Configuration.Instance.CrouchSurrenderShortcut)
            {
                return;
            }

            Player rawPlayer = animator?.player;
            if (rawPlayer?.stance == null || rawPlayer.stance.stance != EPlayerStance.CROUCH)
            {
                return;
            }

            UnturnedPlayer viewer = UnturnedPlayer.FromPlayer(rawPlayer);
            if (viewer != null)
            {
                Coordinator?.TryGestureFrisk(viewer);
            }
        }
    }
}
