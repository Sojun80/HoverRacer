# Open work

Who has what, so the two sides don't do the same thing twice. Change this file in the same pull request
as the work. How it works: [tools/WORKFLOW.md](tools/WORKFLOW.md). Last checked: 2026-12-24, build 13.

## Taken by the cloud side (leave these files alone until it's merged)

| What | Branch | Waits for |
| --- | --- | --- |
| Icefall Pass music and ice sounds, other cars' engines | `snow-sound` | Sojun to listen. No sound demos until then |

Busy files: `src/audio/GameAudio.cs` (snow-sound). `HoverCraft.cs`, `CraftTuning.cs`, `ComputerDriver.cs` and the
Icefall Pass track file are free again now that build 5's branches are merged.

## Taken by Claude Code (leave these files alone until it's merged)

| What | Branch | Waits for |
| --- | --- | --- |
| Build 14: FINAL LAP, the garage at the start of the High Line, the energy bar, a wider AI field, no way out of the sea tunnel, two new cars (Kestrel, Osprey) | `cc/build-14-fixes` | Sojun to merge |
| Riviera Keys roadside: boulders that read as rock, grass that reads as grass (built on build 14) | `cc/roadside` | Sojun to drive it, and build 14 to be merged first |
| Six new cars: Magpie O, Magpie U, Magpie X2, Lyrebird, Magpie, Magpie Offset (built on build 14 and the roadside) | `cc/flight` | Sojun to drive them, and the two above to be merged first |
| Tracks as text files: a small track language, a checker (`tools/check-track.sh`), the oval moved to it, and one test track, Tumble Yard (built on the three above) | `cc/track-language` | Sojun to say if tracks should go this way |
| A map viewer to pick an area and copy its description for an AI, from the main menu and the pause menu (built on the four above) | `cc/map-viewer` | Sojun to try it |
| Redbark Hollow from a text file, `tracks/redbark.track`, the same road and scenery as before (built on the five above) | `cc/track-one` | Sojun to drive it. Then delete its C# (`TrackDefinitions.RedbarkHollow.cs`), the `-- laid=code` switch and the comparison in `Check.cs.txt`, and let the test scenes that call it read the file |
| AI racers in all 11 cars, a new mix each race (built on the six above) | `cc/ai-cars` | Sojun to race them |
| Rustfall Waste City, map 7: raised roads with open edges and three jumps (built on the seven above) | `cc/rustfall` | Sojun to drive it |
| Three makes of engine (Varrow, Ilumeen, Drumlok) in three sizes, one for each car (built on the eight above). Clip of all 11: branch `cc/engines-demo` | `cc/engines` | Sojun to listen. `snow-sound` lets you hear the other cars; merged after this it uses the same engines |
| Braking for a corner pays energy, a harder energy boost, and a bolder boost camera (built on the nine above) | `cc/brake-energy` | Sojun to drive it |
| Rustfall Waste City rebuilt from a text file: real height, steel bowls, heavy machines, four short cuts, rails, and turn signs that show how hard a turn is (built on the ten above) | `cc/rustfall-rework` | Sojun to drive it. Next on it: an upside-down cylinder, planned for the flats at 3,700 to 4,060 m |
| Signs of the three engine makers on every track, Drumlok's name on Rustfall's machines, and logos in the car menu (built on the eleven above) | `cc/brands` | Sojun to see it |

Merged: Redbark Hollow (track 6, pull request 1) in build 6; it has no sound of its own yet. The camera kept out of trees (pull request 2) in build 7. Time of day and fog (pull request 4) and the Riviera Keys upgrade (pull request 3) in build 9. The Midnight Skyway upgrade (pull request 5) in build 10. Solid redwoods, the loading screen and Exit Game (pull request 6), and the Icefall Pass ski resort (pull request 7) in build 11. Build 12 (cloud side): no trap beside the hollow log, solid-looking log ends, a put-back for a car that tries to drive but goes nowhere, and LICENSES.txt in the zip. Build 13 (cloud side): the loading screen looks inside logs and tunnels, marks/hitches.log, put-backs in a race come back as a ghost, the finish (results, the car drives on), no slide energy and a full energy bar that glows, ways back into play on Redbark Hollow, and laps that have to go by the alternate route.

## Free, and a good fit for Claude Code on a Windows PC

