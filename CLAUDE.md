# Hover Racer: notes for Claude

A futuristic hover racer for Windows PCs, Godot 4.8 (.NET version) and C# on .NET 10. The world, cars and
menus are built in code: `scenes/Main.tscn` is a single node. The owner is Sojun, who
tests by driving. Explain Godot steps plainly. Two sides work on this repository at once, so read these first:

- [tools/WORKFLOW.md](tools/WORKFLOW.md): branches, pull requests, who merges, all build and test commands
- [OPEN-WORK.md](OPEN-WORK.md): what's open, who has it, what waits for Sojun
- [README.md](README.md): setup, controls, and how every feature behaves

In short: branch `cc/<topic>` from the latest main, one small topic, a pull request, and Sojun decides on the
merge. Never commit to main, force push, or make a `build-N` tag.

## Commands

Run these in Git Bash on Windows. Set `GODOT` if `tools/build.sh` can't find Godot 4.8 (use the `_console.exe`).

    tools/build.sh --check-only              compile and start the game once; do this before every pull request
    tools/build.sh                           also the Windows zip in dist/
    tools/build.sh --check-only --laps "4"   robot laps, only for a map whose shape changed
    tools/build.sh --check-only --test "RC mode=1 cars=8 laps=1 secs=60"      a test scene, here an AI race
    tools/check-track.sh oval                check a track and drive it once, a short report
    dotnet build                             compile only, the quickest check
    "$GODOT" --path .                        play it (once the project has been imported and built)

Robot laps are deterministic. If a change shouldn't affect driving, lap times stay identical to the
hundredth. The oval (map 1) gives 19.22, 13.78 and 13.78 s at build 4.

Map numbers differ: in code, `--laps` and `mode=` it's 1 oval, 2 figure 8, 3 Midnight Skyway, 4 Riviera Keys,
5 Icefall Pass, 6 Redbark Hollow, 7 Rustfall Waste City, 8 a track file named with `track=NAME`, 9 Pipe Oval, 0 test space. In the menu and on the keyboard, 3 is Riviera Keys, 4 is Midnight Skyway and 8 is Pipe Oval.

## Where things are

- `tuning/craft.cfg`: every handling number, with a comment above each. The game reloads it when it's saved.
  The Kingfisher's numbers are first; `[light.*]` (Swift), `[kestrel.*]`, `[osprey.*]`, `[heavy.*]` (Condor), `[lyrebird.*]` and `[magpie*.*]` change only what differs.
  Read by `src/vehicle/*Tuning.cs`. Feel is tuned here, not with constants in code. `tools/tuning-page/`
  makes `tuning.html`, a page for editing it; new settings show up there by themselves.
- `src/vehicle/HoverCraft.cs` (and its partial files): the car's physics. `CarProfile.cs`, `CarHulls.cs`, `RaptorHulls.cs`, `FlightHulls*.cs`: the cars.
- `src/input/CarControls.cs`: who drives a car. Car code reads `craft.Controls`, never `Input`.
- `tracks/*.track`: tracks as text, one step per line, reloaded on save. Read `tracks/README.md` before editing one, and run
  `tools/check-track.sh NAME` after. `oval` (map 1), `redbark` (map 6), `rustfall` (map 7) and `pipes` (map 9, the test track for driving upside down) are in use; the other maps are still in C#. Read by `src/track/TrackFile*.cs`.
