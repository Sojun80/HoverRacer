# Hover Racer

A futuristic hover racing game for Windows, made with Godot 4.8 and C#. Seven tracks (Oval, Figure 8,
Riviera Keys, Midnight Skyway, Icefall Pass, Redbark Hollow, Rustfall Waste City and the test track Pipe Oval), eighteen cars, time trials with ghosts, races against AI
drivers, and network races for up to eight PCs.

Working on it with Claude Code? It reads [CLAUDE.md](CLAUDE.md) by itself. How the work is shared is in
[tools/WORKFLOW.md](tools/WORKFLOW.md), and what's open is in [OPEN-WORK.md](OPEN-WORK.md).

## One-time setup on Windows

1. **Install Git for Windows** from https://git-scm.com/download/win. It brings Git Bash, which
   `tools/build.sh` needs.
2. **Install the .NET 10 SDK.** Godot 4.8 needs .NET 10 for C#.
   Go to https://dotnet.microsoft.com/download, pick .NET 10.0, and run the
   "SDK x64" Windows installer. To check it worked, open a new Command Prompt
   and type `dotnet --version`. It should print a number starting with 10.
3. **Download Godot 4.8, the .NET version.** On
   https://godotengine.org/download/windows choose **Godot Engine - .NET**
   (x86_64). The Steam, itch.io and Epic versions have no C# support, so don't
   use those.
4. **Unzip Godot** into `C:\Godot\`, where `tools/build.sh` looks for it. Keep the `GodotSharp`
   folder next to the `.exe`. There's no installer; you just run
   `Godot_v4.8-stable_mono_win64.exe`.
5. **Get the project:** `git clone https://github.com/Sojun80/HoverRacer.git`
6. In Godot's Project Manager, click **Import**, pick the `project.godot` file
   in that folder, then **Import & Edit**. The first time takes a while, because Godot
   prepares the sounds.
7. Click the **Build** button (hammer icon, top right). The first build takes
   a minute because it downloads Godot's C# packages.
8. Press **F5** (or the Play arrow, top right) to drive.

