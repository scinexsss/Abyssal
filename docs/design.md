# Game design

This is Zach's vision for the game, recorded on 2026-12-31. It describes intent: nothing here is built unless the code shows otherwise. The technical structure is in [architecture.md](architecture.md).

## View

- The world is seen from the side, as in Oxygen Not Included.
- The player can only edit what is within the camera view around their character, much like Terraria.

## Story and start

- The game is set on an alien planet that is entirely ocean. The player and crew are its first pioneers, sent to harness the planet's resources.
- They have no contact with the outside world, because no signal gets through the ocean.
- A new game starts inside a small research base that is already established. It has:

| Part | Purpose |
| --- | --- |
| Organic reactor | Powers the base from organic material that the player harvests, such as fish and plants |
| 2 medium batteries | Store power |
| Small oxygen synthesizer | Uses power to take breathable oxygen out of the surrounding water |
| 2 medium and 2 small plant pots | Sea grass is already growing in them |
| 3 beds | One for the player and two for the crew |
| Break room | Comfort stations, such as a couch, where the player and crew sit during breaks |
| Water lock with diving suits | The way in and out |
| Oxygen refill station | Stands outside, and refills oxygen while someone is out there |

The machines need regular maintenance. Zach's words could mean the reactor and batteries as well as the synthesizer, and this assumes all of them.

All of it works, except that the player cannot use a bed yet.

### Moving outside

The planet has more gravity than Earth. Even in water people sink, but slowly and with a floaty feel, so in the first diving suits everyone walks the sea floor. Later the player gets advanced suits and propulsion devices, and swims with those.

- Outside, people are about half as fast as inside. They jump, or climb ledges, up to two tiles high. A ladder leads from the deck down to the ground. These numbers are first guesses.
- People can walk under the base, between its supports.

### The crew at the start

The two crew live in the base with the player. They sleep, eat, drink and take breaks, maintain the machines, harvest the pots for the reactor, and the one who can dive gathers kelp outside when the pots are not enough. These choices fill gaps in the description:

- Their names, Mara and Tomas, are placeholders.
- Food and water never run out. They come from the coffee table until the game has a way to make and store them.
- There is no day and night, so each of them sleeps when tired.
- Only crew with the diving skill go outside. They return for air, or use the refill station.

### Food for the reactor, and machines

The reactor burns sea grass from the pots, and kelp and fish from the open ocean. These details of the wildlife fill gaps and are easy to change:

- There are two kinds of kelp and two kinds of fish: the small, quick glintfin and the heavy mudback, which stays near the seabed. The names are placeholders.
- Fish stay near the seabed and notice a diver only within arm's reach, so someone who walks the sea floor can catch them by hand. The glintfin is faster than a walking diver and must be grabbed at once, and the mudback is slower.
- Cut kelp grows back. A caught fish is replaced after a while by another one out of sight, so the ocean never runs empty.

These rules fill gaps in the description and are easy to change:

- The reactor and synthesizer wear out while they run, and batteries all the time. A machine stops when nothing is left of its condition. Maintenance takes a few seconds beside it.
- Machines run on what the batteries hold, and the reactor only recharges them. Without a working battery the base has no power.
- The lamps need no power, and exhaled carbon dioxide leaves the base unnoticed.
- The refill station uses the base's power to take oxygen out of the sea, like the synthesizer. A suit that is hung up is refilled from the base's air.
- A character without air holds their breath, then loses health, at the crew's rates. At no health they wake up in the bunk room, fully recovered. The base keeps running meanwhile.
- Sitting down has no effect yet.

## Visual direction

This describes a concept picture that Zach shared as roughly the look they want. Treat it as a direction, not a specification. The picture itself is not in the repository.

**Mood:** a warm, lit, lived-in base inside a dark, cold and enormous ocean. That contrast matters more than any single detail.

### Art style

- Detailed 2D illustration with dark outlines and painted shading, not pixel art
- Heavy industrial shapes: thick hull plates, beveled corners, exposed pipes, bolts and ladders
- A room is a little under twice a crew member's height, which is about 3 tiles.

### People

The crew are professional industrial astronauts at the bottom of a hostile ocean. Zach supplied a reference picture on 2027-01-01 that is the quality target, and the current art is cut from it. It replaces all earlier directions. Zach asked for:

