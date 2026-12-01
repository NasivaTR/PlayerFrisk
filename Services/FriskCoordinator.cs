using System;
using System.Collections;
using System.Collections.Generic;
using PlayerFrisk.Models;
using PlayerFrisk.Patches;
using Rocket.API;
using Rocket.Unturned.Player;
using SDG.Unturned;
using Steamworks;
using UnityEngine;
using Logger = Rocket.Core.Logging.Logger;

namespace PlayerFrisk.Services
{
    public sealed class FriskCoordinator
    {
        private static readonly int LineOfSightMask =
            RayMasks.PLAYER | RayMasks.STRUCTURE | RayMasks.BARRICADE | RayMasks.LARGE |
            RayMasks.MEDIUM | RayMasks.GROUND | RayMasks.ENVIRONMENT | RayMasks.VEHICLE;

        private static readonly Dictionary<string, byte> PageMap = new Dictionary<string, byte>(StringComparer.OrdinalIgnoreCase)
        {
            ["PRIMARY"] = 0,
            ["SECONDARY"] = 1,
            ["SLOTS"] = PlayerInventory.SLOTS,
            ["BACKPACK"] = PlayerInventory.BACKPACK,
            ["VEST"] = PlayerInventory.VEST,
            ["SHIRT"] = PlayerInventory.SHIRT,
            ["PANTS"] = PlayerInventory.PANTS
        };

        private static readonly byte[] DefaultPageOrder = { 0, 1, 2, 5, 6, 4, 3 };
        private static readonly RaycastHit[] RaycastBuffer = new RaycastHit[32];
        private static readonly IComparer<RaycastHit> RaycastHitComparer = Comparer<RaycastHit>.Create((a, b) => a.distance.CompareTo(b.distance));

        private const string CheckPermission = "playerfrisk.check";
        private const string AdminPermission = "playerfrisk.admin";
        private const double RequestTimeoutSeconds = 30.0;

        private readonly PlayerFriskPlugin _plugin;
        private readonly DiscordWebhookLogger _webhookLogger = new DiscordWebhookLogger();
        private readonly Dictionary<ulong, FriskSession> _sessionsByViewer = new Dictionary<ulong, FriskSession>();
        private readonly Dictionary<ulong, ulong> _viewerByTarget = new Dictionary<ulong, ulong>();
        private readonly Dictionary<ulong, DateTime> _lastCheckByViewer = new Dictionary<ulong, DateTime>();
        private readonly Dictionary<ulong, FriskRequest> _pendingRequestsByTarget = new Dictionary<ulong, FriskRequest>();
        private readonly List<FriskSession> _sessionScratch = new List<FriskSession>();
        private readonly List<ulong> _requestScratch = new List<ulong>();
        private readonly List<byte> _resolvedPages = new List<byte>();
        private readonly HashSet<EItemType> _resolvedFilterTypes = new HashSet<EItemType>();

        public FriskCoordinator(PlayerFriskPlugin plugin)
        {
            _plugin = plugin;

            FriskStoragePatches.SessionLookup = viewerId =>
                _sessionsByViewer.TryGetValue(viewerId, out FriskSession session) ? session : null;
            FriskStoragePatches.PrepareTakeItem = PrepareTakeItem;
            FriskStoragePatches.CommitTakeItem = CommitTakeItem;
            FriskStoragePatches.TryPutItem = TryPutItem;
            FriskStoragePatches.NotifyStorageClosed = viewerId => CloseSession(viewerId, notifyViewer: true, alreadyClosedByClient: true);
            FriskStoragePatches.NotifyActionBlocked = NotifyActionBlocked;
        }

        internal static UnturnedPlayer FindOnlinePlayer(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return null;
            }

            return ulong.TryParse(query, out ulong steamId)
                ? UnturnedPlayer.FromCSteamID(new CSteamID(steamId))
                : UnturnedPlayer.FromName(query);
        }

        public bool HasActiveSessions => _sessionsByViewer.Count > 0;

        public void TryGestureFrisk(UnturnedPlayer viewer)
        {
            if (viewer == null || (!HasPermission(viewer, CheckPermission) && !HasPermission(viewer, AdminPermission)))
            {
                return;
            }

            TryFriskLookTarget(viewer, suppressNoTargetMessage: true);
        }

        public void TryFriskLookTarget(UnturnedPlayer viewer, bool suppressNoTargetMessage = false)
        {
            PlayerFriskConfiguration cfg = _plugin.Configuration.Instance;
            Player viewerPlayer = viewer?.Player;
            if (viewerPlayer == null || viewerPlayer.life.isDead)
            {
                return;
            }

            ulong viewerId = viewer.CSteamID.m_SteamID;
            if (_sessionsByViewer.ContainsKey(viewerId))
            {
                SendRichMessage(viewerPlayer, _plugin.Translate("already_inspecting"), Color.yellow, cfg.ChatIcon, viewerPlayer.channel?.owner);
                return;
            }

            if (cfg.SearchDelaySeconds > 0 && _lastCheckByViewer.TryGetValue(viewerId, out DateTime lastUse))
            {
                double elapsed = (DateTime.UtcNow - lastUse).TotalSeconds;
                if (elapsed < cfg.SearchDelaySeconds)
                {
                    int remaining = (int)Math.Ceiling(cfg.SearchDelaySeconds - elapsed);
                    SendRichMessage(viewerPlayer, _plugin.Translate("cooldown", remaining), Color.yellow, cfg.ChatIcon, viewerPlayer.channel?.owner);
                    return;
                }
            }

            Player targetPlayer = RaycastLookTarget(viewerPlayer, cfg.ReachMeters, out bool foundOutOfRange);
            if (targetPlayer == null || targetPlayer.life.isDead)
            {
                if (!foundOutOfRange && suppressNoTargetMessage)
                {
                    return;
                }

                string key = foundOutOfRange ? "too_far" : "no_target";
                SendRichMessage(viewerPlayer, _plugin.Translate(key), Color.red, cfg.ChatIcon, viewerPlayer.channel?.owner);
                return;
            }

            if (!ValidateTargetPosture(targetPlayer, cfg, out string errorKey))
            {
                SendRichMessage(viewerPlayer, _plugin.Translate(errorKey), Color.red, cfg.ChatIcon, targetPlayer.channel?.owner);
                return;
            }

            UnturnedPlayer target = UnturnedPlayer.FromPlayer(targetPlayer);
            if (target == null)
            {
                return;
            }

            OpenFriskSession(viewer, target, silentAdmin: false, isConsent: false, cfg);
        }

