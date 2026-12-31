# Game design

This is Zach's vision for the game, recorded on 2026-12-31. It describes intent: nothing here is built unless the code shows otherwise. The technical structure is in [architecture.md](architecture.md).

## View

- The world is seen from the side, as in Oxygen Not Included.
- The player can only edit what is within the camera view around their character, much like Terraria.

## Tiles

The tile properties are inspired by Oxygen Not Included.

- Each tile is a cube, 1 meter by 1 meter.
- A tile has properties such as its gas, its matter and, for liquids, its pressure.
- A tile can hold a mixture. For example, it can be 72% solid (dirt), with other contents making up the rest.

## Player

The player controls a customizable character, who can interact with crew members to direct them. The player can:

- Set crew AI priorities, as in Oxygen Not Included
- Spend skill points in crew members' skill trees
- View statistics about the base
- Build
- Control stations

## Crew

- Each crew member has their own skill tree.
- Crew members automatically find the task that best suits their skill tree.
- Crew members have needs and conditions to manage, including stress, food, oxygen and water.

## Open questions

- Which contents can share a tile, and does pressure apply to gases as well as liquids?
- How far does the player's editing range reach, and does it change with zoom or screen size?
- What can be customized on the player's character, and does the character have the same needs as the crew?
- What happens when a crew member's needs are not met?
- How are skill points earned?
