# Hawks's M7 Prism Offensive

Adds the M7 Prism Offensive and its matching components to SPT 4.1.6. The receiver stores the finish pattern, fitted parts inherit its color scheme, and supported finishes feature holographic displays. The transparent 20-, 30- and 45-round magazines show their ammunition and moving internals.

## 0.1.4

Fixed a startup conflict with mods that register /client/game/start, including LiveLikeBossSpawnChances. Insured Prism items retain their finishes on return. Colored diamonds now share the white diamond's sparkle without stacking extra color over it. The purple and green Unit-01 finish is metallic again.

## 0.1.3

Insured M7 Prism rifles now keep their original finish through insurance returns. The finish shown in the return message matches the one you receive in your stash. Pending returns are covered when the original finish can still be recovered. The Prism muzzle now keeps its selected finish when it heats up instead of reverting to the laser finish.

## 0.1.2

Peacekeeper now rolls a random M7 Prism finish at every restock. Diamond finishes have larger, more distinct facets with stronger reflections and refraction. Metallic finishes now reflect their surroundings. The client sends fewer repeat requests for finish data, and the StatTrak counter refreshes every five seconds.

## 0.1.1

- Added 2 new top-tier presets: purple and green with a Max_Jason hologram, and polished purple with lightly tinted glass.
- Peacekeeper now sells a random M7 Prism at LL4 for 90% of market price. The finish changes on server restart. Limit 1 per restock.
- Peacekeeper now sells all 13 Prism attachments at LL4 with no purchase limit.
- The M7 now follows the vanilla SPEAR flea market ban. Other mods can override it.
- Fixed see-through metal parts and adjusted brightness in low light.
- Adjusted the fire selector animation.
- Already finished Collector? Fence will send you the candy-finish M7.

## Installation

Extract the release archive into your SPT 4.1.6 game directory. The archive contains both the client plugin and the server mod.

Server GUID: `team.aminus.m7-prism`. Client GUID: `team.aminus.m7-prism.client`. StatTrak integration is optional.

## Source

Build Client/Prism.csproj with SPTRoot pointing to the SPT game directory and Server/M7Prism.csproj with SptRuntime pointing to SPT_Runtime. Game assemblies are supplied by your installation.

## Fika co-op

The M7 Prism Offensive now resolves saved receiver finishes across player profiles on a shared Fika server, including transfers between players. Drawing the weapon rechecks attachment materials to correct occasional overexposure. Install the client plugin on each participating game client and the server mod on the shared SPT server.