        public void SendFriskRequest(UnturnedPlayer viewer, UnturnedPlayer target)
        {
            PlayerFriskConfiguration cfg = _plugin.Configuration.Instance;
            Player viewerPlayer = viewer?.Player;
            Player targetPlayer = target?.Player;
            if (viewerPlayer == null || viewerPlayer.life.isDead || targetPlayer == null || targetPlayer.life.isDead)
            {
                return;
            }

            if (viewer.CSteamID == target.CSteamID)
            {
                SendRichMessage(viewerPlayer, _plugin.Translate("cannot_inspect_self"), Color.yellow, cfg.ChatIcon, viewerPlayer.channel?.owner);
                return;
            }

            ulong viewerId = viewer.CSteamID.m_SteamID;
            ulong targetId = target.CSteamID.m_SteamID;
            if (_sessionsByViewer.ContainsKey(viewerId))
            {
                SendRichMessage(viewerPlayer, _plugin.Translate("already_inspecting"), Color.yellow, cfg.ChatIcon, viewerPlayer.channel?.owner);
                return;
            }

            if (_viewerByTarget.ContainsKey(targetId))
            {
                SendRichMessage(viewerPlayer, _plugin.Translate("target_occupied"), Color.yellow, cfg.ChatIcon, targetPlayer.channel?.owner);
                return;
            }

            if (cfg.SearchDelaySeconds > 0 && _lastCheckByViewer.TryGetValue(viewerId, out DateTime lastUse))
            {
                double elapsed = (DateTime.UtcNow - lastUse).TotalSeconds;
                if (elapsed < cfg.SearchDelaySeconds)
                {
                    int remaining = (int)Math.Ceiling(cfg.SearchDelaySeconds - elapsed);
                    SendRichMessage(viewerPlayer, _plugin.Translate("cooldown", remaining), Color.yellow, cfg.ChatIcon, viewerPlayer.channel?.owner);
                    return;
                }
            }

            float maxDistSq = cfg.ReachMeters * cfg.ReachMeters;
            if ((viewerPlayer.transform.position - targetPlayer.transform.position).sqrMagnitude > maxDistSq)
            {
                SendRichMessage(viewerPlayer, _plugin.Translate("request_too_far"), Color.red, cfg.ChatIcon, viewerPlayer.channel?.owner);
                return;
            }

            string safeTarget = SanitizeRichText(target.CharacterName);
            if (_pendingRequestsByTarget.TryGetValue(targetId, out FriskRequest existing) &&
                existing.RequesterId == viewerId &&
                (DateTime.UtcNow - existing.CreatedUtc).TotalSeconds < RequestTimeoutSeconds)
            {
                SendRichMessage(viewerPlayer, _plugin.Translate("request_already_pending", safeTarget), Color.yellow, cfg.ChatIcon, targetPlayer.channel?.owner);
                return;
            }

            _pendingRequestsByTarget[targetId] = new FriskRequest
            {
                RequesterId = viewerId,
                TargetId = targetId,
                CreatedUtc = DateTime.UtcNow
            };

            string safeViewer = SanitizeRichText(viewer.CharacterName);
            SendRichMessage(viewerPlayer, _plugin.Translate("request_sent", safeTarget), Color.cyan, cfg.ChatIcon, targetPlayer.channel?.owner);
            SendRichMessage(targetPlayer, _plugin.Translate("request_received", safeViewer), Color.cyan, cfg.ChatIcon, viewerPlayer.channel?.owner);
        }

        public void AcceptFriskRequest(UnturnedPlayer target)
        {
            PlayerFriskConfiguration cfg = _plugin.Configuration.Instance;
            Player targetPlayer = target?.Player;
            if (targetPlayer == null || targetPlayer.life.isDead)
            {
                return;
            }

            ulong targetId = target.CSteamID.m_SteamID;
            if (!_pendingRequestsByTarget.TryGetValue(targetId, out FriskRequest request))
            {
                SendRichMessage(targetPlayer, _plugin.Translate("request_none"), Color.yellow, cfg.ChatIcon, targetPlayer.channel?.owner);
                return;
            }

            _pendingRequestsByTarget.Remove(targetId);
            if ((DateTime.UtcNow - request.CreatedUtc).TotalSeconds > RequestTimeoutSeconds)
            {
                SendRichMessage(targetPlayer, _plugin.Translate("request_none"), Color.yellow, cfg.ChatIcon, targetPlayer.channel?.owner);
                return;
            }

            UnturnedPlayer viewer = UnturnedPlayer.FromCSteamID(new CSteamID(request.RequesterId));
            Player viewerPlayer = viewer?.Player;
            if (viewerPlayer == null || viewerPlayer.life.isDead || viewerPlayer.animator.gesture == EPlayerGesture.ARREST_START)
            {
                SendRichMessage(targetPlayer, _plugin.Translate("request_none"), Color.yellow, cfg.ChatIcon, targetPlayer.channel?.owner);
                return;
            }

            if (_sessionsByViewer.ContainsKey(request.RequesterId) || _viewerByTarget.ContainsKey(targetId))
            {
                SendRichMessage(targetPlayer, _plugin.Translate("target_occupied"), Color.yellow, cfg.ChatIcon, viewerPlayer.channel?.owner);
                return;
            }

            float maxDistSq = cfg.ReachMeters * cfg.ReachMeters;
            if ((viewerPlayer.transform.position - targetPlayer.transform.position).sqrMagnitude > maxDistSq)
            {
                SendRichMessage(targetPlayer, _plugin.Translate("request_too_far"), Color.red, cfg.ChatIcon, targetPlayer.channel?.owner);
                return;
            }

            OpenFriskSession(viewer, target, silentAdmin: false, isConsent: true, cfg);
        }