- A semi-realistic, stylized look: two or three shading tones, subtle outlines, simple folds and muted industrial colors
- Slightly large heads, hands and boots, and large, clear shapes, so that people read at the normal camera distance
- The same colony uniform for everyone: a navy jumpsuit with reinforced shoulders, gray reflective strips, orange shoulder accents, the colony insignia, a belt with pouches, cargo pockets and dark work boots
- People who differ by hair, beard, skin, face, build and the details of their uniform, such as gloves, knee pads and a radio
- Later: glasses, name tags, department insignia, sleeve variations, more equipment and uniforms to unlock
- A diving suit between a spacesuit and an atmospheric diving suit: much bulkier than the uniform, with a round helmet and visible face, work light, heavy collar, plated joints, a life-support backpack and weighted boots. Not a wetsuit, and not combat armor.
- Outside, slow and heavy movement with a floaty feel. Inside, light and quick movement.

| Material | Color |
| --- | --- |
| Uniform | Navy, `#252E43` |
| Secondary fabric | Slate blue, `#39465E` |
| Plating | Industrial gray, `#666A73` |
| Helmet | Muted metallic gray, `#8C8984` |
| Gloves and boots | Charcoal, `#25282E` |
| Safety markings | Orange, `#D17B32`, used sparingly |

What people show follows their real state in the simulation, such as rest and stress.

### Color

Values are approximate, sampled from the picture.

| Use | Color |
| --- | --- |
| Open water | Deep teal, `#0a2531` to `#0e313f` |
| Hull and rock | Near black, `#05090b` to `#11171a` |
| Room walls | Dark warm brown and gray, `#372c24` to `#363531` |
| Lamps and hot machinery | Amber and orange, `#e2aa4e` to `#cd761f` |
| Screens, water tanks and glowing sea life | Cyan, around `#4c949f` |

Strong color is saved for things that matter, such as green for plants and red for medical. Everything else stays muted.

### Lighting

- Light comes from visible sources: ceiling strips, amber hull lamps, screens, machines and vehicle headlights.
- Rooms have pools of light that fall off into shadow, and most are warm. A room's purpose can shift its light, such as green-tinted for plants and neutral white for medical.
- The player sees everything on the camera that is not behind something solid, whatever the light and the distance. The rest is black, including rooms of the base behind a wall or deck.
- Open ocean that the player has seen stays visible. Caves and rooms go dark again when they are out of sight.
- Overlays and the tile panel do not show what is in the dark either.
- The ocean is dim, with faint shafts of light from above.

### Base and rooms

- The base is a cutaway: the outer hull is solid and the front of every room is open to view.
- Rooms are clearly separated compartments stacked on several decks, joined by a lit central ladder shaft.
- Each room's purpose is readable at a glance from its furniture and machines.
- Hulls are thick and navy, with rounded outer corners and clamps at intervals. Rooms have pale frames with cut corners and dark, recessed wall panels. Everything is drawn as flat plates with dark lines, in muted colors with amber and cyan accents.
- The base stands on columns with cast footings that are sunk into the seabed and follow its slopes, with cross braces between them.

### Ocean background

- Several layers of depth: dark rock in front, the base, then fading rock silhouettes and open water
- Life and landmarks at different distances: schools of fish, a huge whale with glowing spots, coral and glowing hydrothermal vents

### Interface

The panels are small, dark, slightly transparent and thinly outlined, with light gray icons and text. They stay at the edges so that the world fills the screen.

| Position | Contents |
| --- | --- |
| Top left | Pause and three speeds, day number and time |
| Top right | Crew count, oxygen, power, pressure, temperature, water and food |
| Left | Column of six icon buttons: hammer, floor plan, chair, gear, flask and medical cross |
| Bottom left | Overlay switches: pressure, oxygen, wires, pipes, heat and vents |

### Suggested by the picture, not confirmed

Do not build these from the picture alone. Zach has not asked for them:

- Pausing and changing the game speed, and a day and time cycle
- A submarine or other vehicle
- A communications dish and a domed control room. A dish would not fit the story as it stands, because no signal gets through the ocean.
- Growing plants for food, a medical bay and gas storage
- Large sea creatures and hydrothermal vents that affect play, instead of being scenery
- What each of the six left-hand buttons opens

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
| Exploration | Diving outside the habitats and underwater stations | Better diving suits, gear, weapons, oxygen capacity, swim speed (speed on the sea floor until people can swim), scanner |
| Maintenance | Every task inside the station | Maintaining, building inside, using stations |

Zach will specify which tools, gear and stations are unlocked. Those in `crew.json` are placeholders until then.

## Open questions

- Which contents can share a tile, and does pressure apply to gases as well as liquids?
- How far does the player's editing range reach, and does it change with zoom or screen size?
- How far can the camera zoom out? The concept picture shows the whole base, while editing is limited to the view around the character.
- What can be customized on the player's character, and does the character have the same needs as the crew? Currently only oxygen and health.
- What happens when a crew member's needs are not met?
- How are skill points earned, and is there a limit per crew member? Currently they come from time spent working, up to a limit.
