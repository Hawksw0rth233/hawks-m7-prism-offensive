# Hawks's M7 Prism Offensive

Adds the M7 Prism Offensive and its matching components to SPT 4.1.6. The receiver stores the finish pattern, fitted parts inherit its color scheme, and supported finishes feature holographic displays. The transparent 20- and 30-round magazines show their ammunition and moving internals.

## 0.1.1

At loyalty level 4, Peacekeeper sells the M7 Prism Offensive for 90% of its market price. Each time the server starts, he picks a finish at random. Every finish has the same chance. You can buy one rifle per restock and as many of the 13 individual Prism attachments as you like. The M7 now follows the vanilla SPEAR flea market ban, so mods that lift the restriction can still allow it. Two new top-tier finishes join the collection: purple and green with a Max_Jason hologram, and two shades of polished purple with a subtle violet tint to the glass. Metal parts now look solid, their brightness in low light has been adjusted, and the fire selector moves to its updated position. If you finished Collector before this update, Fence will send you the candy-finish M7 you earned.

## Installation

Extract the release archive into your SPT 4.1.6 game directory. The archive contains both the client plugin and the server mod.

Server GUID: `team.aminus.m7-prism`. Client GUID: `team.aminus.m7-prism.client`. StatTrak integration is optional.

## Source

Build Client/Prism.csproj with SPTRoot pointing to the SPT game directory and Server/M7Prism.csproj with SptRuntime pointing to SPT_Runtime. Game assemblies are supplied by your installation.

## Fika co-op

The M7 Prism Offensive now resolves saved receiver finishes across player profiles on a shared Fika server, including transfers between players. Drawing the weapon rechecks attachment materials to correct occasional overexposure. Install the client plugin on each participating game client and the server mod on the shared SPT server.
