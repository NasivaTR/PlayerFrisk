using System.Collections.Generic;
using System.Xml.Serialization;
using Rocket.API;

namespace PlayerFrisk
{
    public class PlayerFriskConfiguration : IRocketPluginConfiguration
    {
        public bool SilentMode { get; set; } = true;
        public bool WriteSearchLogs { get; set; } = false;
        public bool LogTakenItems { get; set; } = true;
        public bool LogPlacedItems { get; set; } = true;
        public bool EnableWebhook { get; set; } = false;
        public string WebhookUrl { get; set; } = "";

        public bool WarnTarget { get; set; } = true;
        public bool PoliceAlerts { get; set; } = true;
        public bool StaffAlerts { get; set; } = true;
        public bool IncludeLocationInAlerts { get; set; } = true;

        public bool CrouchSurrenderShortcut { get; set; } = true;
        public bool CheckCuffs { get; set; } = true;
        public bool CheckSurrender { get; set; } = true;
        public float ReachMeters { get; set; } = 2.5f;
        public int SearchDelaySeconds { get; set; } = 3;
        public bool AllowTakeItems { get; set; } = true;
        public bool AllowPutItems { get; set; } = false;

        public byte PanelColumns { get; set; } = 8;
        public byte PanelRows { get; set; } = 40;

        [XmlArrayItem("Section")]
        public List<string> InventorySections { get; set; }

        public string ItemFilterMode { get; set; } = "None";

        [XmlArrayItem("ItemId")]
        public List<ushort> ItemFilterIds { get; set; }

        [XmlArrayItem("ItemType")]
        public List<string> ItemFilterTypes { get; set; }

        public string PolicePermission { get; set; } = "playerfrisk.police";
        public string StaffPermission { get; set; } = "playerfrisk.staff";
        public string ItemAccessPermission { get; set; } = "playerfrisk.items";
        public string HiddenItemsPermission { get; set; } = "playerfrisk.hidden";

        public string ChatIcon { get; set; } = "https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f50d.png";
        public string PoliceIcon { get; set; } = "https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png";
        public string StaffIcon { get; set; } = "https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png";

        public void LoadDefaults()
        {
            SilentMode = true;
            WriteSearchLogs = false;
            LogTakenItems = true;
            LogPlacedItems = true;
            EnableWebhook = false;
            WebhookUrl = "";

            WarnTarget = true;
            PoliceAlerts = true;
            StaffAlerts = true;
            IncludeLocationInAlerts = true;

            CrouchSurrenderShortcut = true;
            CheckCuffs = true;
            CheckSurrender = true;
            ReachMeters = 2.5f;
            SearchDelaySeconds = 3;
            AllowTakeItems = true;
            AllowPutItems = false;

            PanelColumns = 8;
            PanelRows = 40;
            InventorySections = new List<string>
            {
                "PRIMARY",
                "SECONDARY",
                "SLOTS",
                "SHIRT",
                "PANTS",
                "VEST",
                "BACKPACK"
            };

            ItemFilterMode = "None";
            ItemFilterIds = new List<ushort> { 363, 519 };
            ItemFilterTypes = new List<string> { "GUN", "MAGAZINE" };

            PolicePermission = "playerfrisk.police";
            StaffPermission = "playerfrisk.staff";
            ItemAccessPermission = "playerfrisk.items";
            HiddenItemsPermission = "playerfrisk.hidden";

            ChatIcon = "https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f50d.png";
            PoliceIcon = "https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png";
            StaffIcon = "https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png";
        }
    }
}
