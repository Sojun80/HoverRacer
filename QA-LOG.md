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

## Fixed bugs, checked again

| Bug | Fixed in | Checked | Result |
| --- | --- | --- | --- |
| Pocket before the hollow log, Redbark Hollow | 12 | build 12, `Pocket` test, no window | Gone in the test: with `aim=1`, 18 of 18 cars got out in 5.2 s or less. Not driven by hand yet |
| The hollow log's open ends | 12 | not yet | Needs a look in the game |

`Held` test, build 12: cars rocking or holding reverse in a box are put back after 4.0 s, and a parked car is left alone.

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
