# Tracks as text: a guide for AIs

A track is one file here, one step of road per line, in driving order. The game reads `NAME.track` at the start and
lays the track again when you save it (no rebuild; not during a race). With a mistake in it the old track stays and
the screen names the line. Change one line and only that part changes: positions belong to steps and sections, and
`?` keeps the loop closed.

    tools/check-track.sh NAME              check it and drive it: about 25 seconds, under a page. Add --no-drive for 3 seconds
    tools/check-track.sh NAME --picture    also from above, in dist/tracks/ (only when you need to look)
    "$GODOT" --path . -- track=NAME        drive one that isn't in the menu

**Steps.** Metres, degrees, and heights in metres. `#` starts a comment.

| Line | Means |
|---|---|
| `straight 120` | `?` instead of a length: worked out so the loop closes. Use two, pointing different ways |
| `left 90 r60` / `right 90 r60` | degrees and radius. One turn may be `right ? r60` |
| `jump 30 drop 4` | 30 m without road, landing 4 m lower. It makes its own ramp in the 60 m before (`kick 14` % at the lip, `ramp 60` long) and comes back to the old height after it (`landing 60` m or more). `runup` is where a car that missed is put back. `bare`: no ramp, use `height` lines |
| `tunnel 80` | a straight with a roof |

After any step: `up 4` or `down 4` over its length, `width 16` from there on. After a turn: `bank 12` tilts into the
bend (`ease 25` m in and out), `brake` marks a braking corner. `tunnel` puts a roof over it.

**Extras** go under the step they belong to (indent them).

| Line | Means |
|---|---|
| `width 16 at 20 over 40` | from 20 m into the step, narrowing over 40 m; stays until the next width |
| `width 16 from start to end-20` | the same, said by where it starts and where it is all the way there. `to` may lie in another section |
| `height 12 at end-30 curve 90` | the road is at 12 m there; slopes run straight between such points, rounded over `curve` metres |
| `wall 8` · `wall left 0 from 10 to end` | all walls from here on · one stretch, open on the left. `here` = this whole step |
| `pad at 30 left 3` | boost pad 3 m left of the middle (`long 16`, `wide 3.8`). In a pipe `turn 180` instead puts it that many degrees round the wall, right positive: 180 is the ceiling |
| `pipe from start to end` | the road's sides curl up until they meet overhead, and a car can drive all the way round. See Pipes below |
| `water from 20 to 60 right 4 wide 6` | also `sand`, `ice`. No `wide` = the whole road |
| `checkpoint at 50%` | leave all of them out to have them spread evenly |
| `tunnel from 10 to Hook.end` | a roof over any stretch (`high 9`) |
| `scenery pines left out 12 every 14` | `pines`, `rocks`, `poles`, `arch`. Both sides unless you say one |
| `brand Drumlok board left at 40 out 6` | a sign of an engine maker, `Varrow`, `Ilumeen` or `Drumlok`. `board` on posts, `arch` over the road, `wall` for a row of low boards on the wall, `flags`. It takes the style of the map. Boards and arches are solid: keep them off the inside of a turn, off the other route and clear of turn arrows |
| `giant left at 50%-24 out 13 radius 3.4` | only with `look forest`: a lone redwood in a corner cut, `out` metres past the road's edge |
| `mark log from 40 to 94` | only with `look forest`: where a large thing built in C# stands. `log`, `pond`, `mill`, `creek` (from, to), `ford1`, `ford2` (at) |

**Places:** `20` = metres from the step's start, `end-20`, `50%`, `50%-24`, `Hook+10` and `Hook.end-10` from a section's ends.
Without a place, a `width`, `height`, `pad` or `checkpoint` is at the step's end; the others cover the step.

**At the top:** `track My Name`, `width 24` (22), `walls 8` (4), `height 30` (4), `checkpoints 8`. What is in
brackets is used when you say nothing. `section Hook` names the steps after it: one word, so "tighten the hook" is one line to find.

