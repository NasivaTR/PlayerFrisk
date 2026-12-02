# PlayerFrisk

![Game](https://img.shields.io/badge/Game-Unturned-2ea44f?style=flat-square)
![Framework](https://img.shields.io/badge/Framework-RocketMod%20%2F%20LDM-38bdf8?style=flat-square)
![Category](https://img.shields.io/badge/Category-Moderation%20%2F%20RP%20Plugin-c084fc?style=flat-square)

**Tags:** `Unturned` · `RocketMod Plugin` · `Inventory Inspection` · `Roleplay` · `U3DS`

> **Quick Summary:** **PlayerFrisk** lets authorized players and admins search another player's inventory in real time on Unturned servers. Use **`/frisk`** (or **Crouch `X` + Surrender `V`**) to pat down cuffed/surrendered players and take items (placing items requires permission), **`/frisk <player>`** to send a consent search request (full take/place with no police alert), or **`/friskadmin <player>`** as an admin to silently take and place items anywhere. Looking for OpenMod? See **[PlayerFrisk.OpenMod](https://github.com/NasivaTR/PlayerFrisk.OpenMod)**.

---

## Download

- Click **[Releases](https://github.com/NasivaTR/PlayerFrisk/releases/latest)** on GitHub (or open the **[release/](./release)** folder) to download **`PlayerFrisk-v1.0.0.zip`** (includes `PlayerFrisk.dll`, `Libraries/0Harmony.dll`, `Libraries/0Harmony.LICENSE.txt`, and `LICENSE`).

---

## Features

- **In-Game Search (`/frisk`) & Crouch-Surrender Trigger:** Pat down the player in front of you when they are handcuffed or surrendered (`X` + `V` quick trigger included). Regular players can take items (`AllowTakeItems = true`) while placing items into a target's inventory stays blocked unless permitted (`AllowPutItems = false`).
- **Consent Search Requests (`/frisk <player>`):** Send a mutual search request (`30s` expiry) within range so friends can take and place items willingly via `/friskaccept` or `/friskdeny` — the target is explicitly warned that accepting allows taking/placing items and will **not** alert police.
- **Silent Admin Inspection (`/friskadmin <player>`):** Open a hidden search on any online player from anywhere without alerts or posture checks, with full item taking and placement.
- **Anti-Dupe & Space Validation:** Checks target inventory space before placing items, rolls back failed transfers cleanly, and blocks attachment, housing planner, crafting, swap, strip, and ground-pickup exploits while inspecting.
- **Police & Staff Alerts (`PoliceAlerts` / `StaffAlerts`):** Notifies online police (`playerfrisk.police`) when non-police players start a forced `/frisk`, skips police alerts on police/consent searches, and sends staff alerts (`playerfrisk.staff`) without duplicate messages per recipient.
- **Rich Text Chat, Logs & Discord Webhook:** Color-formatted alerts with customizable `ChatIcon`, `PoliceIcon`, and `StaffIcon` URLs (or player Steam avatars when left empty), independent `true`/`false` logs for searches, taken items, and placed items, plus non-blocking Discord webhook logging (`EnableWebhook`) with a short `5s` timeout and `120s` auto-pause circuit breaker if Discord is blocked/unreachable so the server never lags.
- **Zero-Idle Overhead:** Cleans up sessions and pending requests automatically on disconnect, death, distance break, or posture change, with `SilentMode = true` by default.

---

## Installation

1. Download **`PlayerFrisk-v1.0.0.zip`** from the **[Releases](https://github.com/NasivaTR/PlayerFrisk/releases/latest)** page (or [`release/`](./release)).
2. Copy **`PlayerFrisk.dll`** into:
   ```text
   U3DS/Servers/<YourServer>/Rocket/Plugins/PlayerFrisk.dll
   ```
3. Copy **`Libraries/0Harmony.dll`** into (if not already present):
   ```text
   U3DS/Servers/<YourServer>/Rocket/Libraries/0Harmony.dll
   ```
4. Start your server (or run `/rocket reload`).
5. Edit `Plugins/PlayerFrisk/PlayerFrisk.configuration.xml` and `PlayerFrisk.translation.xml` as needed.

---

## Commands & Permissions

| Command | Permission | Caller | Description |
| --- | --- | --- | --- |
| `/frisk` | `playerfrisk.check` | Player | Pat down the player in your crosshair (takes items, blocks placing unless allowed). Also works via **Crouch (`X`) + Surrender**. |
| `/frisk <player>` | `playerfrisk.check` | Player | Send a consent search request to a nearby player (full take/place, no police alert if accepted). |
| `/friskaccept` | `playerfrisk.accept` | Player | Accept a pending consent search request. |
| `/friskdeny` | `playerfrisk.deny` | Player | Decline a pending consent search request. |
| `/friskadmin <player>` | `playerfrisk.admin` | Player | Open a hidden search on any online player by name or SteamID64 with full item taking and placement. |

### Permission Reference & Role Examples (`Permissions.config.xml`)

| Permission | What It Grants |
| --- | --- |
| `playerfrisk.check` | Allows `/frisk`, `/frisk <player>`, and **Crouch (`X`) + Surrender** searches. Can take items when `AllowTakeItems` is `true`; cannot place items unless permitted or accepted via `/friskaccept`. |
| `playerfrisk.accept` | Allows `/friskaccept` to accept a pending consent search request. |
| `playerfrisk.deny` | Allows `/friskdeny` to decline a pending consent search request. |
| `playerfrisk.admin` | Allows `/friskadmin` AND grants full item take/place access and hidden-item visibility across both `/friskadmin` and `/frisk`. |
| `playerfrisk.police` | Marks the player as police (configurable via `PolicePermission`). Receives `[Police Alert]` notifications when non-police players run forced `/frisk`; searches started by police or via consent do not trigger police alerts. |
| `playerfrisk.staff` | Receives `[Staff Alert]` notifications whenever non-admin `/frisk` searches start (configurable via `StaffPermission`). Players holding both `playerfrisk.police` and `playerfrisk.staff` receive only one alert (police alert if applicable, otherwise staff alert). |
| `playerfrisk.items` | Allows both taking and placing items during `/frisk` regardless of `AllowTakeItems` / `AllowPutItems` (configurable via `ItemAccessPermission`). |
| `playerfrisk.hidden` | Shows all items even when `ItemFilterMode` hides specific IDs or item types (configurable via `HiddenItemsPermission`). |

> **Note:** Players with `"*"` or full admin permissions in RocketMod automatically match `PolicePermission`, so they are treated as police (meaning their own `/frisk` searches will not trigger police alerts, and they will receive `[Police Alert]` instead of `[Staff Alert]` when non-police players start a forced `/frisk`).

### Recommended Role Permissions & Examples (`Permissions.config.xml`)

- **Normal Player (`default`):**
  - `playerfrisk.accept` — Accept consent search requests (`/friskaccept`)
  - `playerfrisk.deny` — Decline consent search requests (`/friskdeny`)
  - `playerfrisk.check` *(optional — include if regular players/robbers should be able to initiate `/frisk`, `X + V`, and `/frisk <player>`)*
- **Police (`police`):**
  - `playerfrisk.check`, `playerfrisk.accept`, `playerfrisk.deny`, `playerfrisk.police`, `playerfrisk.items` *(add `playerfrisk.hidden` if police should see filtered items)*
- **Moderator / Staff (`moderator`):**
  - `playerfrisk.check`, `playerfrisk.accept`, `playerfrisk.deny`, `playerfrisk.staff`, `playerfrisk.hidden` *(add `playerfrisk.items` if staff should also place items during `/frisk`)*
- **Admin (`admin`):**
  - `playerfrisk.admin`, `playerfrisk.check`, `playerfrisk.accept`, `playerfrisk.deny` *(or `*` — full silent inspect, full take/place, sees hidden items)*

```xml
<!-- Normal Player (default group) -->
<Group>
  <Id>default</Id>
  <DisplayName>Citizen</DisplayName>
  <Permissions>
    <Permission Cooldown="0">playerfrisk.accept</Permission>
    <Permission Cooldown="0">playerfrisk.deny</Permission>
    <Permission Cooldown="0">playerfrisk.check</Permission>
  </Permissions>
</Group>

<!-- Police Officer -->
<Group>
  <Id>police</Id>
  <DisplayName>Police</DisplayName>
  <ParentGroup>default</ParentGroup>
  <Permissions>
    <Permission Cooldown="0">playerfrisk.police</Permission>
    <Permission Cooldown="0">playerfrisk.items</Permission>
  </Permissions>
</Group>

<!-- Moderator / Staff -->
<Group>
  <Id>moderator</Id>
  <DisplayName>Moderator</DisplayName>
  <ParentGroup>default</ParentGroup>
  <Permissions>
    <Permission Cooldown="0">playerfrisk.staff</Permission>
    <Permission Cooldown="0">playerfrisk.hidden</Permission>
  </Permissions>
</Group>

<!-- Admin -->
<Group>
  <Id>admin</Id>
  <DisplayName>Admin</DisplayName>
  <ParentGroup>default</ParentGroup>
  <Permissions>
    <Permission Cooldown="0">playerfrisk.admin</Permission>
  </Permissions>
</Group>
```

---

## Configuration (`PlayerFrisk.configuration.xml`)

| Option | Default | Description |
| --- | --- | --- |
| `SilentMode` | `true` | Suppresses startup/unload console logs (`true` = silent). |
| `WriteSearchLogs` | `false` | Logs search session starts (`Admin`, `Consent`, or `Frisk`) when `true`. |
| `LogTakenItems` | `true` | Logs every item taken during a search (`true`/`false`). |
| `LogPlacedItems` | `true` | Logs every item placed during a search (`true`/`false`). |
| `EnableWebhook` | `false` | Sends enabled search/taken/placed logs to Discord asynchronously (`true`/`false`). |
| `WebhookUrl` | `""` | Discord webhook URL (auto-pauses `120s` off-thread if blocked or unreachable). |
| `WarnTarget` | `true` | Notifies the target player when a forced `/frisk` opens their inventory. |
| `PoliceAlerts` | `true` | Sends `[Police Alert]` notifications to online police when non-police players start forced `/frisk` (never sent on consent requests). |
| `StaffAlerts` | `true` | Sends `[Staff Alert]` notifications to online staff when non-admin searches start. |
| `IncludeLocationInAlerts` | `true` | Includes the nearest map location in police and staff alerts. |
| `CrouchSurrenderShortcut` | `true` | Allows searching the player you look at by crouching (`X`) and pressing Surrender (`V`). |
| `CheckCuffs` | `true` | Allows forced `/frisk` when the target is handcuffed. |
| `CheckSurrender` | `true` | Allows forced `/frisk` when the target is surrendered (hands up). |
| `ReachMeters` | `2.5` | Maximum distance (meters) for `/frisk` and consent requests. |
| `SearchDelaySeconds` | `3` | Cooldown in seconds between `/frisk` uses (`0` = disabled). |
| `AllowTakeItems` | `true` | Allows taking items during normal `/frisk` (`false` restricts taking to `ItemAccessPermission`, admin, or consent searches). |
| `AllowPutItems` | `false` | Allows placing items during normal `/frisk` (`false` restricts placing to `ItemAccessPermission`, admin, or consent searches). |
| `PanelColumns` | `8` | Virtual storage panel width (columns). |
| `PanelRows` | `40` | Virtual storage panel height (rows). |
| `InventorySections` | `PRIMARY, SECONDARY, SLOTS, SHIRT, PANTS, VEST, BACKPACK` | Inventory sections included in the virtual search panel (`<Section>` XML items). |
| `ItemFilterMode` | `None` | `None`, `Blacklist`, or `Whitelist`. |
| `ItemFilterIds` | `363, 519` | Example/target Item IDs used when `ItemFilterMode` is `Blacklist` or `Whitelist`. |
| `ItemFilterTypes` | `GUN, MAGAZINE` | Example/target Item Types used when `ItemFilterMode` is `Blacklist` or `Whitelist`. |
| `PolicePermission` | `playerfrisk.police` | Permission identifying police officers for alerts. |
| `StaffPermission` | `playerfrisk.staff` | Permission receiving staff alerts. |
| `ItemAccessPermission` | `playerfrisk.items` | Permission allowing both taking and placing items regardless of `AllowTakeItems` / `AllowPutItems`. |
| `HiddenItemsPermission` | `playerfrisk.hidden` | Permission allowing viewing filtered items. |
| `ChatIcon` | `https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f50d.png` | Custom icon URL for general chat messages (leave empty to show player Steam avatar). |
| `PoliceIcon` | `https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png` | Custom icon URL for police alerts (leave empty to show target Steam avatar). |
| `StaffIcon` | `https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png` | Custom icon URL for staff alerts (leave empty to show target Steam avatar). |

### Example `PlayerFrisk.configuration.xml`

```xml
<?xml version="1.0" encoding="utf-8"?>
<PlayerFriskConfiguration xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">
  <SilentMode>true</SilentMode>
  <WriteSearchLogs>true</WriteSearchLogs>
  <LogTakenItems>true</LogTakenItems>
  <LogPlacedItems>true</LogPlacedItems>
  <EnableWebhook>true</EnableWebhook>
  <WebhookUrl>https://discord.com/api/webhooks/YOUR_ID/YOUR_TOKEN</WebhookUrl>
  <WarnTarget>true</WarnTarget>
  <PoliceAlerts>true</PoliceAlerts>
  <StaffAlerts>true</StaffAlerts>
  <IncludeLocationInAlerts>true</IncludeLocationInAlerts>
  <CrouchSurrenderShortcut>true</CrouchSurrenderShortcut>
  <CheckCuffs>true</CheckCuffs>
  <CheckSurrender>true</CheckSurrender>
  <ReachMeters>2.5</ReachMeters>
  <SearchDelaySeconds>3</SearchDelaySeconds>
  <AllowTakeItems>true</AllowTakeItems>
  <AllowPutItems>false</AllowPutItems>
  <PanelColumns>8</PanelColumns>
  <PanelRows>40</PanelRows>
  <InventorySections>
    <Section>PRIMARY</Section>
    <Section>SECONDARY</Section>
    <Section>SLOTS</Section>
    <Section>SHIRT</Section>
    <Section>PANTS</Section>
    <Section>VEST</Section>
    <Section>BACKPACK</Section>
  </InventorySections>
  <ItemFilterMode>Blacklist</ItemFilterMode>
  <ItemFilterIds>
    <ItemId>363</ItemId>
    <ItemId>519</ItemId>
  </ItemFilterIds>
  <ItemFilterTypes>
    <ItemType>GUN</ItemType>
    <ItemType>MAGAZINE</ItemType>
  </ItemFilterTypes>
  <PolicePermission>playerfrisk.police</PolicePermission>
  <StaffPermission>playerfrisk.staff</StaffPermission>
  <ItemAccessPermission>playerfrisk.items</ItemAccessPermission>
  <HiddenItemsPermission>playerfrisk.hidden</HiddenItemsPermission>
  <ChatIcon>https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f50d.png</ChatIcon>
  <PoliceIcon>https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png</PoliceIcon>
  <StaffIcon>https://cdn.jsdelivr.net/gh/twitter/twemoji@14.0.2/assets/72x72/1f6e1.png</StaffIcon>
</PlayerFriskConfiguration>
```

### Valid `ItemFilterTypes` (`EItemType`) & `InventorySections` Values

- **Valid `InventorySections`:** `PRIMARY`, `SECONDARY`, `SLOTS`, `SHIRT`, `PANTS`, `VEST`, `BACKPACK`
- **Valid `ItemFilterTypes`:**
  - **Weapons & Attachments:** `GUN`, `MELEE`, `THROWABLE`, `MAGAZINE`, `SIGHT`, `TACTICAL`, `GRIP`, `BARREL`, `OPTIC`, `DETONATOR`, `CHARGE`
  - **Clothing & Gear:** `HAT`, `PANTS`, `SHIRT`, `MASK`, `BACKPACK`, `VEST`, `GLASSES`, `COMPASS`, `MAP`
  - **Medical & Consumables:** `FOOD`, `WATER`, `MEDICAL`, `FILTER`
  - **Tools, Base & Vehicles:** `TOOL`, `FUEL`, `BARRICADE`, `STORAGE`, `BEACON`, `FARM`, `TRAP`, `STRUCTURE`, `SUPPLY`, `GROWER`, `REFILL`, `FISHER`, `KEY`, `BOX`, `TANK`, `GENERATOR`, `SENTRY`, `VEHICLE_REPAIR_TOOL`, `TIRE`, `OIL_PUMP`, `VEHICLE_PAINT_TOOL`, `LIBRARY`, `ARREST_START`, `ARREST_END`, `CLOUD`

---

## Support & Contact

- **Discord:** `nasiva`
- **Source & Issues:** [GitHub Repository](https://github.com/NasivaTR/PlayerFrisk)

## License & Disclaimer

- Licensed under the **[MIT License](./LICENSE)**. Provided **"as is"**, without warranty or liability of any kind.
- Default chat badge icons use **[Twemoji](https://github.com/twitter/twemoji)** graphics licensed under **CC-BY 4.0**.
- Bundled `0Harmony.dll` is licensed under the MIT License (`Libraries/0Harmony.LICENSE.txt`).
