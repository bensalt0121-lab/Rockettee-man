# Rocketee Man

A 2D game made in Unity for my game design class (theme: **Sprite Fly**).
You build your own rocket out of cola bottles, tanks and engines, then fly it from the Earth
up into space, past Mars and all the way to the Sun, dodging meteors on the way.

Made by Ben Xiao, with help from Claude (AI coding assistant).

## Scenes

| Scene | What it is |
| --- | --- |
| `Assets/Scenes/Menu.unity` | Start screen: Play / Continue, Character & Skin, Settings, Credits, Quit |
| `Assets/Scenes/Play.unity` | The game: the yard on Earth and the whole sky up to the Sun |
| `Assets/Scenes/ObstacleDemo.unity` | For the class video: the rocket in space with meteors and fireballs of different sizes moving in different directions (press Play and record) |

Open **Menu** and press Play (or press Play in the Play scene to skip the menu). Everything
(the factory, the UI, the sky, the meteors) is made by the scripts when the game starts.

## The trip (one long climb)

| Height | What happens |
| --- | --- |
| 0 m | The yard on Earth (evening light, street lamps) |
| 4,000 m | No more air: the pilot needs oxygen (seat 20 s + Oxygen Tanks 60 s each) |
| 10,000 m | **Space**: meteors from here on (use the radar!) |
| 20,000 m | You fly past **Mars** |
| 60,000 m | It gets hot: fuel boils, the rocket can overheat |
| 100,000 m | **The Sun**: you win (and you can keep playing) |

## How to play

1. **Yard:** run with **A/D**, jump with **Space**. You start with nothing: pick up the seat
   and the two colas lying right next to the launch pad. The **guide** on the left (H hides it)
   walks you through your first flight step by step, with an arrow showing where to go, and
   always lists the keys for what you are doing. (If you ever have no seat, the factory sells one.)
2. **Factory (E, or Tab anywhere):** order parts and upgrades. Orders are not instant: the
   factory makes one thing at a time, then it rides out on the **conveyor belt** (it bends down
   at 135 degrees like a baggage belt). **Move the mouse over a box** to collect it.
3. **Research (Factory > Research tab):** a tech tree. Every research needs the one before it
   AND a best height (for example 2L Bottles and Tanks need 1,000 m, Rocket Fuel needs 2,000 m).
   Research costs money and takes time; it keeps going while you fly.
4. **Build (E at the launch pad):** place parts on the grid (5 wide x 8 tall; the **Big
   Hangar** upgrade, $1000, makes it 7 wide and 60 tall). Rockets can't get wider, so build
   them tall (thin rockets also have less air drag). W/S or the mouse wheel scrolls.
   **Pipe tool (P):** click a tank, then an engine, to connect them. Engines use their own
   bottle first, then the tanks piped to them. Fuel engines have no bottle: they need a tank.
5. **Fly (F at the pad):** hold **Space** to fire, **A/D** to tilt, **SHIFT** for Mentos.
   **M** opens the space map (zoom with the mouse wheel, drag to move).
   - **Coin combo:** grab coins one after the other (within 2.5 s) for x2, x3 ... up to x5
     money. Coins come in rows, columns and slanted lines.
   - **Fizz refills:** glowing green colas a bit off to the side (below space). Steer into one
     and every engine and tank gets 15% of its fuel back.
   - **Space gems:** blue gems above 10 km, worth $25+ each, floating between the meteors.
   - **Autopilot (after its research):** **P** turns it on. It fires for you, keeps the nose up
     and dodges the meteors it can see (farther with a radar). A/D still work.
6. **Money:** $0.30 for every meter + coins + a bonus the first time you pass a height.
   Upgrades are expensive: it is a long climb.
7. **Fishing (far left of the yard):** stand on the dock and press **E**. Wait for the splash
   and the "!", then press **Space** quickly (too early and the fish swims away). Five kinds of
   fish, from the Sardine ($2) to the rare Golden Fizzfish ($80). The **Better Fishing Rod**
   upgrade makes bites faster and rare fish more common. A/D or E stops. Fishing pays less than
   flying, but it is something to do while the factory and the research are working.
