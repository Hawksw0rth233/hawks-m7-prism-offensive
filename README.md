# Hawks's M7 Prism Offensive

Adds the M7 Prism Offensive and its matching components to SPT 4.1.6. The receiver stores the finish pattern, fitted parts inherit its color scheme, and supported finishes feature holographic displays. The transparent 20- and 30-round magazines show their ammunition and moving internals.

## Installation

Extract the release archive into your SPT 4.1.6 game directory. The archive contains both the client plugin and the server mod.

Server GUID: `team.aminus.m7-prism`. Client GUID: `team.aminus.m7-prism.client`. StatTrak integration is optional.

## Source

Build Client/Prism.csproj with SPTRoot pointing to the SPT game directory and Server/M7Prism.csproj with SptRuntime pointing to SPT_Runtime. Game assemblies are supplied by your installation.

## Fika co-op

The M7 Prism Offensive now resolves saved receiver finishes across player profiles on a shared Fika server, including transfers between players. Drawing the weapon rechecks attachment materials to correct occasional overexposure. Install the client plugin on each participating game client and the server mod on the shared SPT server.
