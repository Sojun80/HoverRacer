# Open work

Who has what, so the two sides don't do the same thing twice. Change this file in the same pull request
as the work. How it works: [tools/WORKFLOW.md](tools/WORKFLOW.md). Last checked: 2026-12-24, build 5 merged.

## Taken by the cloud side (leave these files alone until it's merged)

| What | Branch | Waits for |
| --- | --- | --- |
| Icefall Pass music and ice sounds, other cars' engines | `snow-sound` | Sojun to listen. No sound demos until then |
| Riviera Keys: a beach drop, a bridge gap, more linked slides | none yet | Sojun's pick of what to build first |
| Build 5: energy from speed, boost pads, quicker first slide boost (all merged) | main | GitHub to match, then the release |

Busy files: `src/audio/GameAudio.cs` (snow-sound). `HoverCraft.cs`, `CraftTuning.cs`, `ComputerDriver.cs` and the
Icefall Pass track file are free again now that build 5's branches are merged.

## Taken by Claude Code (leave these files alone until it's merged)

| What | Branch | Waits for |
| --- | --- | --- |
| Redbark Hollow, the forest map, track 6: built and tested. `TrackDefinitions.RedbarkHollow.cs`, `src/track/forest/`. No sound of its own yet, it uses the practice music | `cc/forest-map` | Sojun to drive it and say yes, then the cloud side merges it into a numbered build |

## Free, and a good fit for Claude Code on a Windows PC

The cloud side has no Windows and no graphics card, so nothing here has been checked on a real PC by an agent.

1. **Try `tuning.html` on Windows.** Open it in Edge and Chrome, open `craft.cfg`, change a number, save, and
   see that a running game picks it up. Fix what breaks. Files: `tools/tuning-page/`.
2. **Frame rate on real graphics cards.** FPS and GPU milliseconds on each big track at each DETAIL step, with
   the mirror on and off, on the fastest and the slowest PC around. `tools/test/Fps.cs.txt` measures it; Redbark
   Hollow and Icefall Pass are done on a Radeon RX 9070 XT (never below 400 FPS), the others and a slow PC aren't. Then make the worst spot cheaper.
   Files: `src/detail/`, `src/ui/GraphicsQuality.cs`, `src/ui/RearMirror.cs`.
3. **A network race between two real PCs.** Only copies on one machine have been tested. Check the firewall
   question, finding the host, a rematch, and one PC dropping out. Files: `src/net/`, `tools/release/RACE-ONLINE.txt`.
4. **Tidy `tools/release/README.txt`,** the player's readme in the zip. It grew build by build, and parts are out
   of date: the title, and "Best laps show in the menus for this session only" (they're saved now).
5. **Split the crowded files,** one per pull request, with no change in behavior (robot lap times stay identical).
   `src/net/NetSession.cs` and `src/ui/MainMenu.cs` are free now. Do track files only when a track is being worked
   on anyway, and `HoverCraft.cs` after the cloud branches above are merged.

## Ask Sojun before starting

- **Wall seams:** a leaning car sometimes catches on the joints between wall pieces, on all tracks. Smooth them out?
- **Keyboard steering:** keys are full steer or none, and the game is very hard on a keyboard. Ease them in?
- **Barrel roll:** Sojun's idea of side jets that hop the car up and sideways, to pass or dodge. A first version
  would go in the test space.
- **From the design plan, not started:** a camera that reacts more to speed, a live split against your best lap,
  medals per track, sector times, shields, a recharge lane.
- **Later tracks:** harder versions of Icefall Pass, and a wild skyline track with loops and wall riding. That one
  needs a road that holds the car, since gravity always points straight down today.