- `src/track/TrackDefinitions*.cs`: track layouts as straights and arcs. `TrackPath.cs` builds the path,
  `TrackBuilder.cs` the road. Scenery: `City*.cs` (Skyway), `coast/` (Riviera Keys), `snow/` (Icefall Pass), `forest/` (Redbark Hollow), `scrap/` (Rustfall Waste City).
  `TurnSigns.cs`: arrows that show how hard a turn is, for any track file with `signs`. They stand clear of the road, rails, machines and brand boards; check with the `SIGNS` test scene.
  `LooseItems.cs`: things a car knocks away instead of hitting (Rustfall's tyres and wrecks). A new kind is one `LooseKind`; see `ScrapProps.Place`, and the `LOOSE` test scene.
- Pipes, driven upside down: `src/track/TrackPipe.cs` (shape), `PipeLook.cs` (looks), `src/vehicle/HoverCraft.Pipe.cs` (what holds the car). Anything that asks which way is up for a car uses `craft.WayUp`.
- `src/brand/`: the engine makers' logos and their signs along the tracks. After moving one, run the `BRANDS` test scene.
- `src/race/`: laps, grid, places, countdown. `Obstacles.cs`: things that get in the way in races (snowmen), and DEBUG MODE, which puts them in time trials too. `src/ai/`: AI drivers. `src/net/`: network races (UDP 24800, 24801).
- `src/ui/`: menus and HUD. `src/ghost/`: best laps and ghosts. `src/audio/`: sound. `src/detail/`: the DETAIL steps, and
  the parts for finely modelled scenery (`SmoothShape` builds, `CraftedLook` draws, `CraftedCrowd` places; used on Icefall Pass).
- `src/viewer/`: the map viewer. Sojun picks an area there and pastes its text into the chat, ending in "Suggestion:". The text names
  the track file line or C# method to change. `m` are metres along the named route; a sample is 2 m. New scenery added through
  `CoastKit`, `ForestCrowd`, `DetailKit` or `CityScenery.AddMulti` gets its name and method noted by itself (`SceneryNotes`).
- `src/Main.cs`, `Main.Race.cs`: put it all together.
- `SafeMesh.Add` for a mesh's surface and `SolidRay.Cast` for a ray, always: Godot's own calls for these can crash the game (see README, When the game crashes).
- `tools/test/`: test scenes as `.cs.txt`, so they never ship. `tools/marks/show_mark.py` reads a mark, the zip the
  game saves when Sojun presses F9 at a spot where something was wrong.
- `tools/sound/`: the Python that made every sound and song, and `engines.sh` (C#, no Python) for the engines. No samples from anywhere else.
  A car's engine is one line in `CarProfile.cs`: a make and a size from `src/audio/EngineBrand.cs`.

Physics runs at 120 ticks a second. Walls are on their own collision layer, so the hover rays ignore them.
Anything new a car does that others should see in a network race goes into `CarState`, and both PCs need the
same build. If a track's layout changes, its saved best times and ghosts start over by themselves; anything new
that makes a track faster has to be added to the layout in `GhostStore`.

## Sojun's rules for the game

**How to work**
- Small steps. One change, let Sojun drive it, then the next.
- Show a picture, clip or sound of a new thing before it goes into the game, whenever that's possible.
- Check a map only when its shape changed. Sojun tests by driving and doesn't want every map lapped every time.
- Small fixes don't wait for bigger work.
- Courses, names, cars and music are original. Other games are an inspiration for the feel only.

**Driving**
- Slides work like in a kart racer: a button plus steering kicks the car into a slide, steering makes it wider or
  tighter, and it can swing over to the other side. A slide keeps your speed, more or less, and never adds to it.
  The reward is the boost when you let go: a small one early, a bigger one for a longer slide.
- The kick into a slide shows, but only mildly.
- Keeping momentum pays: top speed creeps up while you stay on the throttle.
- Off the throttle the car glides. It must not feel like braking.
- Hitting a wall costs what it costs today. Don't change that until Sojun asks.

**Walls**
- The track isn't a given: let racers make mistakes and leave the road. No barriers everywhere.
- Protect what's outside the race (buildings, trees) with one proper fence for the track, set back near what it
  protects and not at the road's edge.
- Help with sharp turns and the way into tunnels, at least on the early tracks. Inside a tunnel its wall is the
  barrier, and there's none at the exit.
- A protective wall is always higher than the road beside it. Exceptions are single track edits, on Sojun's word.
- Cutting a corner is fine and doesn't reset you, as long as every checkpoint is driven through. The danger
  (boulders, water, sand) is the price.

**Tracks**
- Turns should give you something to do: slide, cut or brake. Not every turn, but more of them as a track gets
  harder. On Riviera Keys aim for about 60%.
- Real height changes, a road that isn't very wide all the time, and scenery the road goes through and not only past.
- Every big track has an alternate route. In a race everyone has to take it a set number of times (ALT LAPS), and a
  lap that needed it and skipped it doesn't count.
- Midnight Skyway: leave its layout and walls alone unless Sojun asks for a change there.
- In a pipe the car is held to the wall, so it can be driven upside down there. Everywhere else gravity points straight down.

**Platform:** Windows PC, controller first and keyboard too. No phone version for now.

## Style

Match the code around you: plain C#, a short summary comment on each class saying what it's for, metres,
seconds and m/s. Text in the game and the docs is plain English, with no jargon.
Leave out of commits, issues and pull requests anything personal about Sojun: this repository is public.
