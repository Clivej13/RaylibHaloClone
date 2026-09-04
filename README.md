# Raylib Halo Clone Prototype

A Halo-inspired first-person shooter prototype built with C# and Raylib-cs. The playable mission is a modular ship assembled from reusable corridors, rooms, boarding structures, aligned connections, doors, switches, and level objects.

## Requirements and commands

- .NET 8 SDK or newer
- A desktop environment for running the game
- NuGet access for Raylib-cs 8.0.0 and test dependencies

```bash
dotnet restore
dotnet build -c Debug
dotnet test -c Debug
dotnet run -c Debug
```

The automated tests are headless and do not initialize a Raylib window.

## Controls

- Mouse: look and aim
- W/A/S/D: move
- Left Shift: sprint
- Space: jump
- Left Mouse: fire
- R: reload
- 1/2/3: select primary, secondary, or sidearm
- E: interact with a targeted nearby switch or pickup
- G: drop the equipped weapon
- H: use a medkit
- Q: use lethal equipment
- C: use special equipment
- Enter: restart after victory or defeat
- Escape/window close: quit

## Current experience

The player boards through a damaged pod breach and moves through a physically enclosed ship. Floors, hull structure, room walls, cover, sealed connections, and closed or locked doors provide collision; open doors stop colliding. There is no arena boundary clamp.

The ship owns its player, enemy, extraction, and pickup placement data. Encounters are recreated from those definitions on restart. Declared medkit and weapon pickups are placed using deterministic collision and overlap avoidance, while dropped weapons remain mission-local and are cleared by reset.

Combat includes the automatic MA5B rifle, M90 shotgun, and M6D pistol, with category-matched equipment slots, magazines, reserve ammunition, cooldowns, reloads, tracers, recoil, muzzle feedback, shields, health, and enemy attacks. Hitscan fire uses the same world ray-query foundation as line-of-sight and interaction obstruction: the nearest active solid stops a shot, closed and locked doors block it, and open doors do not.

Movement uses a fixed simulation step. Held movement state is sampled per rendered frame, while jump presses are buffered until the next eligible fixed step and consumed once. Combat, equipment, interactions, and UI commands remain frame-driven.

The mission loop is:

1. Leave the boarding pod and explore the connected ship modules.
2. Fight the level-defined enemy encounter, using doors and ship geometry as cover.
3. Use nearby switches to operate doors and restore ship lighting.
4. Eliminate all targets, activate the extraction switch, and enter the extraction zone.
5. Restart after victory or defeat for a clean mission state and default loadout.

The default loadout is an MA5B rifle in Primary, an empty Secondary slot, an M6D pistol in Sidearm, one of three medkits, no lethals, and no special equipment. Weapon pickups replace their matching occupied slot and drop the replaced weapon nearby. Lethal and special slots currently provide capacity/use behavior and HUD feedback but do not yet create gameplay effects.

## Level composition

Ship construction follows the level-object and module-composition model:

- `ILevelObject` represents renderable level content.
- `ISolidLevelObject` contributes collision and ray obstruction.
- `IResettableLevelObject` restores authored mission state.
- Corridor and room modules expose aligned connection points.
- `ModuleConnection` validates alignment, creates shared doors and controls, and locks sealed openings.
- Level-owned spawn definitions describe enemy facing/archetype and pickup kind/position.

Static collision boxes are cached after construction. A lightweight iterator combines that cache with live door state without constructing collision lists in movement, AI, interaction, or weapon hot paths.

## Next steps

- Add ammunition pickups and richer resource distribution.
- Add enemy archetypes and encounter roles using spawn metadata.
- Move authored ship layout and spawn definitions to external data.
- Add grenade and special-equipment gameplay effects.
- Add audio, production models, animation, menus, and objective UI polish.
- Add checkpoints or saves for longer missions.
