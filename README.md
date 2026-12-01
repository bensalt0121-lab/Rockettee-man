# Rocketee Man

A 2D pixel art game made in Unity for my game design class (theme: **Sprite Fly**).
Instead of just flying a plane, you build your own rocket out of cola bottles, crates and a
seat, spray the cola to fly up, dodge meteors and try to reach the Moon.

Made by Ben Xiao, with help from Claude (AI coding assistant).

## Scenes

| Scene | What it is |
| --- | --- |
| `Assets/Scenes/Menu.unity` | Start screen: Play, Character (pick your character and color), Settings (music, sounds, fullscreen, reset progress) |
| `Assets/Scenes/Play.unity` | The game: the yard, the shop, the launch pad and the sky up to the Moon, Mars and the Sun |

Open **Menu** and press Play. (You can also press Play in the Play scene to skip the menu.)
The menu, the shop, the launch pad, the starter parts, the UI and everything in the sky are
made by the scripts when the game starts, so the scenes only hold the level art.

## How to play

1. **Yard (2D platformer):** a simple flat desert yard (32 tiles wide): the shop and the
   launch pad right next to each other in the middle, the cacti on the right. Run with **A/D**,
   jump with **Space**. Walk into the free parts lying around (a seat, 2 colas, 2 crates) to
   pick them up.
2. **Shop:** press **E** at the shop, or **Tab** anywhere in the yard, and click **Buy**.
3. **Build (launch pad):** press **E**. Pick a part in the bar (or keys 1-9), click or drag
   it onto the grid, right click to remove. Big parts fill several cells (the mouse is at their
   middle). Parts must touch the seat (loose ones turn red).
   **Crates are full of spare cola:** every cola with a crate beside it or on top of it gets
   0.4 L more (a green + shows on the cola for each crate).
   (Developer shortcut: while testing in the Unity editor, **B** auto-builds a balanced rocket.)
4. **Fly:** press **F** at the launch pad. The pad's steam pistons throw the rocket up. Hold
   **Space** to spray cola, **A/D** to tilt (let go and the rocket straightens itself),
   **SHIFT** for a Mentos boost (if you bought Mentos).
5. **Meteors:** a hit damages the part it touches and slows you down a little (it doesn't throw
   you around). Small meteors hit at **30 m/s or faster get crushed**: no slow down, but the part
   takes 2 damage (the speed shows "CRUSH SPEED!"). Crates take hits for you; the seat can take
   one hit, the second one is a crash. You can bump into **birds**: feathers fly, no damage.
6. **Radar (bottom left):** shows the meteors, fireballs, junk (and coins) ahead of you. It
   flashes red and beeps when something is right in your way.
7. **Money:** every flight pays $1 per meter + the coins you fly through, plus a one-time bonus
   the first time you pass 10%, 25%, 50% and 75% of the way. After a flight, the results screen
   has quick buttons: **Fly again (F)**, **Build (B)**, **Shop (S)**.
8. **Win:** reach the Moon, then Mars, then the Sun (see Stages).

Other keys: **Esc** pause (volume, back to menu), **R** give up a flight, **F12** twice in the
yard deletes all progress (for testing).

## Stages

Everything works the same in every stage (yard, shop, building, flying), but each trip is longer
and more dangerous, so you need better parts to protect you, your cola and your rocket.

| Stage | Trip | Gravity and money | Danger | You need |
| --- | --- | --- | --- | --- |
| 1 | Earth -> the Moon (1000 m) | normal, x1 money | meteors | crates, metal crates |
| 2 | Moon -> Mars (3000 m) | low gravity, x1.5 money | meteor storm, space junk, **no air** | Oxygen Tanks, Titanium, tanks |
| 3 | Mars -> the Sun (5000 m) | strong gravity, x2.2 money | fireballs, heat, **no air** | Heat Shield, Ice Box, Oxygen Tanks |

No air: the pilot breathes from the seat's little bottle (12 s, +4 s per Space Helmet level)
and from Oxygen Tanks (+15 s each). Run out and you crash. Near the Sun the rocket heats up and
the cola boils away. The yard changes with the stage: grey moon ground with craters and a flag
(low gravity, big jumps, Earth in the sky), then red Mars ground.

## Parts

Cola is measured in litres. A cola sprays 0.3 L every second.

| Part | Size | What it does |
| --- | --- | --- |
| Seat | 1x1 | You sit here. Two hits on the seat = crash |
| Cola / 2L Cola | 1x1 | Engines: 1 L / 2 L of cola (hold Space) |
| Mega Cola (stage 2) | 3x2 | HUGE push, but sprays 8 L every second: feed it with tanks |
| Crate / Metal Crate | 1x1 | Spare cola: colas touching it get +0.4 L. Armor: blocks 1 / 3 hits |
| Cola Tank / 4L Tank | 1x1 | 2 L / 4 L of spare cola for ALL colas once their own bottle is empty |
| Giant Tank (stage 2) | 1x3 | 64 L of spare cola |
| Fin / Wing / Big Wing | 1x1 / 1x1 / 2x2 | Less spinning; wings also give lift (less gravity) |
| Nose Cone / Big Nose Cone | 1x1 / 3x2 | 40% / 60% less air drag |
| Coin Magnet | 1x1 | Pulls coins into the rocket |
| Titanium (stage 2) | 1x1 | Blocks 6 hits, spare cola inside |
| Nitro Engine (stage 2) | 1x1 | All colas push **x1.7** while you spray. Needs a Nitrogen Tank AND a Battery. Only one per rocket |
| Nitrogen Tank / Battery (stage 2) | 1x1 | 12 s of nitrogen / 20 s of electricity for the Nitro Engine |
| Oxygen Tank (stage 2) | 1x1 | +15 s of air |