Any code editor works: VS Code with the C# Dev Kit, JetBrains Rider, or Visual Studio 2026
(Visual Studio 2022 stops at .NET 9, so it can't build Godot 4.8 C# projects).

## Build from the command line

In Git Bash, from the project folder:

    tools/build.sh --check-only     compile, start the game once with no window, and look for errors
    tools/build.sh                  the same, then the Windows zip in dist/

The zip also needs Godot's export templates, once: in the editor, **Editor > Manage Export Templates >
Download and Install**. If Godot is somewhere else, say where first:
`export GODOT="/d/Tools/Godot/Godot_v4.8-stable_mono_win64_console.exe"` (the `_console` one).

## Main menu

The game opens on the main menu. **Time trial** leads to the track list:
1 Oval, 2 Figure 8, 3 Riviera Keys, 4 Midnight Skyway, 5 Icefall Pass, 6 Redbark Hollow, 7 Rustfall Waste City, 8 Pipe Oval. **Race** is you against AI
racers on this PC, and **Network race** is up to eight people on their own PCs, with AI racers if the
host wants them (how to join is in `tools/release/README.txt`). Under **Developer**, **Test space** is the open
floor with pillars and turn poles. Move with the arrow keys, D-pad or left
stick (one push is one step, and holding it keeps stepping at a calm pace); pick with Enter, Space or A; go back with Esc or B; the mouse works
too. In a race, Esc, P or Start pauses and opens a menu with Resume,
Restart, Choose track and Main menu. The track list and pause menu show your
best lap on each track, which is kept when you quit.

## Start countdown

Every time trial and race starts with GET READY for a second, then three red lights
over the start line (and a big 3, 2, 1 on screen), then all green for GO. The craft
hovers on the line and can't move until GO, and the lap clock starts at GO.
Restarting (R, or Restart in the pause menu) leaves out GET READY. The test space
has no countdown. Timings are in `[start]` in craft.cfg.

**Timed start:** you start with 30% energy. Press the gas between 2 and 1 and keep it
down until green for more: 30% at exactly 1.5 seconds before GO, 5% less for each tenth
of a second you're off, and nothing outside 2 to 1. The screen shows what the press was
worth. Only the first press counts, and letting go before green loses it. If the gas was
already down when the countdown began, let go of it before 2 and you still have your press.
AI racers time theirs too: about 24 to 29% on Hard, 17 to 27% on Medium, 6 to 24% on Easy.
In a network race each PC judges its own driver. `src/race/StartBoost.cs`.

A map you haven't driven yet gets ready behind a loading screen first (`src/Main.Loading.cs`): it's built, looked
at once all round the track, and run until it's smooth. The countdown starts when the loading screen goes. In a
network race everyone waits on the line for the last PC to finish loading.

## Lap number

The lap you're on is the big number at the top right, above the times. It swells
and turns yellow for a moment each time you cross the line. A lit board over the
start line shows the lap you're about to start: it's dark on your first lap until
you're nearly round, then reads LAP 2, LAP 3 and so on. Restarting goes back to 1.

## Alternate route laps

In a race, everyone has to take the track's alternate route a set number of times. **ALT LAPS**, beside LAPS, sets
it: from 1 to one less than the laps. The host's number counts for everyone in a network race. The oval, the
figure 8 and a race of one lap have none, and neither does a time trial.

- **ALT 0/1** under the times counts them, with a checkmark when you're done. Any lap will do.
- Once the laps left are only just enough, each one has to go that way. The game says so as the lap starts, and
  again about 6 seconds before the fork, with the side to keep to.
- Skip it on such a lap and the lap doesn't count: the lap number stays and you drive it again while the race
  clock runs on. Until you cross the line you're placed as if you had stopped at the fork.
- It's counted from halfway along the alternate route, if you were on its first half too. Being put back on the
  road doesn't lose it. AI racers follow the same rule.

The rule is in `src/race/LapTimer.Alternate.cs`, the messages in `src/ui/AlternatePrompt.cs`.

## Cars

Pick your car on the **CAR** row, on the title screen or the track list: left and right, on
keyboard or controller. It's remembered. Each car has its own best times and ghosts.

- **Swift:** light. Quickest off the line and sharpest in turns, and it swaps slides fast. It has
  the lowest top speed, small slide boosts, and a wall hit costs most of its extra speed.
- **Kestrel:** light, with two prongs. Its first slide boost comes early and gives a sharp exit, so let go on orange
  and set up the next turn. A wall hit costs a good part of its extra speed.
- **Kingfisher:** the all-rounder.
- **Osprey:** on the heavy side, with one big engine. Its first slide boost takes longer to earn, but it holds its speed in
  long slides and the second boost is a big one. Commit early and wait for pink.
- **Condor:** heavy, with big engines. Slow to get going and it turns wide, then it has the highest
  top speed and the biggest slide boosts. It carries on better over sand and rough ground, keeps
  most of its extra speed after a wall, and knocks lighter cars aside.
- **Magpie O:** a turbine raised over a flat deck. Quick off the line, with a short, strong energy boost: save it for an exit.
- **Magpie U:** a wide, flat engine slung underneath. It brakes late and swaps slides fast, but earns little from a long one.
- **Magpie X2:** two big turbines. Heavy: slow to turn, good over sand and rough ground, and it keeps most of its extra
  speed after a wall.
- **Lyrebird:** two rings round a slim body. It holds a clean line at speed and its energy boost lasts longest, but
  its slide boosts are small.
- **Magpie:** the sidecar, one engine beside a small cabin. Light and lively to steer, and a wall hit costs most of its extra speed.
- **Magpie Offset:** the sidecar with a small booster on the other side. Smooth slides, and the second boost comes early.

- **Chickadee** has a sky-blue bubble body and daisy badges. Quick starts and sharp turns make up for a lower top speed.
- **Flamingo** has twin stripes and heart-shaped exhausts with pink flames. Balanced steering and acceleration with a little more braking bite.
- **Starling** has violet wings and three turbines with glowing star rings. Turn in early and give it a long straight to reach top speed.

- **Twinkle**, **Butterfly** and **Moon Bunny** share Starling's handling. Twinkle has swept fins and three small stars, Butterfly has petal wings and a single star, and Moon Bunny has ear fins and a fluffy tail between twin stars.
- **Ladybug** drives like Chickadee with a spotted cherry-red shell, pink-tipped antennae and lashes on the headlights.

Each variant has its own CAR selection and time trial ghosts. Tuning changes to Starling or Chickadee also apply to their variants.

`tuning/craft.cfg` holds the Kingfisher's handling. The other thirteen base cars start from the same numbers and
change what's in their own sections at the end, such as `[light.drive]` and `[osprey.boost]`.

To add a car: a line in `src/vehicle/CarProfile.cs`, a body in `src/vehicle/CarHulls.cs`, `RaptorHulls.cs` or `FlightHulls*.cs` (built from
the pieces in `HullKit.cs`), an engine from `src/audio/EngineBrand.cs`, and its sections in craft.cfg.
Every car on the track has its own `HoverCraft.Profile`; `CarProfile.Current` is only what's picked
in the menu. In a race, `Entrant.Car` says which car each racer drives.

## Best lap ghost

Once you've done a lap, a see-through gold copy of your best one starts each lap
with you. Beat it and the new lap is the ghost from then on. On the first lap,
from the countdown, it replays your best first lap instead, because a flying lap
would be gone before you got moving. It takes whichever route that lap took.

You can't touch it, and it fades out when it's on top of you or right in front of
the camera. Switch it off with **Ghost** on the track list or the pause menu; laps
are still recorded while it's off.

Best times and ghosts are kept between runs, one file per track
and car, in
`%APPDATA%\Godot\app_userdata\Hover Racer\ghosts` on Windows. Delete a track's
file to start it fresh. If a track's shape changes in a new version of the game,
its old best and ghost are left out and it starts fresh too.

## The finish

Cross the line for the last time and the race is over for you: the results come up, and your car drives
itself on round the track behind them. The others can't bump it. In a network race the rest carry on until
everyone is home.

## AI racers
Races can be filled up with AI racers: Vesper, Rook, Juno, Pike, Tansy, Brick and Dot, each with its own
colour and habits (Rook covers the line, Pike makes more mistakes, Tansy likes the alternate route). Each new grid rotates through the 18 cars, with no repeats among AI racers or matches with your car.
RACE AGAIN on one PC keeps the cars it had. Who is quick and who is slow stays the same whichever car they get.
They use the same controls and the same cars as you, energy boost included, and get no extra speed.

- **Easy:** gentle corners, no energy boost, waits for you.
- **Medium:** about 61 to 70 seconds a lap on Riviera Keys, from the best racer to the slowest.
- **Hard:** about 57 to 66 seconds.

Mild catch-up keeps the pack near: racers well ahead of you ease off, ones well behind push a little. With
two people racing, half the field keeps company with whoever is in front and half with whoever is behind.
Pace, mistakes and catch-up are in `src/ai/AiRoster.cs`; catch-up is one switch when a race is set up.

## Put back on the road in a race

Leave the road for good, get stuck, or ask for it (R, or Put me back on the road in the pause menu), and your car comes
back stopped, a little behind where it left the road (the last checkpoint on the oval, the figure 8 and Midnight Skyway).
It comes back as a ghost: see-through, pale and blinking. Nobody can bump a ghost, a ghost can't bump anyone, and AI racers
drive as if it weren't there. It turns solid at 216 km/h (less where the road is slower), once there's room round it,
or after 8 seconds if it never gets that fast. AI racers and people on other PCs get the same. The standing start is
the whole penalty: about 2 to 3 seconds on the three open tracks, 3 to 12 on the others. `src/race/Comeback.cs`
has the rules, `src/vehicle/HoverCraft.Ghost.cs` the look. The gold ghost in time trial is another thing: your best lap.

## Wrong way

Drive back down a track for about a second (or sit pointing back along it) and a
flashing WRONG WAY appears; it goes as soon as you head the right way again.
It follows whichever road you're on, alternate route included, and ignores
drifts, spins and reversing with the nose pointing the right way. Driving
backward over the start line or a checkpoint never counts. Not in the test space.

## Controls

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Throttle (brakes first if rolling backward) | W or Up | Right trigger |
| Brake, then reverse | S or Down | Left trigger |
| Steer | A D or Left Right | Left stick |
| Drift (hold while steering) | Space or Shift | LB or RB |
| Energy boost (hold) | Ctrl or Enter | A |
| Mark this spot (saves a small zip for a bug report) | F9 | Right stick press |
| Top speed up / down 10 km/h | = / - | D-pad up / down |
| Top speed back to craft.cfg | 0 | D-pad left |
| Restart (on a track: back to the start line) | R | Back / View |
| Pause menu (resume, restart, choose track, main menu) | Esc or P | Start / Menu |
| Quick switch: oval / figure 8 / Riviera Keys / Midnight Skyway / Icefall Pass / Redbark Hollow / Rustfall Waste City / Pipe Oval (same numbers as the menu) | 1 / 2 / 3 / 4 / 5 / 6 / 7 / 8, or Tab to cycle | Y to cycle |
| Quick switch: test space | ` (the key left of 1) | |
| Reload tuning | T | |
| Rear-view mirror on / off | M | |
| Switch the car's engine sound | E | D-pad right |
| Hide help | H | |

## Icefall Pass: ice and bobsled runs

Slick ice (`AddIce` in `TrackDefinitions.IcefallPass.cs`) works like the puddles and drifted sand
on Riviera Keys: the pads hold less there. An ice run is a stretch of track with a flat icy floor
and walls that curl up at a constant radius. In a track's definition, `.Tube(s, floor, left, right)`
sets the floor's half width and how far each wall curls in degrees, `s` metres into the track; the
shape blends between those lines, and 0 degrees both sides is ordinary road.

- The faster the car takes a bend, the higher it rides up the outside wall. Slow down and it
  comes back to the floor. Steering in keeps it lower, which is the shorter line.
- An outside wall past 90 degrees (110 or so) holds a car whatever it does. Keep it up until about
  25 m after the bend. Gravity stays straight down: a run doesn't hold a car upside down.
- On Icefall Pass the Chute and the Bowl are open at the top (`OpenRuns`, and walls of only 100 and
  96 degrees), so a mistake throws you out. Steer into the bend and the ice holds you at any speed.
  Steer or slide up the wall, or boost without steering in, and you fly off, land in the snow and are put
  back near where you left. `run_let_go` says how far the ice lets go of a car that steers up the wall.
  The cave still holds you, since its walls are the tunnel, but its last bend outside can throw you.
- The numbers are `ice_*` and `run_*` under `[surface]` and `run_tilt` under `[camera]`.
- The code: `src/track/TrackTube.cs` (shape), `src/track/IceRun.cs` (what the car touches),
  `src/vehicle/HoverCraft.Ice.cs` (how the car drives on it), `src/track/snow/` (how it looks).
- The ski resort is on the hill inside the lap: three groomed runs with skiers and chairlifts, a hotel over the
  village, a ski jump, lodges, an ice rink and chalets. It's all in `SnowResort.cs`, placed by x and z on the map, so
  check it again if the road moves. The hill itself is `RaiseSkiHill` in `SnowTerrain.cs`; it stays 45 m clear of any road.
- Houses, hotel, church, people, lanterns, fences, flags and lifts are built from rounded parts (`src/detail/SmoothShape.cs`)
  and drawn with one shader (`CraftedLook.cs`): wood, stone, thick snow, windows that look into a room, people who move.
  The models are in `AlpineHouses.cs`, `AlpineParts.cs`, `WinterPeople.cs` and `WinterThings.cs` in `src/track/snow/`. Each
  has a full version for close by and a simple one for further off, and DETAIL sets how far the full ones reach
  (`CraftedCrowd.cs`; at PLAIN there are only simple ones). The `MODELS` test scene takes a picture of any of them alone.

Parts of Icefall Pass that other tracks can take over later:

- **Snow banked up to the road** (`TrackPath.SideBanks`, `src/track/SideBank.cs`): no wall, and the snow lies level with
  the road's edge, so a car that ran wide can steer back on. The snow is slow, so it still costs time. A trial on the
  outside of the first hairpin only.
- **Ramps behind a wall** (`TrackPath.WallRamps`, `src/track/snow/WallRamps.cs`): packed snow up the back of a wall to just over
  its top, with blue arrows, so a car caught outside can drive up it and jump back on. From the road the wall is as high
  as ever. Round the second hairpin so far; trees and rocks keep off it.
- **Out of bounds** (`src/track/snow/SnowBounds.cs`): a line fixed on the map, 50 m past the edge of the nearest road, 62 m
  on the lake and 30 m round the two hairpins (`Snowfields.Tight`). Everything between the two routes is in.
- **The crevasse** under the jump is in as well: fall short and you can look around down there, and drive out at its low end
  on to the first hairpin. It gains nothing, because your place in the lap stands still meanwhile. AI cars are put back.
- **No cutting across** (`Snowfields.Ridges`, `TrackPath.TightGates`): a ridge with rocks and trees between the two legs of
  a tight bend, and a checkpoint in the middle of it that has to be passed within 14 m of the road on the inside.
  Clipping the inside is fine.
- **The fork** (`TrackPath.ForkSigns`, `src/track/ForkSigns.cs`): arrows on the road, blue for the lake and green for the
  cave, and a tall solid divider with a round nose. A car heading straight at its nose is eased over to one side.
- **Where the two roads part and meet** (`src/track/RoadJoin.cs`): marks, wheel lines and snow run on from one road to
  the other. `SnowDrifts.cs` blows snow over every spot where tarmac turns into ice.
  With `TrackPath.OpenMeet` there are no walls where they meet, so a car that slid off the cave road just drives on to the main one.
- **The lake bend:** easy at first, then sharp (`m.LakeTurn`). If you change it, cut the straights before and after it so
  that its end stays where it is, or the cave and the rest of the lap move.

**Roadside snow** (`src/track/snow/SnowBanks.cs`). Cross the low striped curb and aim about 4 m past the edge
for a jump off a rounded plow pile. Try the left side of the village straight first. The snowmen standing beside
the piles burst like the walking ones below when a car runs into them, at the same cost.

**Walking snowmen** (`src/track/snow/Snowmen.cs`) waddle across the village straight and the frozen lake, with a yellow sign
150 m before each spot. Hitting one costs 25% of your speed (several at once 35% at most: `snowman_cost` and `snowman_most`
in `tuning/craft.cfg`), with a thump, a short shake (`hit_shake`) and snow over your screen for about three seconds
(`src/ui/SnowOnScreen.cs`). The ones in knitted hats beside the road do the same, and a new one comes up after 12 seconds. They are all obstacles (`src/race/Obstacles.cs`): in a race when OBSTACLES is on in the race
menu, never in a time trial, unless DEBUG MODE is on (main menu under DEVELOPER, or the pause menu). The cave route has no walking ones.

**Skiers and snowmobiles** (`src/track/snow/FlyOver.cs`) jump over the road, over and over: seven skiers on the climb before
the first hairpin, five snowmobiles on the straight after the frozen lake. They are only for show, in every mode, and touch nothing: they
pass about 10 m over the road, at places where a car stays down on it. Where, how many and from which side: `Snowfields.Jumps` in
`TrackDefinitions.IcefallPass.cs`. Their snow ramps are solid, and stand 10 m off the road's edge. The `FLYERS` test scene
tells how high they pass and whether anything is in their way.

## Pipe Oval: driving upside down

A test track: a long oval with a pipe on each straight. At speed the pipe holds the car to its wall, so you can steer up the side,
over the ceiling and down again, and the view rolls over with you. A bright amber stripe marks the bottom, arrows on the walls
point down to it, and the ceiling's lane is blue. The first pipe has boost pads along the ceiling, the second has them a quarter
turn apart, all the way round. Below about 100 km/h the car slides round the wall to the bottom, right way up; it never drops off.

The end comes with a countdown: three red bands round the pipe 300 m before it, two at 200 m, one at 100 m. Then the pipe splits
high on the right and unrolls to the left into one wide flat road, which narrows to the road's own width. Nothing steers the car
down: straight on stays straight on along the piece of wall you're on, and from the ceiling you come out at the left. Drive over
the edge and you fall; the car and the view roll upright on the way down. The numbers are `pipe_hold_speed` and `pipe_hold` under
`[surface]` and `pipe_roll` under `[camera]` in `craft.cfg`. AI racers keep to the lower part of the pipes for now.

## Rustfall Waste City: heavy machines and steel bowls

6.0 km in the rain round a flooded scrap city, from 90 m on top of the slag heap to 38 m down in the pit, and under its own road once.
The signs say how hard a turn is: one yellow arrow is easy, two orange are tight, three red with BRAKE boards mean brake.
There are rails where there is something to hit or a long drop, and open ground elsewhere. Metres along the main route:

| Metres | What |
|---|---|
| 0 | the start yard, under the swinging arm of a dragline |
| 210 to 440 | an easy right, with a short cut through the stacks of cars |
| 490 | between the wheels of a giant truck |
| 650 | jump 1 over the slag trench, then beside a running conveyor |
| 850 | the fork: right for **Furnace Road**, the alternate route, narrow and between the furnaces. It is about 4 s quicker |
| 1,080 to 1,290 | up the slag heap to a hairpin at the top. The short cut goes straight across |
| 1,780 to 1,880 | the bridge over the way out of the pit |
| 1,920 to 2,700 | the pit: a steel bowl nearly all the way round, down 35 m, and out under the bridge |
| 2,830 to 2,930 | through the shredder hall, then brake for a right over the water |
| 3,270 | jump 2, 10 m down off the terrace |
| 3,510 to 3,640 | the cut-open tank, a second bowl |
| 3,700 to 4,060 | the flats: straight and up to 38 m wide, with two puddles |
| 4,060 to 4,420 | left, right, left. A crane stands over the road and over a ramp that cuts past the right |
| 4,580 | jump 3 over the flooded dock |
| 4,740 to 5,100 | two hairpins up the spoil heap. The second can be cut across |
| 5,200 to 5,260 | through the turning kiln on the ridge |
| 5,500 to 5,710 | the last bowl, dropping 13 m |
| 5,920 | under the bucket wheel excavator and home |

Tyres and wrecked hover cars beside the road give way: run into them and they fly off, for a little of your speed. Stacks, containers,
pipes, lamps and machines stay solid. What ends up on the road is moved to the roadside once no car is within 80 m, and a restart puts
everything back. In a network race each PC moves its own, so a tyre can lie elsewhere on the other PC. It can't block or tip a car on either.

AI racers don't take the short cuts. The road is `tracks/rustfall.track`; everything round it is in `src/track/scrap/` and follows the road when that is edited.

## Redbark Hollow: the forest

3.6 km through giant redwoods: four linked slides uphill, a hollow log to drive through, a creek road
with water across it, a jump over a gully and a long slide round the mill pond. The alternate route,
the High Walk, is a narrow wooden road in the treetops with nothing along its edges. The layout is in
`TrackDefinitions.RedbarkHollow.cs`, the scenery in `src/track/forest/`. Two things made to be easy
to change:

- **The lone giant trees in the corner cuts** are listed in `AddGiants` (where, which side, how far
  from the road, how thick). In `ForestMarks.cs`, `GiantsInCuts = false` takes them all away and
  `FenceGiants = true` puts a timber fence round each. The clearing round them follows the list.
- **The camera stays out of the trees:** back up against one and it moves in closer over the car (`CameraTrunks.cs`).
- **Falling off the High Walk** puts you back up on it. `walk.FallPutsBack = false` in `AddHighWalk`
  lets a car drive on from the forest floor instead.
- **Off the road you're helped back** when you can't get back by yourself (`LapTimer.cs`, `OffRoadHelp.cs`): 1 second
  after jumping the fence in front of the trees, 3 seconds of driving against something, or 5 seconds of driving about
  without getting on round the lap or nearer the road. Cutting a corner or driving along beside the road never counts, nor does a parked car.
- **Slanted fences** lead a car beside the road back onto it before the hollow log and where the High Walk comes down to
  the creek road (`AddFunnels` in `ForestScenery.cs`). Without them a car there ran into a corner with no way on.

## Tuning while it runs

Open `tuning/craft.cfg` in Notepad (or double-click it in Godot's FileSystem
panel), change a number and save. The game picks it up within half a second
and shows "Tuning loaded." If a value can't be read it keeps the old ones.
In an exported build, edit the `craft.cfg` that sits next to `HoverRacer.exe`
instead (the game copies it there on first run if it's missing).

Good first values to try:

- **Speed:** `acceleration` and `max_speed` (75 m/s = 270 km/h).
- **Turning:** `turn_rate`, `turn_rate_at_top_speed` and `turn_falloff`
  decide how much heavier steering gets as you speed up.
- **Sliding:** `grip` is the most sideways push the craft has (m/s^2).
  Lower it for more slide. `slide_align` decides how quickly a slide
  straightens out (lower = longer slides). `slide_coast_drag` is how much
  faster a slide slows you off throttle. `slide_speed_loss` is the slight
  loss in a slide on the throttle, and `slide_assist_speed` is the speed
  below which the throttle still helps in a slide.
- **Jets:** the `[jets]` section. `drift_turn_push` is the main setting
  for tight drift turns, `turn_push` for ordinary steering and `swap_push`
  for side swaps.
- **Drift:** the `[drift]` section: `grip`, `turn_multiplier`, `kick`,
  `hop`, and `bump_height` / `bump_time` for the visible pop. `hold_angle`
  and `hold_angle_slow` are the slide a drift keeps by itself, and `lean` is
  how much it curves with the stick let go.
- **Drift boost:** the `[boost]` section: `charge_time_1` / `charge_time_2`
  (seconds of sliding for each level), `push_1` / `push_2` (how hard),
  `time_1` / `time_2` (how long), and `overspeed` (how far past top speed a
  boost can take you).
- **Floatiness:** `spring`, `damping` and `gravity`. Lower `damping` bobs
  more; around 15 stops the bounce.
- **Camera:** `distance`, `height` and `fov`.

Tip: in Godot, **Debug > Visible Collision Shapes** shows the four hover rays.

## Drifting

Hold the drift button while steering (or press it as you turn in). The
craft flicks its nose in, pops up with a little bump and slides. While you
keep the button held, steering controls the slide: more steer = wider
slide, easing off = smaller, and steering hard the other way swings it
through to a slide on the other side. Let go of the button to straighten out.

A drift holds a slide by itself, so it works on gentle bends too: with the
stick let go the craft stays sideways and curves gently, steering in tightens
the line, and steering out a little opens it up. On a keyboard, start the
drift, then tap the steer key to tighten the line.

On the throttle a slide keeps your speed, more or less, losing a little
over time; it can't speed you up. Below about 120 km/h the throttle still
helps, so a slow slide out of the hairpin doesn't feel stuck. Lift off the
throttle while sliding and the craft slows much faster than coasting
straight, more so the wider the slide (`slide_coast_drag`).

## Drift boost

Hold a slide and let go of drift to get a boost. Only a slide round a bend
charges it, so holding drift on a straight or tapping it earns nothing,
and swapping sides starts the charge again. Steering into the slide charges
at full speed; a slide held open on a wide line charges at 40% of it
(`wide_rate`). On a long bend you can let go for a boost and drift again.

- **Level 1:** about half a second of sliding (0.47 s). The jet circles turn orange. Let go
  for a short push, about +11 km/h.
- **Level 2:** about 1.8 s of sliding. The jets turn pink. Let go for a
  longer push, about +45 km/h, which can take you up to 8% past top speed
  for a moment.

The jets flash white as the boost fires, and the HUD shows DRIFT 1,
DRIFT 2 and BOOST. A hard wall hit, a restart or being put back on the
track loses the charge.

## Boost pads

The glowing >>> strips on the road. Crossing one gives a push of up to 55 km/h that costs
nothing, can take you 50 km/h past top speed, and adds to a drift boost or the energy boost.
The extra fades after about half a second. The numbers are in `[pads]`; a car can have its
own, like `[heavy.pads]`. Backwards over a pad does nothing.

- Icefall Pass has eight, up the walls of the ice runs: four in the Chute, three in the Bowl and
  one in the cave. Seven lie in the lane between the red and the blue line. A pad early in a bend is on the
  way up the wall; for the later ones, steer in to hold the lane. The Bowl's middle one is
  above the blue line, where a fast car rides.
- To add one, put a `BoostPad` in a track's `Pads` before it is built: where it starts, how long, how far across
  and how wide. On an ice run "across" is measured up the wall, so the same line works on
  flat road and on a wall. See `AddPad` in `TrackDefinitions.IcefallPass.cs`.
- AI racers get the same push. They don't look for pads: on the ice runs their way up the
  wall takes them over most. On flat road, put pads where cars drive anyway.
- More speed at the end of a bend throws a car further off the wall, so lap the track after adding one.
- The code: `src/track/BoostPads.cs` (look and trigger), `src/vehicle/HoverCraft.Pads.cs` (the push).
  Adding or moving a pad changes the track, so its saved best lap and ghost start afresh.

## Corner jets and quick 180s

The four circles on the deck are jets. They light up when they fire:
turning right fires front-left and rear-right to swing the nose, and the
left-side pair to push you into the turn. While drifting they push hard,
so a drift can whip the craft round a tight corner, and steering the other
way swings the slide through to the other side.

Two red poles stand straight ahead of the start in clear space. The
quickest fun way round one: brake briefly as you turn in, then hold drift
and the throttle. Lifting off while drifting turns tighter still but
leaves you slow.

## Race HUD

- **Mirror:** one wide rear-view mirror across the top. M turns it off.
  It draws the scene a second time; `[hud]` in craft.cfg sets its
  resolution and how often it redraws, if a slower PC needs it cheaper.
- **Gauges either side of the car:** see-through curves that fill from the
  bottom. Left is speed: blue up to 150 km/h, green to 250, yellow to your
  normal top speed, pink above it (momentum or boost), with a white tick
  at your current top speed. Right is engine power: cyan to 70%, green to
  100%, orange past 100% while a drift boost fires. While drifting, a band
  inside the power gauge shows the boost charge: orange for level 1, pink
  for level 2. `[hud]` gauge_size and gauge_opacity change their size and
  how see-through they are.
- **Minimap (middle of the left edge):** the track with your car as an
  arrow and the start line in red. Not shown on the open floor.
  `[hud]` map_opacity.
- **While boosting** the push is hardest in the first moment, the camera drops back and the view widens, and faint streaks run at the edges
  of the screen. Drift boosts and road strips do a smaller version. Each has a number in `[camera]` or `[energy]` in craft.cfg; 0 turns it off.
- **Energy bar:** flat, at the bottom of the middle, between the two gauges. The white line near its left end is the
  least that starts a boost.
  Hold Ctrl or Enter (A on a gamepad) to spend it on speed. Off the road the push is weak and only helps a slow or stuck car. It refills by itself, faster at 90% of the car's
  full speed or more (the cyan mark inside the speed gauge; arrows run along the bar meanwhile). Slides give
  none. A full bar runs with colour, beats and says FULL, with the same colours either side of the car,
  because energy that comes in then is wasted; it stays lit until you boost.
  **Braking for a corner pays energy too:** what the brake takes off shows as a pale piece at the end of the bar, and goes in, lighting the bar
  green, as the car turns. Up to 13.5% for one corner. On a straight, off the road or while boosting it pays nothing, and slides still pay none. The numbers are in `[energy]` in craft.cfg.
- Lap times stay top right, FPS top left, with GPU (how many milliseconds the
  graphics card took to draw the last frame, the mirror included) and CPU (what the processor took to hand it over) beside it.
  If both are far below 1000 / FPS, the game is waiting for something else, like the screen. The camera now sits a little
  closer (`[camera]` distance 6.5, height 2.4).

## Momentum top speed

Keep the throttle down near your top speed and the top speed slowly
climbs, about 2 km/h a second, up to 50 km/h past normal. The HUD shows
"top" and the momentum you've built. Brake, lift off or slow for any
reason and it follows your speed back down; a slide on the throttle
doesn't build it, and a hard crash halves it. Settings: the `[momentum]`
section in craft.cfg.

The = and - keys (D-pad up and down) change the normal top speed by
10 km/h, from 150 to 300 km/h, and 0 (D-pad left) puts it back. The
change lasts until you close the game; to keep a number, put it in
`max_speed` (the HUD tells you the value). Above about 300 km/h base the
hover can't hold its height in the oval's banked turns or on the figure
8's jump landing, so the keys stop there.

## Engine makers along the tracks

Varrow, Ilumeen and Drumlok, who make the engines, have signs on every track: boards, arches over the road, rows of low
boards on the walls, and flags. They're neon on Midnight Skyway and small painted wood on Redbark Hollow. Rustfall Waste City
is Drumlok's home: its name is on the big machines there. A car's maker shows its logo in the car menu.

The logos are drawn in code, in `src/brand/BrandMark.cs`. On tracks made from a text file a sign is a `brand` line; for the
others the list is in `src/brand/BrandPlaces.cs`. The posts of boards and arches are solid. `tools/test/Brands.cs.txt`
checks that no sign stands in something, on a road, or out of a driver's sight, and finds free places for new ones.

## Tracks

- **Test space (`):** pillars and two red turn poles for practising.
- **Oval (1):** a short NASCAR-style oval, about 970 m, two straights and
  two 18° banked left turns.
