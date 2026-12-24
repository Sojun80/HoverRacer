# Working on HoverRacer with git

The game lives in one git repository, kept in the shared folder:
`/mnt/project-files/racing-game/HoverRacer.git` (a bare repository; nothing to edit in there).
The shared folder syncs slowly, so always work in a clone on local disk and push.

## Start

    git config --global --add safe.directory /mnt/project-files/racing-game/HoverRacer.git
    git clone /mnt/project-files/racing-game/HoverRacer.git /tmp/hr-<your-topic>
    cd /tmp/hr-<your-topic>
    git switch -c <your-topic>          # e.g. riviera-jumps, engine-tweak

Commit as you go. When it's ready, rebase on the latest main and push the branch:

    git fetch origin && git rebase origin/main
    git push origin <your-topic>

Then hand over the **branch name** (not a patch) to the beta thread, with a few lines on what
changed and what you checked. The beta thread merges it into main and releases the build.

## Build and check

    tools/build.sh                  compile, quick start check, both zips in dist/
    tools/build.sh --check-only     compile and quick start check only
    tools/build.sh --laps "4"       add robot laps, only on maps whose geometry you changed
                                    (1 oval, 2 figure 8, 3 Midnight Skyway, 4 Riviera Keys, 5 Icefall Pass)

Only the beta thread runs `tools/build.sh --release`: it takes the next build number, tags
`build-N`, pushes, and copies both zips to the shared folder, and keeps the Windows zip as `builds/HoverRacer-build-N.zip`. The number shows small in the
game's bottom left, so a screenshot tells us which build it is. To go back to any build:
`git checkout build-N`.

## Test tools

`tools/test/` holds the robot driver and checks as `.cs.txt` (so they never go into the game):
T (laps), Edge (open road edges), Road (road under every point), Holes and Drop (Riviera Keys
ground), SnowHoles (Icefall Pass ground),
Stuck (hundreds of cars dropped crooked on a stretch of any track: does each get going again?), MJ (Skyway jump), Qt (clean quit), Gr (ghost save), En (engine toggle), Wh (wall hits),
Nrg (energy boost rules), Shots + shoot.sh (pictures, software Vulkan; BOOST=1 holds the boost). `tools/build.sh --laps` copies them in for you;
for the others, copy the `.cs.txt` (renamed `.cs`) and `.tscn` into a scratch copy of the
project and run `godot --headless --path . res://X.tscn -- args`.

## Tuning page

`tools/tuning-page/page.html` is the page for editing craft.cfg that ships as `tuning.html` in the
Windows zip. `make.py` beside it fills in this build's craft.cfg (the "original" numbers) and the
limits read from `src/vehicle/*Tuning.cs`, so don't copy numbers into it by hand. New settings show
up by themselves, with the comment above them in craft.cfg as their tooltip. A friendlier name and
tooltip for a `[boost]` setting goes in `KNOWN` in the page.

## Marks from playtests

In the game, F9 (or pressing the right stick in) marks the spot: one zip per press in the marks
folder (pause menu: OPEN MARKS FOLDER; on Windows it's
`%APPDATA%\Godot\app_userdata\Hover Racer\marks`). Each zip holds a screenshot, one line of
data (build, track, route, lap, position, speed, slide, air, detail, FPS, GPU ms, graphics card,
controller) and the last 8 seconds of driving with inputs and wall or road contacts. Read one with

    python3 tools/marks/show_mark.py mark-....zip

which prints the moment, any sudden speed loss and its contacts, and draws a map beside the zip.

## Rules of thumb

- Small fixes go out in their own build; they don't wait for bigger work.
- Lap a map only when its geometry changed, and only that map.
- Keep build output and zips out of git (`.gitignore` does this).
- `racing-game/HoverRacer/` in the shared folder is a plain copy refreshed at each release,
  for reading only. Don't make patches against it any more.

## Races: cars, drivers and controls

- `src/input/CarControls.cs`: what drives a car. The car calls `Update(craft, delta)` once per
  physics tick, then reads Throttle, Brake, Steer, Drift and Boost. `PlayerControls` is the person
  at this PC. Never read `Input` in anything that belongs to a car: use `craft.Controls`.
- `src/race/ComputerDriver.cs`: the AI driver, a `CarControls` made for each computer car with its
  `Race` and `Racer`. It only sets the controls. `Race.ControlsFor` is the only place that hands out controls.
  - `src/ai/RacingLine.cs`: the line and corner speeds for one way round a track, worked out from the
    TrackPath and the car's own tuning, so a new track or car needs nothing extra. It knows about jumps
    (`Gap`, `Ledges`), alternate routes, and water and sand patches. Any other kind of road surface that
    changes grip has to be told to it (see `PatchCost` and `FindSpeeds`).
  - `src/ai/AiRoster.cs`: names, colours, cars and habits of the racers, and the numbers for each `AiLevel`.
    `AiRoster.FillGrid(people)` gives a full grid: AI racers in front, people at the back.
  - `src/ai/AiField.cs`: what they all share, and the catch-up. `RaceSetup.Level` and `RaceSetup.CatchUp` set both.
- `src/race/Race.cs`: grid, laps, places, put-backs, finish. `Main.StartRace(new RaceSetup(mode, laps,
  grid))` starts one, each `Entrant` being a name, a `Driver` (Player, Computer or Remote) and a paint.
- `src/race/CarBumps.cs`: cars touching. There is no hard contact between cars.
- Test: `RC.tscn -- mode=1 cars=8 laps=4 secs=120` runs a race and prints places, knocks and put-backs
  (`swerve=0.4` makes them barge about, `rematch=1` runs it again). `--fixed-fps 120` runs it fast.
- Test for the AI: `AI.tscn -- mode=4 level=medium laps=4 people=1 pace=0.85` prints laps, bumps, wall hits,
  put-backs and who got stuck. `people` are stand-ins driven at `pace` of the AI's best (0.85 laps Riviera
  Keys in about 58 s, 0.65 in 73, 0.55 in 84). `solo=0 car=heavy` runs one car, `trouble=1` spins and shoves them.

## Network races

- `src/net/NetSession.cs`: host and join over ENet (UDP 24800), the lobby, the clock all PCs share and
  every message. `NetMessages.cs`: the messages and what is sent about a car. `GameFinder.cs`: finding
  hosts on the home network (UDP 24801). `Main.Race.cs` joins it to the game, `MainMenu.Races.cs` is the screens.
- Every PC runs its own car, and the host the AI racers too. The rest are puppets
  (`HoverCraft.Puppet.cs`) shown where their PC says. Anything new a car can do that others should
  see goes into `CarState`. Laps and finish times are each PC's own word.
- PCs must have the same build. `Hello` and `Refused` must never change their layout: they are how
  two different builds tell each other so.
- A new track works by itself once it is in `Main.RaceTracks`. A new car works once it is in `CarProfile.All`.
- Tests: `NR.tscn` races copies of the game in real time (role=host / role=find / role=join at=IP:PORT),
  `badline.py` adds delay and lost packets between them, `MT.tscn` presses the real menu buttons
  from a script, `RP.tscn` takes pictures of the race screens.