        public void DenyFriskRequest(UnturnedPlayer target)
        {
            PlayerFriskConfiguration cfg = _plugin.Configuration.Instance;
            Player targetPlayer = target?.Player;
            if (targetPlayer == null)
            {
                return;
            }

            ulong targetId = target.CSteamID.m_SteamID;
            if (!_pendingRequestsByTarget.TryGetValue(targetId, out FriskRequest request))
            {
                SendRichMessage(targetPlayer, _plugin.Translate("request_none"), Color.yellow, cfg.ChatIcon, targetPlayer.channel?.owner);
                return;
            }

            _pendingRequestsByTarget.Remove(targetId);
            if ((DateTime.UtcNow - request.CreatedUtc).TotalSeconds > RequestTimeoutSeconds)
            {
                SendRichMessage(targetPlayer, _plugin.Translate("request_none"), Color.yellow, cfg.ChatIcon, targetPlayer.channel?.owner);
                return;
            }

            SendRichMessage(targetPlayer, _plugin.Translate("request_denied_target"), Color.gray, cfg.ChatIcon, targetPlayer.channel?.owner);

            UnturnedPlayer requester = UnturnedPlayer.FromCSteamID(new CSteamID(request.RequesterId));
            if (requester?.Player != null)
            {
                string safeTarget = SanitizeRichText(target.CharacterName);
                SendRichMessage(requester.Player, _plugin.Translate("request_denied_requester", safeTarget), Color.red, cfg.ChatIcon, targetPlayer.channel?.owner);
            }
        }

        public void TryFriskSpecific(UnturnedPlayer viewer, UnturnedPlayer target, bool silentAdmin)
        {
            PlayerFriskConfiguration cfg = _plugin.Configuration.Instance;
            if (viewer?.Player == null || viewer.Player.life.isDead || target?.Player == null || target.Player.life.isDead)
            {
                return;
            }

            if (viewer.CSteamID == target.CSteamID)
            {
                SendRichMessage(viewer.Player, _plugin.Translate("cannot_inspect_self"), Color.yellow, cfg.ChatIcon, viewer.Player.channel?.owner);
                return;
            }

            ulong viewerId = viewer.CSteamID.m_SteamID;
            if (_sessionsByViewer.ContainsKey(viewerId))
            {
                CloseSession(viewerId, notifyViewer: false, alreadyClosedByClient: false);
            }

            OpenFriskSession(viewer, target, silentAdmin, isConsent: false, cfg);
        }

        private void OpenFriskSession(UnturnedPlayer viewer, UnturnedPlayer target, bool silentAdmin, bool isConsent, PlayerFriskConfiguration cfg)
        {
            ulong viewerId = viewer.CSteamID.m_SteamID;
            ulong targetId = target.CSteamID.m_SteamID;
            if (viewerId == targetId)
            {
                return;
            }

            if (_viewerByTarget.ContainsKey(targetId))
            {
                SendRichMessage(viewer.Player, _plugin.Translate("target_occupied"), Color.yellow, cfg.ChatIcon, target.Player.channel?.owner);
                return;
            }

            bool isAdmin = silentAdmin || HasPermission(viewer, AdminPermission);
            bool hasItemAccess = isAdmin || HasPermission(viewer, cfg.ItemAccessPermission);
            bool canTake = isConsent || hasItemAccess || cfg.AllowTakeItems;
            bool canPut = isConsent || hasItemAccess || cfg.AllowPutItems;
            bool canBypassFilter = isAdmin || HasPermission(viewer, cfg.HiddenItemsPermission);

            byte width = ClampByte(cfg.PanelColumns, 1, 20);
            byte height = ClampByte(cfg.PanelRows, 1, 100);

            var virtualItems = new Items(PlayerInventory.STORAGE);
            virtualItems.resize(width, height);

            var session = new FriskSession
            {
                ViewerId = viewerId,
                TargetId = targetId,
                Viewer = viewer.Player,
                Target = target.Player,
                VirtualStorage = virtualItems,
                CanTake = canTake,
                CanPut = canPut,
                IsConsent = isConsent,
                IsAdminSilent = silentAdmin,
                CanBypassFilter = canBypassFilter
            };

            _sessionsByViewer[viewerId] = session;
            _viewerByTarget[targetId] = viewerId;

            PopulateVirtualStorage(session, cfg);
            HookTargetInventory(session, hook: true);

            session.IsUpdating = true;
            try
            {
                viewer.Player.inventory.closeStorageAndNotifyClient();
                viewer.Player.inventory.isStoring = true;
                viewer.Player.inventory.isStorageTrunk = false;
                viewer.Player.inventory.storage = null;
                viewer.Player.inventory.updateItems(PlayerInventory.STORAGE, virtualItems);
                viewer.Player.inventory.sendStorage();
            }
            finally
            {
                session.IsUpdating = false;
            }

            if (!silentAdmin)
            {
                _lastCheckByViewer[viewerId] = DateTime.UtcNow;
            }

            _plugin.EnsureWatchdogState();

            if (cfg.WriteSearchLogs)
            {
                string mode = silentAdmin ? "Admin" : (isConsent ? "Consent" : "Frisk");
                Logger.Log($"[PlayerFrisk] Search started: {viewer.CharacterName} ({viewerId}) -> {target.CharacterName} ({targetId}) [Mode={mode}, CanTake={canTake}, CanPut={canPut}]");

                if (cfg.EnableWebhook && !string.IsNullOrWhiteSpace(cfg.WebhookUrl))
                {
                    string location = cfg.IncludeLocationInAlerts ? FindNearestLocationName(target.Player.transform.position) : null;
                    _webhookLogger.Enqueue(new WebhookLogEntry
                    {
                        WebhookUrl = cfg.WebhookUrl,
                        SilentMode = cfg.SilentMode,
                        Title = "PlayerFrisk — Search Started",
                        Color = 3849208,
                        ActorLabel = "Searcher",
                        ActorText = $"{viewer.CharacterName} ({viewerId})",
                        TargetText = $"{target.CharacterName} ({targetId})",
                        Mode = mode,
                        DetailLabel = string.IsNullOrWhiteSpace(location) ? "Access" : "Location / Access",
                        DetailText = string.IsNullOrWhiteSpace(location)
                            ? $"Take: {(canTake ? "Yes" : "No")}, Put: {(canPut ? "Yes" : "No")}"
                            : $"{location} (Take: {(canTake ? "Yes" : "No")}, Put: {(canPut ? "Yes" : "No")})",
                        TimestampUtc = DateTime.UtcNow
                    });
                }
            }

            string safeTarget = SanitizeRichText(target.CharacterName);
            string safeViewer = SanitizeRichText(viewer.CharacterName);

            if (silentAdmin)
            {
                SendRichMessage(viewer.Player, _plugin.Translate("opened_admin", safeTarget), Color.cyan, cfg.ChatIcon, target.Player.channel?.owner);
                return;
            }

            SendRichMessage(viewer.Player, _plugin.Translate("opened_viewer", safeTarget), Color.green, cfg.ChatIcon, target.Player.channel?.owner);

            if (isConsent)
            {
                SendRichMessage(target.Player, _plugin.Translate("request_accepted_target", safeViewer), Color.green, cfg.ChatIcon, viewer.Player.channel?.owner);
            }
            else if (cfg.WarnTarget)
            {
                SendRichMessage(target.Player, _plugin.Translate("opened_target", safeViewer), Color.yellow, cfg.ChatIcon, viewer.Player.channel?.owner);
            }

            NotifyAlerts(viewer, safeViewer, target, safeTarget, target.Player.transform.position, isConsent, cfg);
        }