- **Figure 8 (2):** about 1,540 m. The north end is a tight 150° hairpin,
  the south end a wide smooth sweeper, and at the crossing you jump over the
  other road. The road runs straight for 100 m after the jump, so even a
  boosted jump lands on road. You need about 150 km/h to clear the jump;
  come up short and you're put back at the last checkpoint.

### Map viewer

MAP VIEWER, in the main menu and in the pause menu, looks round a map with a free camera. It is for pointing at things: it changes
nothing, and it isn't there during a race. Drag a box over road, ground or scenery, or click one thing, and it lights up.
COPY puts about 15 lines on the clipboard for an AI: the map, where along which road, the size, what the road does there, the scenery by
name, and the file and line or method it all comes from. Paste them into the chat and write what you'd like after "Suggestion:".
SAVE PICTURE saves the view with the area lit up in the marks folder, beside the F9 marks.

| In the viewer | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Look round | Hold the right mouse button | Right stick |
| Move, down and up, faster | W A S D, Q and E, Shift | Left stick, triggers, LB and RB |
| Nearer, further | Wheel | |
| Pick one thing | Click it | A, with it in the middle |
| Pick an area | Drag a box | Hold A and pull the box with the right stick |
| Copy, picture | C, F9 | X, Y |
| From straight above and back | T | Back / View |
| Another map | Page up, page down | D-pad left, right |
| Leave | Esc | B |