8. **People and quests:** four people walk around the yard. A "!" over someone means they have
   a quest or a reward. **E** to talk.

   | Who | Where | Quests |
   | --- | --- | --- |
   | Fizzy Fran (scientist) | left of the factory | fly higher: 100 m up to 50,000 m |
   | Captain Fizz (fisherman) | next to the pond | catch fish, the rare ones, every kind (he keeps your fish log) |
   | Professor Pop (coin collector) | right of the pad | coins in one flight, combos, flights, zapped meteors |
   | Mechanic Max (mechanic) | far right | researches and bigger rockets, then rocket tips |

   Goals count everything you already did. After the tutorial the guide shows the quest you
   are closest to.
9. **Research Labs:** Research Lab (x1.5), Big Lab (x2.5) and Quantum Lab (x4) make every
   research faster; **Faster Machines** makes the factory 1.6x faster. Times on the screen are
   real seconds.

Other keys: **Esc** pause (volume, lights, screen shake, reset all progress, main menu),
**R** give up a flight.

## Physics (simple, but like the real world)

- **Weight:** every part weighs something, and so does the fuel (cola 0.5 kg per litre,
  rocket fuel 0.8 kg). A full rocket starts slow and gets faster as it burns its fuel.
- **Push:** each engine pushes from its nozzle along the rocket. Mentos: +50% push for 3 s.
- **Gravity** always pulls down: 7 m/s2 on the ground (a bit lighter than the real 9.81, so the
  first flights are not too hard), weaker higher up (never below 30%).
- **Air drag** = speed squared x how wide the rocket is to the air x nose shape x how thick the
  air is. The air halves about every 2,800 m, so you go faster and faster as you climb.
  Flying sideways is slow (more drag). Fins turn the rocket into the wind like an arrow.
- Typical speeds: 20-150 m/s in the air, several hundred m/s in space.

## Meteors

- Made with a **noise map**: space is cut into 400 x 400 m squares; in each one a Perlin noise
  value is read every 20 m and scaled to 0..1. Every spot where the value is **0.05 or less**
  gets a meteor, so meteors come in clusters with lots of empty space in between.
- Every meteor has a **random size**, moves in a **random direction** and spins.
- Only meteors near the camera are drawn (no lag); the **radar** shows the far ones.
- When you fly fast: **space dust** (tiny rocks) and **groups of meteors** ahead (radar!).
- Bigger rocks hit harder and slow you down more. Small rocks at 150 m/s or faster get crushed.

## Parts (unlocked by research)

| Part | What it does |
| --- | --- |
| Seat, Cola | You start with these |
| Crate / Metal Crate / Titanium | Armor: 1 / 3 / 6 hits |
| Fin, Wing, Big Wing | Steadier flight, wings add lift in the air |
| Nose Cone, Big Nose Cone | Less air drag (put it on top) |
| 2L Cola | Bigger cola engine |
| Cola Tank, Big Cola Tank | 4 L / 10 L of cola for the colas piped to them |
| Fuel Engine, Fuel Tank, Big Fuel Tank, Giant Tank | Real rocket engines and rocket fuel (6 / 16 / 64 L) |
| Mega Engine (3x2) | Huge push, uses 3 L of rocket fuel per second |
| Nitro Engine + Nitrogen Tank + Battery | All engines push x1.7 while you fire |
| Oxygen Tank | +60 s of air above 4,000 m |
| Coin Magnet | Pulls coins in |

Upgrades: Shake It Harder (push), Bigger Bottles (fuel), Big Hangar, Better Steering, Lucky
Coins, Sponsor Deal, Space Helmet, Tougher Crates, Bubble Shield, Mentos, Long Radar, Meteor
Zapper, Heat Shield, Ice Box. All numbers are in `Assets/Scripts/Data/PartCatalog.cs`,
`Research.cs` and `World.cs`; the balance was tested with a flight simulator.