The cloud side has no Windows and no graphics card, so nothing here has been checked on a real PC by an agent.

1. **Try `tuning.html` on Windows.** Open it in Edge and Chrome, open `craft.cfg`, change a number, save, and
   see that a running game picks it up. Fix what breaks. Files: `tools/tuning-page/`.
2. **Frame rate on real graphics cards.** FPS and GPU milliseconds on each big track at each DETAIL step, with
   the mirror on and off, on the fastest and the slowest PC around. `tools/test/Fps.cs.txt` measures it; Redbark
   Hollow and Icefall Pass are done on a fast graphics card (never below 400 FPS), the others and a slow PC aren't. Then make the worst spot cheaper.
   Files: `src/detail/`, `src/ui/GraphicsQuality.cs`, `src/ui/RearMirror.cs`.
3. **A network race between two real PCs.** Only copies on one machine have been tested. Check the firewall
   question, finding the host, a rematch, and one PC dropping out. Files: `src/net/`, `tools/release/RACE-ONLINE.txt`.
4. **Tidy `tools/release/README.txt`,** the player's readme in the zip. It grew build by build, and parts are out
   of date: the title, and "Best laps show in the menus for this session only" (they're saved now).
5. **Split the crowded files,** one per pull request, with no change in behavior (robot lap times stay identical).
   `src/net/NetSession.cs` and `src/ui/MainMenu.cs` are free now. Do track files only when a track is being worked
   on anyway, and `HoverCraft.cs` after the cloud branches above are merged.
6. **Round solid shapes on the other maps.** On Redbark Hollow a hit on a trunk made with Godot's `CylinderShape3D` threw
   cars through the ground, because the physics engine put the hit at the cylinder's far end. Its trunks are flat faces now
   (`ForestProps.Pillar`). The spruces on Icefall Pass (`SnowProps.cs`) and the lighthouse on Riviera Keys (`CoastOffRoad.cs`)
   still use cylinders. Not checked whether cars fall through there.
7. **A rare crash inside .NET.** A run of the game now and then stops with "internal error in the .NET Runtime"
   (exit code 0xc000001d) in the Windows event log. Once it named `GodotObject.Finalize`. Seen in several test runs on
   December 24, one of them while the frame rate test switched DETAIL to HIGH; the next 10 runs of that test were clean.
8. **A hole in the ground beside the sea tunnel's exit** on Riviera Keys: right of the alternate route, samples 466 to 471, 7 to
   13 m from its middle. Only a car driving the wrong way over the grass gets there; it falls through and is put back.

## What the track language needs before each big map can move to a text file

The language is explained in [tracks/README.md](tracks/README.md). Road, heights, widths, banking, walls, jumps, pads, patches, checkpoints and the
alternate route are in it already. Each map also needs a word for its look (`look forest`), an alternate route that puts fallen cars back,
and names for the places its scenery is tied to.

- **Figure 8:** nothing for the road, except a jump whose flight crosses another road.
- **Redbark Hollow:** moved. Still in C#, placed by `mark` lines: the log, mill, creek and pond. Woods, ferns, fences and signs follow the road by themselves.
- **Icefall Pass:** the ice runs point by point (whole bowls are in the language now, with `look scrap` only), pads up a wall, and the marks for the lake, cave, village and stadium.
- **Riviera Keys:** the sea, its 14 or so named places (hotel, tunnel, bridge), boulders, and the strips to slide onto beside open edges.
- **Rustfall Waste City:** moved, with a new layout.
- **Midnight Skyway:** buildings the road goes through, canyons, roofs, the tower and food court, and the strip beside the open bend. Left alone unless Sojun asks.

## Ask Sojun before starting

- **Wall seams:** a leaning car sometimes catches on the joints between wall pieces, on all tracks. Smooth them out?
- **Keyboard steering:** keys are full steer or none, and the game is very hard on a keyboard. Ease them in?
- **Barrel roll:** Sojun's idea of side jets that hop the car up and sideways, to pass or dodge. A first version
  would go in the test space.
- **From the design plan, not started:** a camera that reacts more to speed, a live split against your best lap,
  medals per track, sector times, shields, a recharge lane.
- **Later tracks:** harder versions of Icefall Pass, and a wild skyline track with loops and wall riding. That one
  needs a road that holds the car, since gravity always points straight down today.