The top right shows the lap, current lap time, last lap and best lap.
Checkpoints aren't marked on the track, but each one still has to be driven
through. Leave the road for a second and you're put back at the last
checkpoint. Tracks are built from a list of straights and
arcs in `src/track/TrackDefinitions.cs`, so they're easy to reshape.
The oval and Redbark Hollow are text files, `tracks/oval.track` and `tracks/redbark.track`: change a number, save, and the running game lays the track again. How to
write one is in `tracks/README.md`, and `tools/check-track.sh oval` checks it. `tracks/tumble.track` is a short test
track that isn't in the menu; start the game with `-- track=tumble` to drive it. In the finished game, a file of the
same name in a `tracks` folder beside the game is used instead of the built-in one; for a network race every PC needs the same files.

**Riviera Keys (3)** (4.3 km, sunny island) follows a marina, swings through five
linked slides in the old town, climbs a switchback and runs through the Grand
Riviera hotel on the hilltop. From there a clifftop bend leads into a tunnel. The
road comes out of it on a terrace, falls 7 m onto the beach and reaches a fork.

- **Old town:** in under a clock tower, then left, right, left, right, left, each
  slide straight into the next, under an aqueduct and through a house built over the
  street. The inside of each corner is open to cut, with a boulder in most of them.

- **Main route:** over the sea on a long, humped bridge, then off a raised drawbridge
  over a 20 m gap. About 100 km/h clears it. Fall in and you're put back 70 m before it.