## Lights and looks

- 2D lights (URP): warm evening light in the yard that turns blue in space, glowing street
  lamps, factory windows, blinking launch pad lights, rocket engine flames that light up the
  rocket, fireballs, Mars and the Sun.
- Post processing: Bloom (glow), a soft vignette and a bit more color.
- Settings > Lights & glow turns them off on slow computers.
- The UI is a smooth cartoon style; the game world is pixel art.

## Sound

All sound effects are real recordings (CC0). To make them feel better:
- every sound plays a tiny bit higher or lower each time, and some have variants (three coin
  clinks, four footsteps) picked at random, so nothing sounds robotic
- a mix table keeps loud and quiet sounds balanced; the same sound can't pile up
- sounds are panned left or right to where they happen on the screen
- the rocket's engines roar higher and louder the harder they push, with a deep rumble under
  real engines and an ignition blast when you start firing
- in thin air and space everything gets muffled (you only hear your rocket through the seat)
- footsteps and a landing thud in the yard, a soft tick when the mouse goes over a button

## Music

The music box in the bottom right corner switches songs (< >). Put your own songs (.ogg, .mp3
or .wav) in `Assets/Resources/Music`; they play sorted by name (a number at the start sets the
order). Now: five happy Kevin MacLeod songs (CC BY 4.0, credited in CREDITS.txt): Monkeys
Spinning Monkeys, Sneaky Snitch, Fluffing a Duck, Carefree, Pixel Peeker Polka (faster).

## Dev mode (and the teacher demo)

Menu > Settings > **Dev Mode**, type the dev password, press Enter. In the game:
- **F10** dev tools: money, research everything, parts, max upgrades, finish orders now,
  god mode, infinite fuel, teleport to 4 / 10 / 20 / 95 km, log groups on/off.
- **F7** debug mode: every script with its tests (see below).
- **F9** dev info: FPS, height, speed, mass, thrust, drag, gravity, air, how many meteors are
  made and drawn, the noise map settings.
