# Working on Hover Racer together

Two sides work on this game: **Claude Code** on Sojun's PC, and the **cloud side** (the Claude sessions
in Sojun's chat). `main` on https://github.com/Sojun80/HoverRacer is the one true version for both.

## The rules

1. **Look first.** `git pull`, then read [OPEN-WORK.md](../OPEN-WORK.md). Leave alone what the other side
   has. Put your name on what you take, and push that right away on your branch.
2. **One branch per topic**, from the latest main: `cc/<topic>` for Claude Code, `cloud/<topic>` for the
   cloud side. Never commit straight to main, never force push, and don't push to the other side's branches.
3. **Small pull requests.** One topic each, so it can be tried in a minute. Say what changed, how you
   checked it and what Sojun should try. Update OPEN-WORK.md in the same pull request.
4. **Who merges:** Claude Code's pull requests are merged by Sojun, or by Claude Code when Sojun says so.
   The cloud side merges its own branches, in one session (its release session), after Sojun has seen them.
   Before merging, bring your branch up to date with main and run `tools/build.sh --check-only`.
5. **Only the cloud side numbers builds** (`tools/build.sh --release`), so two different
   zips never share a number. Claude Code makes its own zips with plain `tools/build.sh`; those show
   as `4+dev-abc1234`. If Sojun wants a numbered build made on the PC, that's fine, one side at a time.