- **Alternate route (green, on the right):** down through the aquarium and along a
  glass tunnel on the sea bed. It is narrower and swings through four linked bends,
  and about a second quicker if you drive it clean.
- **Off the road:** where the track runs past buildings, one continuous blue and
  white fence follows the road, set back from it and in front of the houses, hotels
  and the palms before them, with solid grass or sand in between. It stands 2.6 m
  above the higher of the road edge and the ground: solid to 1.2 m, clear above. Other barriers
  stand only on the outside of the two sharp turns (the hairpin and the lighthouse)
  and leading into tunnels. Inside a tunnel the tunnel wall is the barrier, and the
  road opens up as soon as you come out. Everywhere else, the marina, the bridge and
  its climb included, the edge is open: off the road the craft is slower (about 150
  km/h at most), slides more and builds no drift charge. Drop off an edge or into the
  sea and you're put back on the road just before where you left it, facing the right
  way. Trees and palms aren't solid yet.
- **Lighthouse corner:** the inside is open grass with solid boulders round the
  tower and a few scattered towards the apex, with gaps wide enough to thread.
  The sharp-turn and tunnel lead-in barriers are switches on each track
  (`WallSharpTurns`, `WallTunnelEntries` in `TrackPath`), so a harder track can drop them.
- **Corner cuts:** a cut counts as long as you drive through every checkpoint (they
  have no marker). Miss one and you're put back on the track.