## Upgrades

| Upgrade | What it does |
| --- | --- |
| Shake It Harder | +17% push per level |
| Bigger Bottles | +22% more cola in colas and tanks per level |
| Bigger Launch Pad | Build grid 5x5 up to 11x11 |
| Lucky Coins / Sponsor Deal | More money from coins / from every meter |
| Better Steering | Faster turning with A/D |
| Bubble Shield | A bubble blocks one hit and comes back; +1 bubble per level (up to 3) |
| Mentos | Bought once, kept forever: 1-3 Mentos per flight. SHIFT = x2 push for 2.5 s, but the cola sprays 1.5 times faster (foam everywhere!) |
| Long Radar | The radar sees 80 m, 120 m, then 170 m ahead |
| Meteor Zapper | A laser on the seat zaps the next meteor in front of you (every 4 s, 2.8 s, 1.8 s) |
| Space Helmet (stage 2) | The seat takes one more hit and you get +4 s of air |
| Tougher Crates (stage 2) | Every crate takes 1 more hit |
| Heat Shield (stage 3) | Heat up 20% slower per level |
| Ice Box (stage 3) | Cola boils away less near the Sun (none at level 3) |

The old Bubble, Heat Shield, Cooler and Mentos blocks took too much room on the grid, so they
became upgrades. If you had any, they turned into upgrade levels.
Parts get a little more expensive for every one you own. All numbers are in
`Assets/Scripts/PartCatalog.cs` and `Assets/Scripts/Stages.cs`; the balance was tested with a
flight simulator. The meteor settings (crush speed, crush damage, slow down) and the launch
pad push are in the Inspector on **Rocketee Game**.

## Dev mode

Menu > Settings > **Dev Mode**, type the dev password and press Enter. In the game press **F10**
(or Pause > Dev Tools): add money, get 10 of every part, max all upgrades, god mode, infinite
cola, and jump to any stage. The password is not stored in plain text in the code.

## Tools menu (Tools > Rocketee Man)

| Menu item | What it does |
| --- | --- |
| **Build Everything** | Builds the whole game into the scenes in one click: Play gets a simple flat yard painted with my sand tiles, bigger cacti and desert decorations, Rocketee Game (settings in the Inspector), the shop, the launch pad, the starter parts and the player, all moved to their spots; Menu gets the Main Menu. Fixes sprite import and the scene list, then saves. Safe to run again. |
| **Build Web Game** | Builds the whole game for the web in one click with the class settings (Company San Domenico School, Product Rocketee Man, Version 1.0, Gzip, Decompression Fallback, scenes Menu + Play) into `Builds/RocketeeMan_BenXiao`, checks it is under 2 GB and opens the folder. Upload that folder to Google Drive. |
| Build and Run Web Game | Same, then opens the game in the browser (localhost) to test it |
| Open Builds Folder | Opens the `Builds` folder |
| Add Yard Objects To Scene | Puts the shop, launch pad and starter parts into the open scene |
| Fix Pixel Art Import | Makes every picture in `Assets/Resources/Sprites` and `Assets/Resources/UI` sharp pixel art again |
| Reset Saved Progress | Deletes money, parts and best height |

Pictures put in `Assets/Resources/Sprites` are set up as pixel art automatically, and pictures
in `Assets/Resources/UI` also get a 6 pixel 9-slice border (windows and buttons).
The build scene list (0 = Menu, 1 = Play) is also set automatically.
Rocketee Game has an **Arrange Yard** checkbox: on = the shop, pad, parts and player are moved
to their spots every start; turn it off to place them by hand.

## Scripts (`Assets/Scripts`)

| Script | What it does |
| --- | --- |
| SceneBoot | Adds the menu or the game when a scene loads |
| MainMenu | Start screen, character picker, settings |
| RocketeeGame | The boss: yard setup, money, saving, switching between yard/shop/build/flight, meteor and launch pad settings |
| YardPlayer | Platformer controls |
| BuildMode | The build grid (big parts too) and Auto Build |
| Rocket / RocketPart | The rocket's physics, spraying, Mentos, nitro, oxygen, bubbles, getting hit |
| FlightDirector | Meteors, fireballs, space junk, coins, clouds, the goal, the Meteor Zapper, end of the flight |
| Meteor | Meteors, fireballs and junk: hits, crushing, zapping |
| Stages | The three stages: distances, gravity, money, dangers and how each one looks |
| Scenery | Sky gradient, stars, glowing sun, growing Moon, planets, three parallax background layers, birds (you can bump them)/balloons/planes/satellites/UFO, tumbleweeds |
| YardBuilder | Makes the simple flat yard with my tiles, bigger cacti, decorations, where things go |
| LaunchPad / ShopStand | The launch pad (steam launch) and the shop (stands on the ground) |
| GameUI / UIKit / PixelButton | Everything on screen in the pixel-art style: windows, buttons, meters, radar |
| Effects | Cola spray, Mentos foam, nitrogen, feathers, steam, sparks |
| PartCatalog / GameSave / Settings | Part numbers, saved progress, menu settings |
| MusicPlayer / Sfx | One long chill song on repeat, realistic sound effects (plus wind when flying fast) |

## Credits

Art and sounds are from free online packs (mostly Kenney, CC0) plus pixel art drawn for this
project; the full list is in `Assets/Resources/CREDITS.txt`.
My own art: the sand tiles and the cacti.
