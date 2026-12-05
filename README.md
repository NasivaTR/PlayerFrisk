# 🔍 PlayerFrisk

**Search another player's inventory live: roleplay frisking, consent searches and silent admin checks.**

![RocketMod](https://img.shields.io/badge/RocketMod-LDM-2563eb?style=for-the-badge) [![Release](https://img.shields.io/github/v/release/NasivaTR/PlayerFrisk?style=for-the-badge&color=16a34a)](https://github.com/NasivaTR/PlayerFrisk/releases/latest) [![License](https://img.shields.io/badge/License-MIT-64748b?style=for-the-badge)](https://github.com/NasivaTR/PlayerFrisk/blob/main/LICENSE)

[**⬇️ Download**](https://github.com/NasivaTR/PlayerFrisk/releases/latest) · [OpenMod version](https://github.com/NasivaTR/PlayerFrisk.OpenMod)

## ✨ Features

- `/frisk` cuffed or surrendered players, or crouch + surrender while looking at them.
- Consent requests with `/frisk <player>`, and silent `/friskadmin` for staff.
- Item blacklist / whitelist, take and put rules, anti-dupe checks.
- Police and staff alerts, console logs and optional Discord logging.

## ⚡ Setup

1. Download the zip from [Releases](https://github.com/NasivaTR/PlayerFrisk/releases/latest).
2. Copy `PlayerFrisk.dll` to `U3DS/Servers/<Server>/Rocket/Plugins/`. Copy `Libraries/0Harmony.dll` (MIT) into `Rocket/Libraries/`.
3. Restart the server, edit the files in `Plugins/PlayerFrisk/`, then run `/rocket reload PlayerFrisk`.

## 🎮 Commands

| Command | Permission | What it does |
| --- | --- | --- |
| `/frisk` | `playerfrisk.check` | Searches the player you are looking at. |
| `/frisk <player>` | `playerfrisk.check` | Sends a consent search request. |
| `/friskaccept` | `playerfrisk.accept` | Accepts a request. |
| `/friskdeny` | `playerfrisk.deny` | Declines a request. |
| `/friskadmin <player>` | `playerfrisk.admin` | Silent search from anywhere. |
| *(permission)* | `playerfrisk.police` | Counts as police and receives police alerts. |
| *(permission)* | `playerfrisk.staff` | Receives staff alerts. |
| *(permission)* | `playerfrisk.items` | May always take and place items. |
| *(permission)* | `playerfrisk.hidden` | Sees items hidden by the filter. |

Permission example:

```xml
<!-- Players -->
<Permission Cooldown="0">playerfrisk.check</Permission>
<Permission Cooldown="0">playerfrisk.accept</Permission>
<Permission Cooldown="0">playerfrisk.deny</Permission>

<!-- Staff only -->
<Permission Cooldown="0">playerfrisk.admin</Permission>
```

## ⚙️ Configuration

`PlayerFrisk.configuration.xml`

```xml
<?xml version="1.0" encoding="utf-8"?>
<PlayerFriskConfiguration>
  <!-- Print startup and diagnostic logs -->
  <DebugMode>false</DebugMode>
  <!-- Log search starts -->
  <WriteSearchLogs>false</WriteSearchLogs>
  <!-- Log taken items -->
  <LogTakenItems>true</LogTakenItems>
  <!-- Log placed items -->
  <LogPlacedItems>true</LogPlacedItems>
  <!-- Send logs to Discord -->
  <EnableWebhook>false</EnableWebhook>
  <!-- Discord webhook URL -->
  <WebhookUrl />
  <!-- Tell the target they are searched -->
  <WarnTarget>true</WarnTarget>
  <!-- Alert police -->
  <PoliceAlerts>true</PoliceAlerts>
  <!-- Alert staff -->
  <StaffAlerts>true</StaffAlerts>
  <!-- Add the nearest location -->
  <IncludeLocationInAlerts>true</IncludeLocationInAlerts>
  <!-- Crouch + surrender starts a search -->
  <CrouchSurrenderShortcut>true</CrouchSurrenderShortcut>
  <!-- Allow on cuffed players -->
  <CheckCuffs>true</CheckCuffs>
  <!-- Allow on surrendered players -->
  <CheckSurrender>true</CheckSurrender>
  <!-- Maximum distance -->
  <ReachMeters>2.5</ReachMeters>
  <!-- Cooldown, 0 = off -->
  <SearchDelaySeconds>3</SearchDelaySeconds>
  <!-- Normal searches may take -->
  <AllowTakeItems>true</AllowTakeItems>
  <!-- Normal searches may place -->
  <AllowPutItems>false</AllowPutItems>
  <!-- Search panel width -->
  <PanelColumns>8</PanelColumns>
  <!-- Search panel height -->
  <PanelRows>40</PanelRows>
  <!-- Sections shown -->
  <InventorySections>
    <Section>PRIMARY</Section>
    <Section>SECONDARY</Section>
    <Section>SLOTS</Section>
    <Section>SHIRT</Section>
    <Section>PANTS</Section>
    <Section>VEST</Section>
    <Section>BACKPACK</Section>
  </InventorySections>
  <!-- None, Blacklist or Whitelist -->
  <ItemFilterMode>None</ItemFilterMode>
  <!-- Filtered item IDs -->
  <ItemFilterIds>
    <ItemId>363</ItemId>
    <ItemId>519</ItemId>
  </ItemFilterIds>
  <!-- Filtered item types -->
  <ItemFilterTypes>
    <ItemType>GUN</ItemType>
    <ItemType>MAGAZINE</ItemType>
  </ItemFilterTypes>
  <!-- Police permission -->
  <PolicePermission>playerfrisk.police</PolicePermission>
  <!-- Staff permission -->
  <StaffPermission>playerfrisk.staff</StaffPermission>
  <!-- Item access permission -->
  <ItemAccessPermission>playerfrisk.items</ItemAccessPermission>
  <!-- Hidden items permission -->
  <HiddenItemsPermission>playerfrisk.hidden</HiddenItemsPermission>
  <!-- Empty = Steam avatar -->
  <ChatIcon>https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f50d.png</ChatIcon>
  <!-- Police alert icon -->
  <PoliceIcon>https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png</PoliceIcon>
  <!-- Staff alert icon -->
  <StaffIcon>https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png</StaffIcon>
</PlayerFriskConfiguration>
```

## 💬 Translations

`PlayerFrisk.en.translation.xml`

```xml
<?xml version="1.0" encoding="utf-8"?>
<Translations>
  <Translation Id="no_target" Value="&lt;color=#f87171&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Look directly at a player within range to search their inventory.&lt;/color&gt;" />
  <Translation Id="too_far" Value="&lt;color=#f87171&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;The target player is too far away.&lt;/color&gt;" />
  <Translation Id="must_be_cuffed" Value="&lt;color=#f87171&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Restrain this player before searching.&lt;/color&gt;" />
  <Translation Id="must_raise_hands" Value="&lt;color=#f87171&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Wait until this player raises their hands.&lt;/color&gt;" />
  <Translation Id="must_cuff_or_surrender" Value="&lt;color=#f87171&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Search requires restraints or a surrender.&lt;/color&gt;" />
  <Translation Id="cooldown" Value="&lt;color=#facc15&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Next search available in&lt;/color&gt; &lt;color=#38bdf8&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt;&lt;color=#e2e8f0&gt;s.&lt;/color&gt;" />
  <Translation Id="already_inspecting" Value="&lt;color=#facc15&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;You already have a search open.&lt;/color&gt;" />
  <Translation Id="target_occupied" Value="&lt;color=#facc15&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Someone else is already searching them.&lt;/color&gt;" />
  <Translation Id="no_space" Value="&lt;color=#facc15&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;The target player's inventory does not have enough space.&lt;/color&gt;" />
  <Translation Id="opened_viewer" Value="&lt;color=#4ade80&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Search started on&lt;/color&gt; &lt;color=#38bdf8&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt;&lt;color=#e2e8f0&gt;.&lt;/color&gt;" />
  <Translation Id="opened_target" Value="&lt;color=#facc15&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#38bdf8&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;started searching you.&lt;/color&gt;" />
  <Translation Id="closed" Value="&lt;color=#94a3b8&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Search ended.&lt;/color&gt;" />
  <Translation Id="take_not_allowed" Value="&lt;color=#f87171&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Taking items is disabled for this search.&lt;/color&gt;" />
  <Translation Id="put_not_allowed" Value="&lt;color=#f87171&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Placing items requires permission or an accepted frisk request.&lt;/color&gt;" />
  <Translation Id="request_sent" Value="&lt;color=#38bdf8&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Consent search request sent to&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt;&lt;color=#e2e8f0&gt;.&lt;/color&gt;" />
  <Translation Id="request_already_pending" Value="&lt;color=#facc15&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;A consent search request is already pending for&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt;&lt;color=#e2e8f0&gt;.&lt;/color&gt;" />
  <Translation Id="request_received" Value="&lt;color=#38bdf8&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;wants to search your inventory. If you accept, they can take or place items and&lt;/color&gt; &lt;color=#4ade80&gt;&lt;b&gt;police will not be alerted&lt;/b&gt;&lt;/color&gt;&lt;color=#e2e8f0&gt;. Type&lt;/color&gt; &lt;color=#4ade80&gt;/friskaccept&lt;/color&gt; &lt;color=#e2e8f0&gt;or&lt;/color&gt; &lt;color=#f87171&gt;/friskdeny&lt;/color&gt;&lt;color=#e2e8f0&gt;.&lt;/color&gt;" />
  <Translation Id="request_none" Value="&lt;color=#facc15&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;You have no active search request.&lt;/color&gt;" />
  <Translation Id="request_too_far" Value="&lt;color=#f87171&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Move closer to accept or send a search request.&lt;/color&gt;" />
  <Translation Id="request_accepted_target" Value="&lt;color=#4ade80&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;You accepted&lt;/color&gt; &lt;color=#38bdf8&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt;&lt;color=#e2e8f0&gt;'s consent search (police not alerted).&lt;/color&gt;" />
  <Translation Id="request_denied_target" Value="&lt;color=#94a3b8&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;You declined the search request.&lt;/color&gt;" />
  <Translation Id="request_denied_requester" Value="&lt;color=#f87171&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;declined your search request.&lt;/color&gt;" />
  <Translation Id="police_alert_location" Value="&lt;color=#ef4444&gt;&lt;b&gt;[Police Alert]&lt;/b&gt;&lt;/color&gt; &lt;color=#38bdf8&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;is robbing&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{1}&lt;/b&gt;&lt;/color&gt; &lt;color=#94a3b8&gt;near&lt;/color&gt; &lt;color=#4ade80&gt;&lt;b&gt;{2}&lt;/b&gt;&lt;/color&gt;&lt;color=#94a3b8&gt;.&lt;/color&gt;" />
  <Translation Id="police_alert_plain" Value="&lt;color=#ef4444&gt;&lt;b&gt;[Police Alert]&lt;/b&gt;&lt;/color&gt; &lt;color=#38bdf8&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;is robbing&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{1}&lt;/b&gt;&lt;/color&gt;&lt;color=#94a3b8&gt;.&lt;/color&gt;" />
  <Translation Id="staff_notify_location" Value="&lt;color=#f59e0b&gt;&lt;b&gt;[Staff Alert]&lt;/b&gt;&lt;/color&gt; &lt;color=#38bdf8&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;is searching&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{1}&lt;/b&gt;&lt;/color&gt; &lt;color=#94a3b8&gt;near&lt;/color&gt; &lt;color=#4ade80&gt;&lt;b&gt;{2}&lt;/b&gt;&lt;/color&gt;&lt;color=#94a3b8&gt;.&lt;/color&gt;" />
  <Translation Id="staff_notify_plain" Value="&lt;color=#f59e0b&gt;&lt;b&gt;[Staff Alert]&lt;/b&gt;&lt;/color&gt; &lt;color=#38bdf8&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;is searching&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{1}&lt;/b&gt;&lt;/color&gt;&lt;color=#94a3b8&gt;.&lt;/color&gt;" />
  <Translation Id="admin_usage" Value="&lt;color=#a855f7&gt;&lt;b&gt;[PlayerFrisk Admin]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Usage:&lt;/color&gt; &lt;color=#38bdf8&gt;/friskadmin &amp;lt;player&amp;gt;&lt;/color&gt;" />
  <Translation Id="player_not_found" Value="&lt;color=#f87171&gt;&lt;b&gt;[PlayerFrisk]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Player&lt;/color&gt; &lt;color=#facc15&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;was not found.&lt;/color&gt;" />
  <Translation Id="cannot_inspect_self" Value="&lt;color=#facc15&gt;&lt;b&gt;[PlayerFrisk Admin]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;You cannot inspect yourself.&lt;/color&gt;" />
  <Translation Id="opened_admin" Value="&lt;color=#a855f7&gt;&lt;b&gt;[PlayerFrisk Admin]&lt;/b&gt;&lt;/color&gt; &lt;color=#e2e8f0&gt;Silently inspecting&lt;/color&gt; &lt;color=#38bdf8&gt;&lt;b&gt;{0}&lt;/b&gt;&lt;/color&gt;&lt;color=#e2e8f0&gt;'s inventory.&lt;/color&gt;" />
</Translations>
```

## 📌 Good to Know

- Full admins count as police, so their own searches do not alert police.

## 🤝 Support & Contact

Discord: `nasiva` · [Report an issue](https://github.com/NasivaTR/PlayerFrisk/issues)

MIT licensed, provided "as is" without warranty. Default chat icons are [Twemoji](https://github.com/twitter/twemoji) graphics, CC-BY 4.0.