- **Puddles and drifted sand:** three light blue puddles (marina, leaving the hotel,
  past the lighthouse) are slippery, and a patch of sand on the beach strip drags.
  Each covers part of the road, so you can steer round it.
- **Lighthouse:** the last corner goes most of the way round it. Drift early.

How much each surface slows you is in `[surface]` in `tuning/craft.cfg`. Off-road
and patches are on Riviera Keys only for now.

Drop into the sea and you're put back at the last checkpoint straight away. The
layout is in `src/track/TrackDefinitions.RivieraKeys.cs` and the scenery in
`src/track/coast/`. The land shapes itself round the road, so the layout can be
changed without redrawing the island.

**Midnight Skyway (4)** (4.4 km, night city) is the hard one. The road drops from
the start to street level, swings through five linked slides between the buildings,
climbs round the Halo tower and forks on the rooftops. After the routes meet come
the arcade, the big jump, the esses, a hall to drive through and the last corner.

- **Main route:** past the open edge, off the last roof and down through a hotel,
  four linked slides over the plaza, a tight left and the food court hairpin, then
  four more slides out of it.
- **Alternate route, the High Line (green, on the right):** it starts through a
  parking garage and stays up on the roofs, up to about 80 m above the main road, with four
  linked slides and a penthouse to drive through. Then it falls through four more slides and turns down through a second
  garage. It is narrower, and about half a second quicker if you drive it clean.
  The top right shows your best lap by each route.
