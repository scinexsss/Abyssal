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

- Crew members automatically find the task that best suits their skills.
- Crew members have needs and conditions to manage, including stress, food, oxygen and water.

### Skills

- The skills do not grow from a single point. There are several trees, and the player chooses which one a crew member starts in.
- A skill can give a buff, or let the crew member use something, such as a better tool or a station.
- Hybrid builds, which mix trees, should be niche and useful, and some skills should reward them.

| Tree | Focus | Examples |
| --- | --- | --- |
| Engineering | Building the base and digging | A welder to build the base with, a pickaxe |
| Exploration | Diving outside the habitats and underwater stations | Better diving suits, gear, weapons, oxygen capacity, swim speed, scanner |
| Maintenance | Every task inside the station | Maintaining, building inside, using stations |

Zach will specify which tools, gear and stations are unlocked. Those in `crew.json` are placeholders until then.

## Open questions

- Which contents can share a tile, and does pressure apply to gases as well as liquids?
- How far does the player's editing range reach, and does it change with zoom or screen size?
- What can be customized on the player's character, and does the character have the same needs as the crew?
- What happens when a crew member's needs are not met?
- How are skill points earned, and is there a limit per crew member? Currently they come from time spent working, up to a limit.