        public void ValidateActiveSessions()
        {
            if (_sessionsByViewer.Count == 0)
            {
                return;
            }

            PlayerFriskConfiguration cfg = _plugin.Configuration.Instance;
            _sessionScratch.Clear();
            foreach (FriskSession s in _sessionsByViewer.Values)
            {
                _sessionScratch.Add(s);
            }

            for (int i = 0; i < _sessionScratch.Count; i++)
            {
                FriskSession session = _sessionScratch[i];
                if (!IsSessionEnvironmentValid(session, cfg))
                {
                    CloseSession(session.ViewerId, notifyViewer: true, alreadyClosedByClient: false);
                }
            }

            _sessionScratch.Clear();
        }

        public void HandlePlayerDisconnected(ulong steamId)
        {
            _pendingRequestsByTarget.Remove(steamId);
            if (_pendingRequestsByTarget.Count > 0)
            {
                _requestScratch.Clear();
                foreach (KeyValuePair<ulong, FriskRequest> kvp in _pendingRequestsByTarget)
                {
                    if (kvp.Value.RequesterId == steamId)
                    {
                        _requestScratch.Add(kvp.Key);
                    }
                }

                for (int i = 0; i < _requestScratch.Count; i++)
                {
                    _pendingRequestsByTarget.Remove(_requestScratch[i]);
                }

                _requestScratch.Clear();
            }

            if (_sessionsByViewer.ContainsKey(steamId))
            {
                CloseSession(steamId, notifyViewer: false, alreadyClosedByClient: false);
            }

            if (_viewerByTarget.TryGetValue(steamId, out ulong viewerId))
            {
                CloseSession(viewerId, notifyViewer: true, alreadyClosedByClient: false);
            }
        }

        public void HandlePlayerDied(ulong steamId)
        {
            HandlePlayerDisconnected(steamId);
        }

        public void Shutdown()
        {
            FriskStoragePatches.Reset();
            _webhookLogger.Shutdown();
            _pendingRequestsByTarget.Clear();
            _sessionScratch.Clear();
            foreach (FriskSession s in _sessionsByViewer.Values)
            {
                _sessionScratch.Add(s);
            }

            for (int i = 0; i < _sessionScratch.Count; i++)
            {
                CloseSession(_sessionScratch[i].ViewerId, notifyViewer: false, alreadyClosedByClient: false);
            }

            _sessionScratch.Clear();
        }

        private void CloseSession(ulong viewerId, bool notifyViewer, bool alreadyClosedByClient)
        {
            if (!_sessionsByViewer.TryGetValue(viewerId, out FriskSession session))
            {
                return;
            }

            _sessionsByViewer.Remove(viewerId);
            _viewerByTarget.Remove(session.TargetId);
            HookTargetInventory(session, hook: false);

            if (session.Viewer != null && session.Viewer.inventory != null)
            {
                session.IsUpdating = true;
                try
                {
                    session.VirtualStorage.clear();
                    if (!alreadyClosedByClient)
                    {
                        session.Viewer.inventory.closeStorageAndNotifyClient();
                    }
                }
                catch
                {
                    // Ignore cleanup errors if player already disconnected
                }
                finally
                {
                    session.IsUpdating = false;
                }
            }

            _plugin.EnsureWatchdogState();

            if (notifyViewer && !session.IsAdminSilent)
            {
                UnturnedPlayer viewerPlayer = UnturnedPlayer.FromCSteamID(new CSteamID(viewerId));
                if (viewerPlayer != null)
                {
                    PlayerFriskConfiguration cfg = _plugin.Configuration.Instance;
                    SendRichMessage(viewerPlayer.Player, _plugin.Translate("closed"), Color.yellow, cfg.ChatIcon, viewerPlayer.Player?.channel?.owner);
                }
            }
        }

        private void PopulateVirtualStorage(FriskSession session, PlayerFriskConfiguration cfg)
        {
            // Remove through removeItem so a mounted storage page notifies the client of each removal.
            for (int r = session.VirtualStorage.getItemCount() - 1; r >= 0; r--)
            {
                session.VirtualStorage.removeItem((byte)r);
            }
            session.JarMap.Clear();

            Items[] targetPages = session.Target?.inventory?.items;
            if (targetPages == null)
            {
                return;
            }

            List<byte> pages = ParseContainerList(cfg.InventorySections);
            HashSet<EItemType> filterTypes = session.CanBypassFilter ? null : ResolveFilterTypes(cfg.ItemFilterTypes);
            for (int p = 0; p < pages.Count; p++)
            {
                byte page = pages[p];
                if (page >= targetPages.Length)
                {
                    continue;
                }

                Items pageItems = targetPages[page];
                if (pageItems == null)
                {
                    continue;
                }

                for (int i = 0; i < pageItems.getItemCount(); i++)
                {
                    ItemJar srcJar = pageItems.getItem((byte)i);
                    if (srcJar?.item == null || !IsItemVisible(srcJar.item.id, session.CanBypassFilter, cfg, filterTypes))
                    {
                        continue;
                    }

                    var copy = new Item(srcJar.item.id, srcJar.item.amount, srcJar.item.quality, CloneState(srcJar.item.state));
                    if (!session.VirtualStorage.tryAddItem(copy))
                    {
                        continue;
                    }

                    ItemJar addedJar = FindLastMatchingJar(session.VirtualStorage, copy);
                    if (addedJar != null)
                    {
                        session.JarMap[addedJar] = new OriginSlot { Page = page, TargetJar = srcJar };
                    }
                }
            }
        }