**Looks:** `look forest` at the top gives Redbark Hollow's redwoods. The woods, ferns, light, fences and signs place themselves along the road
(C#, `src/track/forest/`), so an edit also moves a few plants near it. It needs an alternate route (it becomes the wooden deck), one jump (the gully) and every mark.

`look scrap` gives Rustfall Waste City: ground of slag and rust under and beside the whole road, rails, heaps, stacks of cars, lamps, rain and turn signs,
all placed along the road (C#, `src/track/scrap/`). `flood 30` at the top is how high the water stands. With this look there are more extras. Each takes
places like the others, may run on into later sections, and needs `left` or `right` (`yard`, `cliff`: both sides without):

| Line | Means |
|---|---|
| `yard right from 20 to end+90 wide 40` | flat ground to drive on beside the road |
| `cliff left from 0 to end floor 24 out 7` | the ground falls away to 24 m high, 7 m past the road's edge |
| `bridge from 40 to 135` | the road stands clear of the ground, so another road can go under it |
| `cut right from Heap+130 to end+45 width 8 hump 3` | a paved short cut on that side, in one even curve; `hump` raises its middle as a ramp. Across a turn, start and end it 40 to 70 m out on the straights, or it's too tight to pay |
| `machine crane right at 10 out 26` | beside or over the road at a place: `dragline`, `truck`, `dozer`, `crane`, `excavator`. Along it, `from` and `to`: `conveyor`, `crusher`, `drum`, `furnace`. `out` = metres from the road's edge |

**Bowls** (with `look scrap`): `right 150 r85 bowl 112` curls the outer wall up to 112 degrees, on a floor 7 m to each side (`floor 7`). No bank or walls of its own. It needs
60 m of road before it and 205 m after, turning nowhere else. Keep the road 36 m wide where it ends and only then narrow it: cars come down far out. A rail starting there would trap them outside.

**Pipes** (any look but `scrap` for now): `pipe from 0 to end round 13 close 110 open 360 narrow 300`. `round` is the radius. The sides rise and shut over the first `close` metres. At the end
the pipe unrolls into flat road over `open` metres, 77 m wide, which narrows to the road's own width over `narrow`. In between it holds a car at speed anywhere; one slower than about 100 km/h slides round to the bottom.
Leave 40 m clear to the right of the unrolling part and 60 m to the left. It has no walls of its own to add, can't cross the start line or share road with a bowl. Example: [pipes.track](pipes.track). After a change: `tools/build.sh --check-only --test "PIPE mode=9"`.

**Turn signs:** `signs` at the top (`look scrap` has them already). One yellow arrow = easy, two orange = tight, three red with BRAKE boards = a turn marked `brake`. They follow the turns by themselves.

**Alternate route:** last in the file, `alternate Shortcut from Fork+60 to Join+110 width 12`, then its steps. It leaves
to the right and comes back from the right: begin with `right 22 r120`, end with `right 14 r120` and `straight 6`, and
give it its own `?`s. `raised` after the width: falling off puts the car back. `height 72` before its first step and `height 50` after its last
set its own heights there, instead of the main road's. The main road has to be 28 m wide or more at both ends, and straight and unbanked for 100 m from each.

**Good to know:** the lap starts pointing north. All right turns minus all left turns make 360. Heights add up to nothing,
or the last stretch brings the road back by itself. Leave 64 m straight before the line for the grid. Follow the track
rules in [CLAUDE.md](../CLAUDE.md): real height changes, changing widths, original courses.

**Example**, all of [tumble.track](tumble.track) (2.4 km, not in the menu):

```
track Tumble Yard
width 24

section Line
straight ?
  scenery poles right out 6 every 30
section Sweep
right 95 r70 bank 10 up 6
section Hop
straight 150
  scenery pines out 10 every 14
jump 30 drop 4
straight 130
  wall 8 from start to end        # where a fast car comes down
  scenery rocks left
section Cellar
right 70 r60 bank 8 down 6 tunnel
tunnel 40
section Fork
straight 190 width 32
  pad at 150 left 4
section Weave
left 50 r55 bank 8 width 18
right 85 r50 bank 8
left 60 r55 bank 8
  water from 20 to end-10 right 4 wide 6
section Join
straight 200
  width 32 at 40 over 40
  width 20 at end-20 over 20
section Hook
right ? r45 bank 10 brake
straight ?
right 90 r60 bank 9
section Home
straight 100
  width 24 at 0

alternate Shortcut from Fork+60 to Join+110 width 12
right 22 r120
straight ?
left ? r60 bank 6
straight ?
right 40 r60 bank 6
straight 20
right 14 r120
straight 6
```