- **F8 TEACHER DEMO:** the rocket floats in space and meteors of different sizes move around it
  in different directions (for the "obstacles of different sizes moving in different
  directions" video). F8 or Esc stops it.
- Debug messages are sorted into groups (Physics, Meteors, Factory, Research, Flight) that can
  be turned on and off in the dev tools.

**F7 DEBUG MODE:** an inventory of the whole game with an experiment view.
- Left: scrolling cards in two tabs. SCRIPTS = every script in groups like the folders (Core, Data,
  Rocket, Flight, World, Build, UI). OBJECTS = every rocket part and every thing in the world
  (factory, conveyor, launch pad, meteor, fireball, space dust, coin, bird, Mars, the Sun, ...).
  Dot: green = tests passed, red = something failed, grey = not run yet.
- Right: the experiment view of the card you click: HOW IT WORKS, LIVE values (update by
  themselves, also while flying), TESTS (RUN TESTS shows PASS / FAIL and why) in a scrolling box,
  and EXPERIMENT buttons (for example: make a part in the factory and watch the conveyor, light
  previews, sounds, effects, the meteor demo).
- RUN ALL TESTS checks everything and shows the total. The tests never change your real save.
  The tests are in `Assets/Scripts/Debug/ScriptTests.cs` and `ObjectTests.cs`.

**Recording the 5-10 second video:** the easiest way: open `Assets/Scenes/ObstacleDemo.unity` and
press Play (no dev mode needed). Or in the game: Dev Mode on, press **F8**. Then record the Game view with **Windows + Alt + R** (Xbox Game
Bar; press it again to stop, the video goes to Videos/Captures) or with Unity's Recorder.

## Tools menu (Tools > Rocketee Man)

| Menu item | What it does |
| --- | --- |
| **Build Everything** | Builds the game into the scenes: the big flat yard with my sand tiles, the factory with its conveyor, the launch pad, the starter parts, the player, the decorations and lamps; the Main Menu in the Menu scene. Safe to run again. |
| **Build Web Game** | Builds the web version with the class settings into `Builds/RocketeeMan_BenXiao` |
| Build and Run Web Game | Same, then opens it in the browser |
| Open Builds Folder | Opens the `Builds` folder |
| Add Yard Objects To Scene | Puts the factory, launch pad and starter parts in the open scene |
| Fix Pixel Art Import | Imports the pictures again with the right settings |
| Reset Saved Progress | Deletes all progress |

## Project folders

| Folder | What is in it |
| --- | --- |
| `Assets/Scenes` | **Menu** (start here), **Play** (the game), **ObstacleDemo** (the class video). `Old/` has my first test scene. |
| `Assets/Scripts` | All the code, in folders by topic (see below) |
| `Assets/Resources` | Everything the code loads by name: `Sprites` (pixel art), `UI` (buttons, panels, icons, font), `Audio` (sound effects), `Music` (the 5 songs), `CREDITS.txt`, `characters.txt` |
| `Assets/Art` | My own art: `Cacti`, `Sand Tiles`, the `Tile Palette` with the tiles I paint the ground with, and `Materials` |
| `Assets/Settings` | URP 2D render settings, the post-processing volume and the input actions |
| `Packages`, `ProjectSettings` | Unity packages and project settings |

Unity makes `Library`, `Temp`, `Logs`, `UserSettings`, the `.csproj` / `.sln` files and the
Unity Version Control (`.plastic`) files by itself; they are ignored by Git.

## Scripts (`Assets/Scripts`)

| Folder | Scripts |
| --- | --- |
| Core | RocketeeGame (the boss), GameSave, Settings, SceneBoot, Sfx (sound mixing), MusicPlayer, SpriteLib, DevLog |
| Data | World (heights, gravity, air, colors), PartCatalog (parts, upgrades), Research (tech tree), Quests (the people and their quests) |
| Rocket | Rocket (physics, fuel, pipes, oxygen, heat), RocketPart |
| Flight | FlightDirector (one flight), MeteorField (noise map meteors), Meteor, SkyCoin |
| World | Scenery (sky, layers, clouds, Mars, Sun, birds), Lighting, YardBuilder, YardGround, Factory, Conveyor, LaunchPad, PartPickup, YardPlayer, Interactable, CameraRig, Effects, FishingPond (+ the fish), YardNpc (the people), FloatText |
| Build | BuildMode (grid, pipe tool) |
| UI | GameUI, GuidePanel (tutorial + keys), TalkPanel (talking to people), HudPanel (radar, mini map), BuildPanel, FactoryPanel (shop + tech tree), MapView, MusicWidget, MainMenu, UIKit, UIButtonFx |
| Debug | DebugMode (the F7 inventory + experiment view), ScriptTests (every script), ObjectTests (every part and world object) |
| Demo | ObstacleDemo (the class video scene: obstacles of different sizes moving in different directions) |

## Working on two computers (Git)

`.gitattributes` makes Git keep every text file with the same (LF) line endings on Windows and
Mac. Without it, Git on Windows turned Unity's files into Windows line endings, so after every
play the scenes and .meta files looked "changed" on the other computer and caused merges.
To keep it calm:

1. **Pull** before you open Unity.
2. Don't have the project open on both computers at the same time.
3. When you are done, save (Ctrl+S) and close Unity, then **commit and push everything**,
   including the `.meta` files.

The decorations and the conveyor belt picture are made again every time you play, so they are
no longer saved in the Play scene (Build Everything still shows them in the Scene view). Before,
each Build Everything gave them new IDs and changed thousands of lines in `Play.unity`.

## Credits

Art and sounds are from free online packs (Kenney and OpenGameArt, CC0) plus pixel art drawn
for this project; the full list is in `Assets/Resources/CREDITS.txt`.
My own art: the sand tiles and the cacti (in `Assets/Art`).
