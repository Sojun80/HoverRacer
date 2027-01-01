# Open work

Who has what, so the two sides don't do the same thing twice. Change this file in the same pull request
as the work. How it works: [tools/WORKFLOW.md](tools/WORKFLOW.md). Last checked: 2026-12-31, build 28.

## Codex

Icefall Pass on `cc/icefall-shoulders` has rounded striped curbs and amber markers, jumpable plow piles and roadside snowmen in knitted hats. Try the left shoulder on the village straight and near 620 m.

Chickadee, Flamingo, Starling and four selectable variants (Twinkle, Butterfly, Moon Bunny and Ladybug) are merged in build 28, with the curved hulls and trackside detail of `cc/car-detail`. Awaiting Sojun's driving feedback.

## Taken by the cloud side (leave these files alone until it's merged)

| What | Branch | Waits for |
| --- | --- | --- |
| Pipe Oval (map 9), a test track with pipes to drive upside down in. Build 24: the way out unrolls into flat road, on top of `cloud/icefall-solid-5yi321` | `cloud/rustfall-pipe` | Sojun to drive it |
| Start boost, GET READY, 30% energy at the start, 10% slower refill, less speed lost off the gas (build 20), and one menu step for each push of the stick (build 21), on top of `cloud/rustfall-pipe` | `cloud/start-boost-wjbzi1` | Sojun to drive it |
| Icefall Pass: bugs (build 22), snowmen (23), ice runs you can fly out of (25), a bank of snow back on to the road, a harder lake bend, no cut across the hairpins, a new fork and merge (26), ramps behind the hairpin's wall, a new out of bounds line and a crevasse you can drive out of (29), louder and costlier snowmen, the crash in the car menu, a log that survives a crash, and VSYNC in the menus (30), skiers and snowmobiles jumping over the road (31), and roadside snowmen that burst like the walking ones (32). Next: crowds. On top of `cloud/rustfall-pipe` (24) | `cloud/icefall-solid-5yi321` | Sojun to drive it |
| Icefall Pass: houses, hotel, church, people, lanterns, fences and lifts modelled in detail (build 27). Left: ski jump, start lights and lap board. On top of `cloud/icefall-solid-5yi321` | `cloud/icefall-fidelity-aolx6e` | Sojun to drive it |
| Icefall Pass music and ice sounds, other cars' engines | `snow-sound` | Sojun to listen. No sound demos until then |
| Build 18, on top of `cc/car-detail`: Rustfall's turn signs off the road, and tyres and wrecks that give way | `cloud/rustfall-props-mepqzj` | Sojun to drive it, then a merge decision |

Busy files: `src/audio/GameAudio.cs` (snow-sound). `HoverCraft.cs`, `CraftTuning.cs`, `ComputerDriver.cs` and the
Icefall Pass track file are free again now that build 5's branches are merged.

## Taken by Claude Code (leave these files alone until it's merged)

| What | Branch | Waits for |
| --- | --- | --- |

Merged: Redbark Hollow (track 6, pull request 1) in build 6; it has no sound of its own yet. The camera kept out of trees (pull request 2) in build 7. Time of day and fog (pull request 4) and the Riviera Keys upgrade (pull request 3) in build 9. The Midnight Skyway upgrade (pull request 5) in build 10. Solid redwoods, the loading screen and Exit Game (pull request 6), and the Icefall Pass ski resort (pull request 7) in build 11. Build 12 (cloud side): no trap beside the hollow log, solid-looking log ends, a put-back for a car that tries to drive but goes nowhere, and LICENSES.txt in the zip. Build 13 (cloud side): the loading screen looks inside logs and tunnels, marks/hitches.log, put-backs in a race come back as a ghost, the finish (results, the car drives on), no slide energy and a full energy bar that glows, ways back into play on Redbark Hollow, and laps that have to go by the alternate route. Build 16 (Claude Code, all in one merge of `cc/brands`): FINAL LAP, the garage at the start of the High Line, the energy bar, a wider AI field and no way out of the sea tunnel; the Riviera Keys roadside; eight new cars, and AI racers in all 11; tracks as text files, a checker and the test track Tumble Yard; the map viewer; Redbark Hollow from a text file; Rustfall Waste City (map 7), rebuilt from a text file; three makes of engine and their signs; and braking that pays energy, with a harder boost. Builds 14 and 15 were never recorded on main. Since build 16: the energy boost works weakly off the road (pull request 8).

Left over from build 16:

- **Redbark Hollow's old C#:** once the text file version has been driven, delete `TrackDefinitions.RedbarkHollow.cs`, the `-- laid=code` switch and the comparison in `Check.cs.txt`, and let the test scenes that call it read the file.
- **Rustfall Waste City:** next is a pipe to drive upside down in, on the flats at 3,700 to 4,060 m, once Pipe Oval has been driven. The scrap look has to draw it (`PipeLook`), and the flats are too short for one that is straight: about 100 m to close, and 360 m to unroll and 300 m to narrow again.
- **A map with sharp turns right after the start**, where saving the start boost beats spending it at once. An idea from Sojun, for later.
- **AI racers in a pipe** keep to the lower part of it. Taking the walls and the ceiling, where the pads are, is still to do.
- **`snow-sound`** lets you hear the other cars. Merged now, it uses the new engines too. A clip of all 11 is on `cc/engines-demo`.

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
   (`ForestProps.Pillar`), and so are the spruces on Icefall Pass since build 22. The lighthouse on Riviera Keys (`CoastOffRoad.cs`)
   still uses a cylinder. Not checked whether cars fall through there.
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
- **Forks and merges on the other maps:** Redbark Hollow and Rustfall draw a road edge right through the place where the routes meet, as Icefall Pass did (from the code, not looked at yet). `RoadJoin.cs` and `ForkSigns.cs` are made to be shared; each map's road shader has to read the two new numbers first.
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
  needs a road that holds the car. Pipes do that now (Pipe Oval); open road doesn't yet.