        private PendingTransfer PrepareTakeItem(
            FriskSession session,
            byte x0, byte y0,
            byte page1, byte x1, byte y1, byte rot1)
        {
            PlayerFriskConfiguration cfg = _plugin.Configuration.Instance;
            if (!session.CanTake || session.IsUpdating || !IsSessionEnvironmentValid(session, cfg))
            {
                return null;
            }

            if (page1 >= PlayerInventory.AREA || session.Viewer.inventory.getItemCount(page1) >= 200)
            {
                return null;
            }

            if (session.Viewer.equipment != null && session.Viewer.equipment.isBusy)
            {
                return null;
            }

            byte idx = session.VirtualStorage.getIndex(x0, y0);
            if (idx == byte.MaxValue)
            {
                return null;
            }

            ItemJar virtualJar = session.VirtualStorage.getItem(idx);
            if (virtualJar?.item == null || !session.JarMap.TryGetValue(virtualJar, out OriginSlot origin))
            {
                return null;
            }

            if (origin.Page < PlayerInventory.AREA && session.Target.equipment != null &&
                session.Target.equipment.isBusy &&
                session.Target.equipment.checkSelection(origin.Page, origin.TargetJar.x, origin.TargetJar.y))
            {
                return null;
            }

            if (Assets.find(EAssetType.ITEM, virtualJar.item.id) is not ItemAsset asset)
            {
                return null;
            }

            if (page1 < PlayerInventory.SLOTS && !asset.slot.canEquipInPage(page1))
            {
                return null;
            }

            if (!session.Viewer.inventory.checkSpaceDrag(page1, byte.MaxValue, byte.MaxValue, 0, x1, y1, rot1, asset.size_x, asset.size_y, false))
            {
                return null;
            }

            Items[] targetPages = session.Target.inventory.items;
            if (targetPages == null || origin.Page >= targetPages.Length)
            {
                return null;
            }

            Items targetItems = targetPages[origin.Page];
            if (targetItems == null)
            {
                return null;
            }

            byte targetIdx = targetItems.getIndex(origin.TargetJar.x, origin.TargetJar.y);
            if (targetIdx == byte.MaxValue)
            {
                return null;
            }

            ItemJar liveTargetJar = targetItems.getItem(targetIdx);
            if (liveTargetJar == null || liveTargetJar != origin.TargetJar ||
                liveTargetJar.item.id != virtualJar.item.id ||
                liveTargetJar.item.amount != virtualJar.item.amount ||
                liveTargetJar.item.quality != virtualJar.item.quality ||
                !ByteArraysEqual(liveTargetJar.item.state, virtualJar.item.state))
            {
                RefreshSessionStorage(session);
                return null;
            }

            return new PendingTransfer
            {
                Session = session,
                SourceX = x0,
                SourceY = y0,
                Origin = origin,
                ItemId = virtualJar.item.id,
                Amount = virtualJar.item.amount,
                ItemName = asset.itemName
            };
        }

        private void CommitTakeItem(PendingTransfer transfer)
        {
            FriskSession session = transfer.Session;
            Player target = session.Target;
            if (target == null || target.inventory == null)
            {
                return;
            }

            Items targetItems = target.inventory.items[transfer.Origin.Page];
            if (targetItems == null)
            {
                return;
            }

            byte targetIdx = targetItems.getIndex(transfer.Origin.TargetJar.x, transfer.Origin.TargetJar.y);
            if (targetIdx == byte.MaxValue || targetItems.getItem(targetIdx) != transfer.Origin.TargetJar)
            {
                return;
            }

            session.IsUpdating = true;
            try
            {
                RemoveInventoryItemSafely(target, transfer.Origin.Page, targetIdx, transfer.Origin.TargetJar.x, transfer.Origin.TargetJar.y);
            }
            finally
            {
                session.IsUpdating = false;
            }

            RefreshSessionStorage(session);

            PlayerFriskConfiguration cfg = _plugin.Configuration.Instance;
            if (cfg.LogTakenItems)
            {
                LogItemTransfer(session, isTake: true, transfer.ItemId, transfer.Amount, transfer.ItemName);
            }
        }

        private bool TryPutItem(FriskSession session, byte sourcePage, byte sourceX, byte sourceY)
        {
            PlayerFriskConfiguration cfg = _plugin.Configuration.Instance;
            if (!session.CanPut || session.IsUpdating || session.ViewerId == session.TargetId || !IsSessionEnvironmentValid(session, cfg))
            {
                return false;
            }

            if (sourcePage >= PlayerInventory.STORAGE || session.Viewer.inventory.items == null)
            {
                return false;
            }

            if (session.Viewer.equipment != null && session.Viewer.equipment.isBusy)
            {
                return false;
            }

            Items viewerItems = session.Viewer.inventory.items[sourcePage];
            byte viewerIdx = viewerItems != null ? viewerItems.getIndex(sourceX, sourceY) : byte.MaxValue;
            if (viewerIdx == byte.MaxValue)
            {
                return false;
            }

            ItemJar viewerJar = viewerItems.getItem(viewerIdx);
            if (viewerJar?.item == null || Assets.find(EAssetType.ITEM, viewerJar.item.id) is not ItemAsset asset)
            {
                return false;
            }

            if (!TryFindTargetDepositSlot(session.Target.inventory, asset, out byte destPage, out byte destX, out byte destY, out byte destRot))
            {
                NotifyViewerNoSpace(session);
                return false;
            }

            ushort itemId = viewerJar.item.id;
            byte amount = viewerJar.item.amount;
            byte quality = viewerJar.item.quality;
            byte[] clonedState = CloneState(viewerJar.item.state);
            byte origX = viewerJar.x;
            byte origY = viewerJar.y;
            byte origRot = viewerJar.rot;

            session.IsUpdating = true;
            try
            {
                byte countBefore = viewerItems.getItemCount();
                RemoveInventoryItemSafely(session.Viewer, sourcePage, viewerIdx, origX, origY);

                // Abort before adding to target if removal did not decrement viewer's item count
                if (viewerItems.getItemCount() >= countBefore)
                {
                    return false;
                }

                var targetItem = new Item(itemId, amount, quality, clonedState);
                if (!session.Target.inventory.tryAddItem(targetItem, destX, destY, destPage, destRot))
                {
                    var restoreItem = new Item(itemId, amount, quality, CloneState(clonedState));
                    if (!session.Viewer.inventory.tryAddItem(restoreItem, origX, origY, sourcePage, origRot))
                    {
                        session.Viewer.inventory.forceAddItem(restoreItem, auto: false);
                    }
                    if (sourcePage < PlayerInventory.SLOTS && session.Viewer.equipment != null)
                    {
                        session.Viewer.equipment.sendSlot(sourcePage);
                    }
                    return false;
                }
            }
            finally
            {
                session.IsUpdating = false;
            }

            RefreshSessionStorage(session);

            if (cfg.LogPlacedItems)
            {
                LogItemTransfer(session, isTake: false, itemId, amount, asset.itemName);
            }

            return true;
        }

