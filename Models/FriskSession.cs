using System;
using System.Collections.Generic;
using SDG.Unturned;

namespace PlayerFrisk.Models
{
    public sealed class OriginSlot
    {
        public byte Page { get; set; }
        public ItemJar TargetJar { get; set; }
    }

    public sealed class FriskRequest
    {
        public ulong RequesterId { get; set; }
        public ulong TargetId { get; set; }
        public DateTime CreatedUtc { get; set; }
    }

    public sealed class FriskSession
    {
        public ulong ViewerId { get; set; }
        public ulong TargetId { get; set; }
        public Player Viewer { get; set; }
        public Player Target { get; set; }
        public Items VirtualStorage { get; set; }
        public bool CanTake { get; set; }
        public bool CanPut { get; set; }
        public bool IsConsent { get; set; }
        public bool IsAdminSilent { get; set; }
        public bool CanBypassFilter { get; set; }
        public bool IsUpdating { get; set; }
        public bool RefreshQueued { get; set; }
        public DateTime NextBlockNoticeUtc { get; set; }
        public Dictionary<ItemJar, OriginSlot> JarMap { get; } = new Dictionary<ItemJar, OriginSlot>();
        public InventoryAdded OnTargetAdded { get; set; }
        public InventoryRemoved OnTargetRemoved { get; set; }
        public InventoryUpdated OnTargetUpdated { get; set; }
        public InventoryResized OnTargetResized { get; set; }
    }
}