- **The city:** buildings stand close along most of the slides and the start straight,
  and lit trains cross over the road on a raised line.
- **Rooftop bend:** the outside edge is open. You can slide onto the roof beside
  it and drive back, but past the red lip you fall.

If you hold the throttle against a wall for 2 seconds without moving, you're put
back at the last checkpoint.

## How it's built

- `scenes/Main.tscn` is a single node; `src/Main.cs` builds the floor,
  pillars, light, craft, camera and HUD in code, and watches the tuning file.
- `src/vehicle/HoverCraft.cs` is a RigidBody3D with its own hover, drive and
  steering code (no stock vehicle physics). Each corner ray is a spring-damper
  that also carries a quarter of the craft's weight, so `hover_height` is the
  real float height.
- `src/vehicle/CraftTuning.cs` reads `tuning/craft.cfg`.
- `src/camera/ChaseCamera.cs`, `src/ui/Hud.cs`, `src/input/InputSetup.cs`
  (input actions are created in code, so no Project Settings edits needed).
- Physics runs at a fixed 120 ticks per second with physics interpolation on,
  so motion stays smooth at any frame rate.

## Time of day and fog

The race screen, the time trial list and the host's lobby have a TIME row (TRACK'S OWN, MORNING, DAY,
DUSK, NIGHT) and a FOG row (NONE, LIGHT, HEAVY). TRACK'S OWN is the look the track was made with, and
what every track starts on. Your choice is saved. In a network race the host picks for everyone. Light
changes nothing about how the cars drive, so best laps and ghosts count for all of them.

At night every car has headlights, and lanterns and small yellow marks show the edges of the road.
Midnight Skyway keeps its own look at night, because it's a night track already, and adds the headlights.

