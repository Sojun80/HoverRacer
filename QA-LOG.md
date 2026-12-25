# QA log

Bugs found by the QA session, which reports and doesn't fix. Known work is in [OPEN-WORK.md](OPEN-WORK.md).
How bad: **high** stops or ruins a race, **medium** gets in the way, **low** is looks only.

## Open bugs

### 1. The Swift's description runs off the right edge of the main menu

- **Build:** 12 (`55a8bed`), run from source
- **Track:** none, main menu
- **Spot line:** `build 12+dev-55a8bed` (the menu shows only the build)
- **What happened:** the line under SWIFT stops at "Wall hit" at the window's edge. The whole text is "The one to
  start with. Quick off the line, sharp in turns. Wall hits hurt it more."
- **How to repeat:** start the game in its normal 1600 x 900 window with the Swift picked on the CAR row.
- **How bad:** low
- **Not checked yet:** the other two cars, other window shapes, the track list
- **Screenshot:** ![The Swift's description cut off at the right](qa/001-swift-text-cut-off.png)

### 2. Icefall Pass: the snow over the glacier cave isn't solid, and cars fall under the map

- **Build:** 13 (`e512d9d`), and 12. Build 10 has the same hole, so the ski resort didn't cause it
- **Track:** Icefall Pass, inside the lap, past the cave's entrance
- **Spot line:** `Icefall Pass   build 13+dev-e512d9d   alternate route 282 m   x 853.9  y 35.0  z -310.4   heading 5°`
  (already falling; the last solid ground is near x 850, z -347)
- **What happened:** the snow is drawn there, but there is nothing solid under it. The car sinks through, falls about
  40 m under the map for 2 seconds, and is then put back on the road ("Under the ground: back on the track").
- **How to repeat:** near the fork (main route, about 2,050 m) leave the road to the right at about 45 degrees and keep
  going straight on over the snow. Happened with the Kingfisher and the Condor, from 100 km/h.
  With the test: `PLAY.tscn --fixed-fps 60 -- mode=5 m=1024 side=1 angle=45 kmh=100 secs=8`
- **How big:** on that side of the cave there is nothing solid from about x 760 to x 870, z -340 to z -200
- **How bad:** medium. The game always puts the car back, but it's easy to reach and looks broken
- **Screenshots:** just before, and under the map:
  ![Still on the snow](qa/002-icefall-before.png) ![Under the map](qa/002-icefall-under-the-map.png)

## Seen, but not confirmed

- **Icefall Pass near x 640, z -32:** two cars fell there in the bare copy of the track. Three tries in the real game didn't repeat it.
- **Icefall Pass, a spruce near x 529, z -51:** one car in 1,169 fell through beside it in the bare copy of the track (build 13). In the
  real game none of 1,184 throws off the road did (Kingfisher). This is for OPEN-WORK item 6, which asks about the round trunks there.

## Fixed bugs, checked again

| Bug | Fixed in | Checked | Result |
| --- | --- | --- | --- |
| Pocket before the hollow log, Redbark Hollow | 12 | build 12, `Pocket` test, no window | Gone in the test: with `aim=1`, 18 of 18 cars got out in 5.2 s or less. Not driven by hand yet |
| The hollow log's open ends | 12 | build 12, pictures | Gone: both ends look like solid wood from the front, the back and beside the road |
| Cars drop through the ground beside a tree, Redbark Hollow | 13 | builds 10, 12 and 13, same tests | Gone. Close passes by the lone giants: 111 of 1,560 fell in build 12, 0 of 1,560 in build 13. Throws off the road in the real game: 21 of 960 in build 12, 1 in build 13, and that one is a fair put-back from the gully. Not driven by hand |

`Held` test, build 12: cars rocking or holding reverse in a box are put back after 4.0 s, and a parked car is left alone.

## Checked, nothing wrong

- **Stuck spots, build 12:** 5,598 cars dropped 10, 25 and 45 m off the road on Redbark Hollow and Icefall Pass. None was stuck for good.
- **The two new ski resort fences, build 12:** none of 1,756 cars went through. A few went over the top, 3.2 m up or more, most of them from the
  hill above.
- **The lone giants, build 12:** in 104 close passes neither the car nor the camera went into a trunk.

The tests named `PLAY` and `ONE` are in [qa/tests](qa/tests). Copy them into a scratch copy as [WORKFLOW.md](tools/WORKFLOW.md) says for the others. They drive the
real game and save laps, so point `APPDATA` at an empty folder first.

## Frame rates

Build 12, GeForce RTX 5070 Ti Laptop, 1920 x 1080 window, `Fps` test (6 s a step on Riviera Keys, 5 s on the others), through
remote desktop, plugged in. Average FPS, with the slowest 1% in brackets. The test leaves out nearly all of the game's own work and
draws the mirror only now and then, so real play is slower.

| Map | PLAIN | LOW | MEDIUM | HIGH | MAX |
| --- | --- | --- | --- | --- | --- |
| Riviera Keys | 1813 (240) | 1306 (476) | 1121 (516) | 895 (292) | 689 (307) |
| Midnight Skyway | 1655 (416) | 1389 (951) | 1204 (399) | 956 (305) | 762 (204) |
| Icefall Pass | 1151 (140) | 1044 (448) | 872 (445) | 680 (366) | 532 (322) |
| Redbark Hollow | 1112 (133) | 924 (353) | 721 (371) | 514 (425) | 356 (301) |