        private static bool IsSessionEnvironmentValid(FriskSession session, PlayerFriskConfiguration cfg)
        {
            if (session.Viewer == null || session.Target == null ||
                session.Viewer.inventory == null || session.Target.inventory == null ||
                session.Viewer.life.isDead || session.Target.life.isDead ||
                session.Viewer.animator.gesture == EPlayerGesture.ARREST_START)
            {
                return false;
            }

            if (session.IsAdminSilent)
            {
                return true;
            }

            float maxRange = cfg.ReachMeters + 0.75f;
            float distSq = (session.Viewer.transform.position - session.Target.transform.position).sqrMagnitude;
            if (distSq > maxRange * maxRange)
            {
                return false;
            }

            return session.IsConsent || ValidateTargetPosture(session.Target, cfg, out _);
        }

        private static void RemoveInventoryItemSafely(Player owner, byte page, byte index, byte x, byte y)
        {
            if (page < PlayerInventory.SLOTS && owner.equipment != null)
            {
                if (owner.equipment.checkSelection(page, x, y))
                {
                    owner.equipment.dequip();
                }
                owner.inventory.removeItem(page, index);
                owner.equipment.sendSlot(page);
            }
            else
            {
                owner.inventory.removeItem(page, index);
            }
        }

        private static bool ByteArraysEqual(byte[] a, byte[] b)
        {
            int lenA = a?.Length ?? 0;
            int lenB = b?.Length ?? 0;
            if (lenA != lenB)
            {
                return false;
            }

            for (int i = 0; i < lenA; i++)
            {
                if (a[i] != b[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static bool TryFindTargetDepositSlot(
            PlayerInventory targetInventory,
            ItemAsset asset,
            out byte destPage,
            out byte destX,
            out byte destY,
            out byte destRot)
        {
            destPage = 0;
            destX = 0;
            destY = 0;
            destRot = 0;

            if (targetInventory?.items == null)
            {
                return false;
            }

            for (byte page = PlayerInventory.SLOTS; page < PlayerInventory.STORAGE; page++)
            {
                Items container = targetInventory.items[page];
                if (container == null || container.width == 0 || container.height == 0 || container.getItemCount() >= 200)
                {
                    continue;
                }

                if (container.tryFindSpace(asset.size_x, asset.size_y, out destX, out destY, out destRot))
                {
                    destPage = page;
                    return true;
                }
            }

            return false;
        }

        private void NotifyViewerNoSpace(FriskSession session)
        {
            UnturnedPlayer viewerPlayer = UnturnedPlayer.FromCSteamID(new CSteamID(session.ViewerId));
            if (viewerPlayer != null)
            {
                PlayerFriskConfiguration cfg = _plugin.Configuration.Instance;
                SendRichMessage(viewerPlayer.Player, _plugin.Translate("no_space"), Color.yellow, cfg.ChatIcon, viewerPlayer.Player?.channel?.owner);
            }
        }

        private void HookTargetInventory(FriskSession session, bool hook)
        {
            PlayerInventory inv = session.Target?.inventory;
            if (inv == null)
            {
                return;
            }

            if (hook)
            {
                void OnMutated(byte page, byte index, ItemJar jar) => OnTargetInventoryMutated(session.TargetId, page);

                session.OnTargetAdded = OnMutated;
                session.OnTargetRemoved = OnMutated;
                session.OnTargetUpdated = OnMutated;
                session.OnTargetResized = (page, width, height) => OnTargetInventoryMutated(session.TargetId, page);

                inv.onInventoryAdded += session.OnTargetAdded;
                inv.onInventoryRemoved += session.OnTargetRemoved;
                inv.onInventoryUpdated += session.OnTargetUpdated;
                inv.onInventoryResized += session.OnTargetResized;
            }
            else
            {
                if (session.OnTargetAdded != null) inv.onInventoryAdded -= session.OnTargetAdded;
                if (session.OnTargetRemoved != null) inv.onInventoryRemoved -= session.OnTargetRemoved;
                if (session.OnTargetUpdated != null) inv.onInventoryUpdated -= session.OnTargetUpdated;
                if (session.OnTargetResized != null) inv.onInventoryResized -= session.OnTargetResized;

                session.OnTargetAdded = null;
                session.OnTargetRemoved = null;
                session.OnTargetUpdated = null;
                session.OnTargetResized = null;
            }
        }

        private void OnTargetInventoryMutated(ulong targetId, byte page)
        {
            if (page == PlayerInventory.STORAGE || !_viewerByTarget.TryGetValue(targetId, out ulong viewerId))
            {
                return;
            }

            if (!_sessionsByViewer.TryGetValue(viewerId, out FriskSession session) || session.IsUpdating)
            {
                return;
            }

            // Unturned raises inventory events before the change is applied; refresh on the next frame.
            if (session.RefreshQueued)
            {
                return;
            }

            session.RefreshQueued = true;
            _plugin.StartCoroutine(DeferredRefresh(session));
        }

        private IEnumerator DeferredRefresh(FriskSession session)
        {
            yield return null;
            session.RefreshQueued = false;
            RefreshSessionStorage(session);
        }

        private void RefreshSessionStorage(FriskSession session)
        {
            if (session.Viewer?.inventory == null || session.IsUpdating ||
                !_sessionsByViewer.TryGetValue(session.ViewerId, out FriskSession active) || !ReferenceEquals(active, session))
            {
                return;
            }

            session.IsUpdating = true;
            try
            {
                // The storage page is mounted, so item changes are streamed to the client individually.
                PopulateVirtualStorage(session, _plugin.Configuration.Instance);
            }
            finally
            {
                session.IsUpdating = false;
            }
        }

        private enum AlertKind
        {
            None = 0,
            Police = 1,
            Staff = 2
        }

        private void NotifyActionBlocked(FriskSession session, bool isTake)
        {
            DateTime now = DateTime.UtcNow;
            if (now < session.NextBlockNoticeUtc || session.Viewer == null)
            {
                return;
            }

            session.NextBlockNoticeUtc = now.AddSeconds(2);
            PlayerFriskConfiguration cfg = _plugin.Configuration.Instance;
            string key = isTake ? "take_not_allowed" : "put_not_allowed";
            SendRichMessage(session.Viewer, _plugin.Translate(key), Color.red, cfg.ChatIcon, session.Viewer.channel?.owner);
        }

        private void LogItemTransfer(FriskSession session, bool isTake, ushort itemId, byte amount, string itemName)
        {
            PlayerFriskConfiguration cfg = _plugin.Configuration.Instance;
            string mode = session.IsAdminSilent ? "Admin" : (session.IsConsent ? "Consent" : "Frisk");
            string viewerName = session.Viewer?.channel?.owner?.playerID.characterName ?? session.ViewerId.ToString();
            string targetName = session.Target?.channel?.owner?.playerID.characterName ?? session.TargetId.ToString();
            string label = string.IsNullOrWhiteSpace(itemName) ? itemId.ToString() : $"{itemName} ({itemId})";
            string verb = isTake ? "taken" : "placed";
            string prep = isTake ? "from" : "into";
            Logger.Log($"[PlayerFrisk] Item {verb}: {viewerName} ({session.ViewerId}) {(isTake ? "took" : "placed")} {label} x{amount} {prep} {targetName} ({session.TargetId}) [Mode={mode}]");

            if (cfg.EnableWebhook && !string.IsNullOrWhiteSpace(cfg.WebhookUrl))
            {
                _webhookLogger.Enqueue(new WebhookLogEntry
                {
                    WebhookUrl = cfg.WebhookUrl,
                    SilentMode = cfg.SilentMode,
                    Title = isTake ? "PlayerFrisk — Item Taken" : "PlayerFrisk — Item Placed",
                    Color = isTake ? 15749188 : 4906622,
                    ActorLabel = isTake ? "Taken By" : "Placed By",
                    ActorText = $"{viewerName} ({session.ViewerId})",
                    TargetText = $"{targetName} ({session.TargetId})",
                    ItemText = $"{label} x{amount}",
                    Mode = mode,
                    TimestampUtc = DateTime.UtcNow
                });
            }
        }

        private void NotifyAlerts(UnturnedPlayer viewer, string safeViewer, UnturnedPlayer target, string safeTarget, Vector3 position, bool isConsent, PlayerFriskConfiguration cfg)
        {
            bool viewerIsPolice = HasPermission(viewer, cfg.PolicePermission);
            bool policeEnabled = !isConsent && cfg.PoliceAlerts && !string.IsNullOrWhiteSpace(cfg.PolicePermission) && !viewerIsPolice;
            bool staffEnabled = cfg.StaffAlerts && !string.IsNullOrWhiteSpace(cfg.StaffPermission);
            if (!policeEnabled && !staffEnabled)
            {
                return;
            }

            string location = cfg.IncludeLocationInAlerts ? FindNearestLocationName(position) : null;
            string safeLocation = SanitizeRichText(location);
            bool hasLocation = !string.IsNullOrEmpty(safeLocation);

            string policeMessage = null;
            string staffMessage = null;
            if (policeEnabled)
            {
                policeMessage = hasLocation
                    ? _plugin.Translate("police_alert_location", safeViewer, safeTarget, safeLocation)
                    : _plugin.Translate("police_alert_plain", safeViewer, safeTarget);
            }

            if (staffEnabled)
            {
                staffMessage = hasLocation
                    ? _plugin.Translate("staff_notify_location", safeViewer, safeTarget, safeLocation)
                    : _plugin.Translate("staff_notify_plain", safeViewer, safeTarget);
            }

            SteamPlayer targetAvatar = target.Player != null && target.Player.channel != null ? target.Player.channel.owner : null;
            foreach (SteamPlayer client in Provider.clients)
            {
                if (client == null || client.player == null)
                {
                    continue;
                }

                CSteamID clientId = client.playerID.steamID;
                if (clientId == viewer.CSteamID || clientId == target.CSteamID)
                {
                    continue;
                }

                UnturnedPlayer recipient = UnturnedPlayer.FromSteamPlayer(client);
                if (recipient == null)
                {
                    continue;
                }

                AlertKind alertKind = ResolveAlertKind(recipient, cfg, policeEnabled, staffEnabled);
                if (alertKind == AlertKind.Police)
                {
                    SendRichMessage(client.player, policeMessage, Color.red, cfg.PoliceIcon, targetAvatar);
                }
                else if (alertKind == AlertKind.Staff)
                {
                    SendRichMessage(client.player, staffMessage, Color.cyan, cfg.StaffIcon, targetAvatar);
                }
            }
        }

        private static AlertKind ResolveAlertKind(UnturnedPlayer candidate, PlayerFriskConfiguration cfg, bool policeEnabled, bool staffEnabled)
        {
            if (policeEnabled && HasPermission(candidate, cfg.PolicePermission))
            {
                return AlertKind.Police;
            }

            if (staffEnabled && HasPermission(candidate, cfg.StaffPermission))
            {
                return AlertKind.Staff;
            }

            return AlertKind.None;
        }

        internal void SendRichMessage(Player recipient, string message, Color fallbackColor, string iconUrl, SteamPlayer avatarFallback = null)
        {
            if (recipient == null || recipient.channel == null || recipient.channel.owner == null || string.IsNullOrEmpty(message))
            {
                return;
            }

            string resolvedIcon = string.IsNullOrWhiteSpace(iconUrl) ? null : iconUrl.Trim();
            SteamPlayer fromPlayer = resolvedIcon == null ? avatarFallback : null;
            ChatManager.serverSendMessage(message, fallbackColor, fromPlayer, recipient.channel.owner, EChatMode.SAY, resolvedIcon, useRichTextFormatting: true);
        }

        private static byte[] CloneState(byte[] state)
        {
            return state != null && state.Length > 0 ? (byte[])state.Clone() : Array.Empty<byte>();
        }

        internal static string SanitizeRichText(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value.IndexOf('<') < 0 && value.IndexOf('>') < 0
                ? value
                : value.Replace("<", string.Empty).Replace(">", string.Empty);
        }

        private static bool HasPermission(UnturnedPlayer player, string permission)
        {
            return !string.IsNullOrWhiteSpace(permission) && player.HasPermission(permission);
        }

        private static Player RaycastLookTarget(Player viewer, float maxDistance, out bool foundOutOfRange)
        {
            foundOutOfRange = false;
            int hitCount = Physics.RaycastNonAlloc(viewer.look.aim.position, viewer.look.aim.forward, RaycastBuffer, 25f, LineOfSightMask, QueryTriggerInteraction.Ignore);
            if (hitCount <= 0)
            {
                return null;
            }

            if (hitCount > 1)
            {
                Array.Sort(RaycastBuffer, 0, hitCount, RaycastHitComparer);
            }

            float maxDistSq = maxDistance * maxDistance;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = RaycastBuffer[i];
                if (hit.transform == null)
                {
                    continue;
                }

                Player hitPlayer = hit.transform.GetComponent<Player>() ?? hit.transform.GetComponentInParent<Player>();
                if (hitPlayer == viewer)
                {
                    continue;
                }

                if (hitPlayer != null)
                {
                    if ((viewer.transform.position - hitPlayer.transform.position).sqrMagnitude > maxDistSq)
                    {
                        foundOutOfRange = true;
                        return null;
                    }
                    return hitPlayer;
                }

                return null;
            }

            return null;
        }

        private static bool ValidateTargetPosture(Player target, PlayerFriskConfiguration cfg, out string errorKey)
        {
            errorKey = null;
            bool cuffed = target.animator.gesture == EPlayerGesture.ARREST_START;
            bool handsUp = target.animator.gesture == EPlayerGesture.SURRENDER_START;

            if (cfg.CheckCuffs && cfg.CheckSurrender)
            {
                if (!cuffed && !handsUp)
                {
                    errorKey = "must_cuff_or_surrender";
                    return false;
                }
                return true;
            }

            if (cfg.CheckCuffs && !cuffed)
            {
                errorKey = "must_be_cuffed";
                return false;
            }

            if (cfg.CheckSurrender && !handsUp)
            {
                errorKey = "must_raise_hands";
                return false;
            }

            return true;
        }

        private HashSet<EItemType> ResolveFilterTypes(List<string> configured)
        {
            _resolvedFilterTypes.Clear();
            if (configured != null)
            {
                for (int i = 0; i < configured.Count; i++)
                {
                    if (!string.IsNullOrWhiteSpace(configured[i]) &&
                        Enum.TryParse<EItemType>(configured[i].Trim(), ignoreCase: true, out EItemType itemType))
                    {
                        _resolvedFilterTypes.Add(itemType);
                    }
                }
            }

            return _resolvedFilterTypes;
        }

        private static bool IsItemVisible(ushort itemId, bool bypassFilter, PlayerFriskConfiguration cfg, HashSet<EItemType> filterTypes)
        {
            if (bypassFilter || string.IsNullOrWhiteSpace(cfg.ItemFilterMode) ||
                string.Equals(cfg.ItemFilterMode, "None", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            bool idListed = cfg.ItemFilterIds != null && cfg.ItemFilterIds.Contains(itemId);
            bool typeListed = false;

            if (filterTypes != null && filterTypes.Count > 0 &&
                Assets.find(EAssetType.ITEM, itemId) is ItemAsset asset)
            {
                typeListed = filterTypes.Contains(asset.type);
            }

            bool matched = idListed || typeListed;
            if (string.Equals(cfg.ItemFilterMode, "Blacklist", StringComparison.OrdinalIgnoreCase))
            {
                return !matched;
            }

            if (string.Equals(cfg.ItemFilterMode, "Whitelist", StringComparison.OrdinalIgnoreCase))
            {
                return matched;
            }

            return true;
        }

        private List<byte> ParseContainerList(List<string> configured)
        {
            _resolvedPages.Clear();
            if (configured != null)
            {
                for (int i = 0; i < configured.Count; i++)
                {
                    string name = configured[i];
                    if (!string.IsNullOrWhiteSpace(name) &&
                        PageMap.TryGetValue(name.Trim(), out byte pageId) &&
                        !_resolvedPages.Contains(pageId))
                    {
                        _resolvedPages.Add(pageId);
                    }
                }
            }

            if (_resolvedPages.Count == 0)
            {
                _resolvedPages.AddRange(DefaultPageOrder);
            }

            return _resolvedPages;
        }

        private static ItemJar FindLastMatchingJar(Items container, Item item)
        {
            for (int i = container.getItemCount() - 1; i >= 0; i--)
            {
                ItemJar jar = container.getItem((byte)i);
                if (jar != null && jar.item == item)
                {
                    return jar;
                }
            }
            return null;
        }

        private static string FindNearestLocationName(Vector3 position)
        {
            IReadOnlyList<LocationDevkitNode> nodes = LocationDevkitNodeSystem.Get()?.GetAllNodes();
            if (nodes == null || nodes.Count == 0)
            {
                return null;
            }

            string nearest = null;
            float bestDistSq = float.MaxValue;

            for (int i = 0; i < nodes.Count; i++)
            {
                LocationDevkitNode node = nodes[i];
                if (node == null || string.IsNullOrWhiteSpace(node.locationName))
                {
                    continue;
                }

                float dSq = (node.transform.position - position).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    nearest = node.locationName;
                }
            }

            return nearest;
        }

        private static byte ClampByte(byte value, byte min, byte max)
        {
            if (value < min) return min;
            if (value > max) return max;
            return value;
        }
    }
}