Everything is in `src/light/`: `DayLight.cs` has the colours and strengths for each kind of place and the
two fog strengths, `Headlights.cs` the cars' lights, `RoadLights.cs` the lanterns. A new shader that
isn't lit by the sun should use the shared values at the top of `project.godot`, or it glows at night.

## When the game crashes

Every run keeps a log in the game's logs folder (OPEN LOGS in the main menu, under DEVELOPER): the PC's parts and settings,
each big step, where the car is once a second, and every error. A run that ends properly removes its log at the next start.
One that crashed keeps it as `crash-DATE.txt`, the last ten of them, and the main menu says so. The names of the user
and the PC are left out, so the file can be shared. It's `src/debug/CrashTrail.cs`.

C# cleans up after itself on a thread of its own, and must never do that to a list the engine is still reading: that
stops the whole game. So add surfaces to a mesh with `SafeMesh.Add`, and feel for solid things with `SolidRay.Cast`.
The `FLIP` test scene flips through the cars while C# cleans up all the time.

## Vsync

VSYNC in the menus is on at first: no tearing, and a picture that comes late doesn't cost a whole beat of the screen.
OFF gives the most frames and may tear. The line at the top of the screen says which one is running: smooth, plain
(where the graphics card has no smooth one) or off.

## Detail

The title and pause screens have a DETAIL row with five
steps: PLAIN, LOW, MEDIUM, HIGH and MAX. Pick it and press left or right.
Your choice is saved between runs; a first run starts on MEDIUM.
PLAIN is the look the game had before. Each step adds more, cheapest first:
LOW adds sea glints, sky reflections and a soft glow on the coast, and the
first extra boat and building detail. MEDIUM adds longer, softer sun shadows
and more scenery. HIGH adds shadows from the small scenery pieces and
shading in corners. MAX adds a sharper shadow map
and 4x anti-aliasing, and costs the most.

Cars follow the same DETAIL row in the garage and on the track. PLAIN and
LOW use the simplest models. From MEDIUM up, Chickadee, Flamingo, Starling and their variants
have glossy, sparkling paint. MEDIUM introduces curved bodies and canopies,
rounded lift jet housings, exhaust petals and cooling vents. HIGH and MAX
sample the curves more finely. HIGH adds clearcoat and illuminated trim.
MAX adds finer jet rims and inner exhaust vanes.
These changes are visual only and leave handling and collision unchanged.

Above PLAIN, Riviera Keys and Midnight Skyway also get their finer road surfaces:
tarmac, setts in the old town, a concrete bridge deck, tiled tunnels, and dark
plates that pick up the neon in the city. Riviera Keys gets a
proper roadside too: broken boulders with stones at their feet, and turf with dry
patches, a worn edge by the kerb, tufts, taller clumps, wildflowers and low shrubs.
More of it shows, and further off, with each step. Only the boulders are solid, as before
(`src/detail/CoastRoadside.cs`). The road shaders are in
`src/track/RoadSurface.cs` (shared parts and textures, all made in code),
`src/track/CitySurface.cs` and `src/track/coast/CoastSurface.cs`; the colour of
each kind of road is the first `vec3` in its block. The oval, figure 8 and test
space keep their plain look at every level.

## Sound

The car, the race and the menus have sound, and each big track has its own
music. MUSIC and EFFECTS volume (0 to 10) are on the title and pause screens
and are saved between runs.

- **Engine:** pitch follows speed and jumps a little with the throttle. It keeps
  climbing past 270 km/h as momentum builds. On the start line the throttle revs it.
  There are three makes of engine, each in small, medium and big. A bigger one is deeper, has more low end and takes longer to wind up:
  - **Varrow** has a turbine whine and roar. Magpie O (small), Kingfisher and Magpie Offset (medium), Magpie X2, Starling, Twinkle, Butterfly and Moon Bunny (big).
  - **Ilumeen** has a clean electric hum. Swift, Chickadee and Ladybug (small), Lyrebird (medium), Condor (big).
  - **Drumlok** pulses faster as you speed up. Kestrel and Magpie U (small), Magpie and Flamingo (medium), Osprey (big).

  Cars with the same make and size are set a little apart. The make and size show with the car in the menu. A new car needs one
  line in `CarProfile.cs`, such as `EngineBrand.Drumlok.Of(EngineSize.Big)`; the makes are in `EngineBrand.cs`, and `tools/sound/engines.sh`
  makes their loops, measures them and renders a clip of all cars.
  The Kingfisher has two versions, Less hiss and Even less hiss: press E or D-pad right
  while driving, or use the ENGINE row on the pause screen. Your choice is saved.
- **Slides:** a puff as the slide kicks in, then tearing air that gets louder the
  wider it is. A tone climbs while a boost charges, a chime marks each level, and
  the boost itself is short for level 1, longer and deeper for level 2. Losing a
  charge (a wall, or swapping sides) makes a small falling note.
- **The rest:** wind, side jets, brakes, wall knocks by how hard you hit, scraping,
  landings, water, sand, rough ground, start lights, laps, best laps, wrong way
  and being put back on the road.
- **Music:** Riviera Keys is sunny and quick (D major, 132 beats a minute, steel pan
  and electric piano). Midnight Skyway is dark drum and bass (D minor, 174). The oval,
  figure 8 and test space share a bouncy electro piece (138), and the menu has a calm
  one (96). All four use the same short tune. The big moment lands on GO, music carries
  on through a restart, and it sits back, muffled, while paused.

`[sound]` in craft.cfg sets how loud each kind of sound is against the rest, and
reloads while you drive. `src/audio/GameAudio.cs` plays everything; it only watches the
car and the race, so the driving code doesn't know about it. All sounds and music are
original, made from scratch by the scripts in `tools/sound` (Python with numpy, scipy
and numba; `sfx.py` and `music.py`), with no samples from anywhere else.

## Credits

The Japanese sign lettering on Midnight Skyway is drawn from outlines of Noto Sans CJK Bold, licensed under the SIL Open Font License 1.1.