Some files are in nearly every change: `src/vehicle/HoverCraft.cs`, `src/Main.cs`,
`src/audio/GameAudio.cs`, `tuning/craft.cfg` and `README.md`. Keep edits there small, and put new things in
new files (C# `partial` classes make that easy, as in `HoverCraft.Ice.cs`).

## Build and check

    tools/build.sh                  compile, quick start check, both zips in dist/
    tools/build.sh --check-only     compile and quick start check only
    tools/build.sh --laps "4"       add robot laps, only on maps whose geometry you changed
                                    (1 oval, 2 figure 8, 3 Midnight Skyway, 4 Riviera Keys, 5 Icefall Pass, 6 Redbark Hollow)
    tools/build.sh --check-only --test "RC mode=1 cars=8 laps=1 secs=60"
                                    add one scene from tools/test/ with its settings

These robot map numbers are the game's own (`Main.SetMode`). In the menu, Riviera Keys is 3 and Midnight
Skyway is 4. On Windows, run it in Git Bash. If it can't find Godot, set `GODOT` (see README.md).

`--test "X args"` runs `X.tscn` as fast as the PC can. The scratch copy stays in `/tmp/hrbuild/check`, for
scenes that need real time, like the network races (NR). The scenes are listed under Test tools.

The build number shows small in the game's bottom left, so a screenshot tells us which build it is.
`tools/release/BUILDS.txt` lists every build with its commit, so `git checkout <commit>` goes back to it.

## Cloud side only

The cloud sessions also share a bare repository, `$SHARED/HoverRacer.git` (`SHARED` is at the top of
`tools/build.sh`). Its `main` must always match GitHub's. Work in a clone on local disk, never in the
shared folder itself, which syncs slowly.

    git config --global --add safe.directory <shared folder>/HoverRacer.git
    git clone <shared folder>/HoverRacer.git /tmp/hr-<topic> && cd /tmp/hr-<topic>
    git remote add github https://github.com/Sojun80/HoverRacer.git
    git fetch github && git switch -c cloud/<topic> github/main

Push the branch to `origin` and hand its name to the release session, with a few lines on what changed and
what you checked. The release session does this for every merge:

    git switch main && git pull origin main && git pull github main     # Claude Code's work first
    git merge --no-ff origin/cloud/<topic>
    tools/build.sh --check-only
    git push origin main

The release session can read GitHub but not push to it. It reports the merged commit, and the session that can
push sends it on with `git fetch origin && git push github origin/main:main`: a plain fast-forward, never forced.
If GitHub's `main` has moved in the meantime, that session stops, and the release session merges it first.

`tools/build.sh --release` stops if either `main` has work this clone lacks. It then takes the next number,
adds it to `BUILDS.txt`, tags it, pushes (GitHub is sent on as above), and copies the zips to the shared folder (`builds/HoverRacer-build-N.zip`).
The shared folder's `HoverRacer/` is a plain copy refreshed at each release, for reading only.

## Test tools

`tools/test/` holds the robot driver and checks as `.cs.txt` (so they never go into the game):
Back (what a put-back costs all round a track against driving on: `BACK mode=4 kind=r` or `kind=off alt=1`; none may gain. Its
clean lap stumbles in Icefall Pass's ice cave, so a put-back just before it looks nearly free),
T (laps), Edge (open road edges), Road (road under every point), Holes and Drop (Riviera Keys
ground), SnowHoles (Icefall Pass ground, or Redbark Hollow with `mode=6`), SMAP (Icefall Pass: is all the snow you see solid, and does all that's solid show? `grid=3`, or `grid=0.5 x0= x1= z0= z1=` for one place; anything under "seen, not solid" of more than a point or two is a hole), HITS (Icefall Pass: a car at every spruce; none may go down through the snow), CLIP (Icefall Pass: does anything drawn stick into the space over the road? Needs a window) and CAM (pictures of Icefall Pass from anywhere: `at=name:m320:0:2.6:46`, with `men=9` the snowmen too), MODELS (pictures of the finely modelled houses, people and things, each alone: `show=Chalet0,Church,Person3 out=/tmp/x time=4`, `far=1` for the simple versions), SNOWMAN (drives at every snowman: what a hit costs), RAMPS (Icefall Pass: do cars caught behind a wall with a ramp get back on?), CREVASSE (falls into the crevasse and drives out again), CUTS (Icefall Pass: is it ever faster to cut across a bend? `bend=280 before=56 after=60 step=9`, the hairpins are at 280 and 407, the lake's at its third tight gate), HUG (the lake bend: does one flat-out slide get round?), FORKS (drives at the divider and over the merge), FLYERS (Icefall Pass: how high do the skiers and snowmobiles pass, and is anything in their way?), FLIP (flips through the cars in the menu while C# cleans up all the time: no `ERROR: Condition` may show), TUBES (Icefall Pass: which mistakes throw a car out of the ice runs, and where it ends up; `show=1`), MENUS (pictures of the menus, and does DEBUG MODE switch the snowmen?),
Reach (ground out past the put-back line), Launch (throws a car off the road all round a track; it must never stay under the land), Pocket (cars beside the road at Redbark Hollow's hollow log must get out), Held (the going-nowhere put-back fires for a boxed-in car, not a parked one), Scouts (where the loading screen looks from on each map; `hitch=1` checks the long-frame log),
ASTRAY (Redbark Hollow, or Icefall Pass with `mode=5`: throws hundreds of cars off the road, lets a simple driver try to get back, and times how long each is out of play; `raw=1` leaves the put-backs out and shows what holds a car for good),
PIPE (`Pipe.cs.txt`: drives a car upside down in a pipe, all round it and out of the end: `mode=9 car=heavy runs=hold,slow,round,slide`; it must never lose the wall or come out tipped over),
Solid (nothing drawn from one side only is built inside out, or it looks hollow and seems to turn with you),
Fps (frame rate at each DETAIL step, needs a real graphics card),
Stuck (hundreds of cars dropped crooked on a stretch of any track: does each get going again?), MJ (Skyway jump), Qt (clean quit), Gr (ghost save), En (engine toggle), Wh (wall hits),
Nrg (energy boost rules), START (`StartTest.cs.txt`: the timed start by the real gas button: early, late, mashed, let go, held from before, and a race), STICK (`Stick.cs.txt`: a made-up controller stick in the menus: one push is one step, holding repeats calmly, D-pad and keys as before), GLIDE (`Glide.cs.txt`: what every car loses off the gas in 1, 2 and 3 s), OffBoost (`OFFB.tscn`: the energy boost off the road, from a standstill, or with `mode=4 cuts=4` on big grass cuts), Fin (the end of a race: results up, the car drives itself on), TUNNEL (`Tunnel.cs.txt`: can a car get out of the sea tunnel on Riviera Keys? Throws at the walls, `drive=1` flat out, `mouth=1` at both ends), GOFF (`GhostOff.cs.txt`: the best-lap ghost shows in a time trial and never in a race), Pads (boost pads on flat road and ice), TR (does the camera, mirror or car end up inside a tree on Redbark Hollow? Needs a real window), LIGHT (`LightLooks.cs.txt`: pictures of any map in any time of day and fog, or with `fps=1` what each costs), SIGNS (is any part of a turn sign over a road? Rustfall, or `mode=8` with a track file), LOOSE (`LOOSE.tscn -- 200 20 0`: drives at every 20th tyre pile or wreck at 200 km/h; `0 0 0` times 48 of them moving and checks the road gets cleared), Shots + shoot.sh (pictures, software Vulkan; BOOST=1 holds the boost). `tools/build.sh --laps` copies them in for you;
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
- `src/race/Comeback.cs`: a car put back on the road is a ghost until it's up to speed and clear of others.
- `src/race/CarBumps.cs`: cars touching. There is no hard contact between cars.
- Test: `RC.tscn -- mode=1 cars=8 laps=4 secs=120` runs a race and prints places, knocks and put-backs
  (`swerve=0.4` makes them barge about, `rematch=1` runs it again, `back=4` puts cars back in the thick of it). `--fixed-fps 120` runs it fast.
- Test for the AI: `AI.tscn -- mode=4 level=medium laps=4 people=1 pace=0.85` prints laps, bumps, wall hits,
  put-backs and who got stuck. `people` are stand-ins driven at `pace` of the AI's best (0.85 laps Riviera
  Keys in about 58 s, 0.65 in 73, 0.55 in 84). `solo=0 car=heavy` runs one car, `trouble=1` spins and shoves them.

The alternate route rule: `ALT.tscn -- mode=6 laps=2 need=1 refuse=1` prints every car's laps; `refuse=1` has the
player skip it once when it's needed.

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
  `badline.py` adds delay and lost packets between them, `MT.tscn` presses the real menu buttons (`VIEW.tscn` tries the map viewer)
  from a script, `RP.tscn` takes pictures of the race screens.
