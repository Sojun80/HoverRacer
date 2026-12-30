HOVER RACER - open edges build (Windows build)

HOW TO START
1. Unzip this whole folder (right-click the zip > Extract All). Use a
   new folder, or let it replace your old craft.cfg.
2. Double-click HoverRacer.exe. Nothing else needs installing.
Windows may show "Windows protected your PC": click "More info", then
"Run anyway".

MAIN MENU
The game opens on the main menu. Time Trial > pick a track (1 Oval,
2 Figure 8, 3 Riviera Keys, 4 Midnight Skyway, 5 Icefall Pass,
6 Redbark Hollow).
Test Space (under Developer) is the open floor with pillars and turn poles.
Move with arrows, D-pad or left stick; pick with Enter, Space or A;
back with Esc or B. The mouse works too.
While driving, Esc, P or Start pauses: Resume, Restart, Choose Track,
Main Menu. Best laps show in the menus for this session only.

START
GET READY shows for a second, then three red lights over the line
(3, 2, 1), then green for GO. You can't move until GO and the clock
starts at GO. Restarting leaves out GET READY. No countdown in the test space.
START BOOST: you start with 30% energy. Press the gas between 2 and 1 and
HOLD IT until green for more. Exactly halfway (1.5) adds 30%, and each
tenth of a second off costs 5%. Only your first press counts, and letting
go before green loses it.
Timings: [start] ready_time, step_time, boost_energy, boost_at and the
others there in craft.cfg.

WRONG WAY
Head back down the track for about a second and a flashing WRONG WAY
shows; it goes as soon as you turn the right way. Driving backward over
the line or a checkpoint never counts.

QUICK SWITCH (while driving, same numbers as the menu)
  1 ........ oval
  2 ........ figure 8
  3 ........ Riviera Keys
  4 ........ Midnight Skyway
  5 ........ Icefall Pass
  6 ........ Redbark Hollow
  ` ........ test space (the key left of 1)
  Tab ...... next one, in the menu's order: oval, figure 8, Riviera Keys,
             Icefall Pass, Midnight Skyway, Redbark Hollow, test space (gamepad: Y)

CONTROLS
  Throttle ........... W, Up arrow, or right trigger
                       (rolling backward, it brakes first, then pulls away)
  Brake / reverse .... S, Down arrow, or left trigger
  Steer .............. A D, Left Right, or left stick
  Drift .............. hold Space or Shift, or LB / RB, while steering
  Boost .............. hold Ctrl or Enter, or A (uses energy)
  Restart ............ R, or Back/View (on a track: back to the start line)
  Top speed +/- 10 ... = and - keys, or D-pad up / down
  Top speed normal ... 0 key, or D-pad left (changes last until you quit)
  Rear-view mirror ... M (on / off)
  Reload tuning ...... T (it also reloads on save)
  Pause menu ......... Esc, P, or Start
  Hide help .......... H
  Quit ............... Main menu or pause menu > Exit game, or Alt+F4

HUD
Mirror across the top (M turns it off). See-through gauges either side
of the car: speed on the left (blue, green, yellow, then pink above
your normal top speed), engine power on the right (orange past 100% in a
boost; a band inside shows the drift charge). The energy bar is at
the bottom, between the two. Minimap at the middle of the left edge.
If the frame rate drops on a slower PC, turn the mirror off or lower
[hud] mirror_resolution in craft.cfg.

RACES (Dec 24)
RACE on the title screen: you against up to seven AI racers. Pick the
track, laps (4 to start with), how many cars, EASY, MEDIUM or HARD, and
catch-up, which keeps the AI racers near you. You start at the back.
ALT LAPS is how many laps have to go by the track's alternate route. ALT 0/1
at the top right counts them. The game tells you when a lap has to be one, and
if you skip it then, the lap doesn't count and you drive it again.

NETWORK RACE: up to eight people, each on their own PC. Step by step,
with the Windows firewall question: see RACE-ONLINE.txt.
1. Put this same folder on both PCs. They need the same build (the number
   in the bottom left).
2. On one PC: NETWORK RACE > HOST A RACE. If Windows asks whether to let
   the game use the network, press Allow.
3. On the other: NETWORK RACE > JOIN A RACE. The race shows up by itself;
   pick it. If it doesn't, type the address the first PC shows.
4. The host picks the track, laps and AI racers, then START RACE. Everyone
   can pick a car and color.
Nothing shows up, or "No answer"? Both PCs must be on the same network. If
Allow wasn't pressed: Windows Security > Firewall & network protection >
Allow an app through firewall > Change settings, then tick HoverRacer.
The host's craft.cfg handling numbers count for everyone in the race.
Ports: UDP 24800 for the race, 24801 for finding it.

In a race: your place is bottom right with everyone's order above it. R or
Back puts you back on the road if you're stuck. You come back stopped, as a
see-through ghost that nobody can hit until you're up to speed (computer
racers too). Cars bump, but can't spin
or flip each other. Esc or Start opens a menu; in a network race everyone
else keeps going. Over the line the results come up and your car drives
itself on. Next race, the winner starts at the back. Races don't
change your time trial records or ghosts.

MOMENTUM
Keep the throttle down near top speed and your top speed slowly climbs,
about 2 km/h a second, up to 50 km/h past normal ("top" on the HUD).
Braking, lifting off or slowing down for any reason brings it back down
with your speed; a hard crash halves it.

DRIFT BOOST
Hold a slide, then let go of drift for a boost. Slide about half a second and the
jet circles turn orange (small boost); keep it going about 1.8 s and they
turn pink (big boost). Swapping sides starts the charge again. On the
throttle a slide keeps your speed but can't add to it; the reward is the
boost when you let go.

ENERGY BOOST
Hold Ctrl or Enter (A on a controller) to spend energy on speed: up to
45 km/h past your top speed, and about 4 seconds from a full bar. The bar
refills by itself in about 44 seconds. Slides give no energy, only their
drift boost. Speed fills the bar faster: at 90% of your car's full speed or more (Swift 279 km/h,
Kestrel 284, Kingfisher 288, Osprey 295, Condor 301, Magpie O 288, Magpie U 284,
Magpie X2 297, Lyrebird 287, Magpie 283, Magpie Offset 289; the cyan mark inside the speed gauge) arrows run
along the bar and it fills in about 10 seconds (Swift 14, Kestrel 12, Osprey 9, Condor 7, Magpie X2 8,
Magpie O, Magpie U and Lyrebird 11). Not while
you boost. You start with 30%, more with a well timed start. A full bar runs with colour, and so do the
gauges beside the car, until you use it: energy that comes in while it's full is wasted. With the bar almost empty (under the small mark)
it won't start. Nothing is
spent in the air. Off the road the boost is weak: it helps a slow or stuck
car get going, but does nothing for a fast one. Settings: [energy] in craft.cfg.

THE TRACKS
Oval: about 970 m, two straights and two banked left turns.
Figure 8: about 1,540 m. Tight hairpin at the north end, wide smooth
sweeper at the south end, and a jump over the other road at the
crossing, with 100 m of straight road after it to land on. You need about 150 km/h to clear it; come up short and you're
put back at the last checkpoint.
Riviera Keys: about 4,250 m round a sunny island, track 3. Marina, an
old town with five linked slides and a hairpin, a hotel you drive through,
a clifftop with an open edge, a tunnel and a 7 m drop onto the beach, then
either the bridge with its raised drawbridge (a 20 m gap; about 100 km/h
clears it) or the aquarium and undersea tunnel (the alternate route, narrower), and a
lighthouse corner. Drop into the sea and you're put back at once.
  Past buildings, one continuous blue and white fence (2.6 m tall,
  clear on top) runs along the road, set back so the grass or sand in
  front stays open (it also shields the palms). Other barriers: the outside of the hairpin and the
  lighthouse
  corner, and leading into tunnels. Inside a tunnel the wall is the
  barrier; tunnel exits are open. Everywhere else, the bridge included,
  you can leave the road. Grass and sand are slower (about 150 km/h at
  most), slide more and build no drift charge. Drop off an edge or into
  the sea and you're put back on the road just before where you left.
  The inside of the lighthouse corner has solid boulders with gaps you
  can thread. A cut counts if you drive through every checkpoint;
  miss one and you're put back. Trees and palms aren't
  solid yet.
  Light blue puddles are slippery and the sand patch on the beach strip
  drags; steer round them. Settings: [surface] in craft.cfg.
Midnight Skyway: about 4,400 m of night city, the hard one. It drops
from the start to street level, swings through five linked slides between
the buildings, climbs round the Halo tower and forks on the rooftops.
Main route: down through a hotel, four linked slides over the plaza, a
tight left, the food court hairpin and four more slides. Alternate route
(green on the minimap, on the right): the High Line starts through a garage, stays on the roofs,
up to about 80 m above the main road, then falls through more slides and a second garage.
It's narrower and about half a second quicker if you drive it clean. The top
right shows your best lap by each route. On the rooftop bend the outside
edge is open: you can slide onto the roof beside it, but past the red
lip you fall.
Icefall Pass: about 3,900 m over a snowy mountain. A village street, a
climb through two hairpins, a jump over a crevasse (about 130 km/h clears
it), then the Chute: three linked bends with curved ice walls. Go in fast
and the car rides up the outside wall; slow down and it comes back down.
Then a fork: the frozen lake, all ice and wide open (main route), or on
the right the Glacier Cave, a narrower ice tunnel and about as quick.
The last corner is the Bowl, one tall ice wall in front of the crowd.
  Blue shiny patches on the road are slick: the car slides wide on them.
  Snow beside the road slows you down like sand; you can cut across it.
  Trees and rocks close to the road are solid.
Redbark Hollow: about 3,600 m through a forest of giant redwoods. Four
linked slides uphill, a drive through a hollow log, then a fork: the creek
road, with water on it (main route), or on the right the High Walk, a
narrow wooden road up in the treetops. The High Walk is about a second
quicker, but its edges are open: fall off and you're put back up on it.
Then two hairpins, a jump over a gully (about 130 km/h clears it), the long
drop back to the sawmill and one long slide round the mill pond.
  You can cut the corners over the forest floor, which slows you down.
  Mind the lone giant trees standing in the cuts: they are solid.
  The camera moves in closer rather than going inside one (build 7).
  Jump the fence and you're put back on the road after a second. Stuck
  against something for 3 seconds, or lost for 5, and you're put back too.
On every track, holding the throttle against a wall for 2 seconds
without moving puts you back at the last checkpoint.
Leave the road for a second and you're put back at the last checkpoint
(except on Riviera Keys, Icefall Pass and Redbark Hollow, where you can
drive off it).
Top left: FPS, then GPU (milliseconds the graphics card took per frame).
Lap times show top right.
In a race, snowmen cross the village street and the frozen lake (OBSTACLES in
the race menu). DEBUG MODE in the main or pause menu puts them in a time
trial too.

TUNING (craft.cfg next to the .exe, saves apply live)
  Tighter drift turns ............ [jets] drift_turn_push
  Steering in the air ............ [jets] air_control
  Quicker side swaps ............. [jets] swap_push, swap_kick
  Coasting slow-down ............ [drive] coast_share (every car), coast_drag, coast_stop
  Off-throttle slide slow-down ... [steering] slide_coast_drag
  More or less slide ............. [steering] grip, [drift] grip
  Drift boost strength ........... [boost] push_1, push_2, time_1, time_2
  Drift boost charge times ....... [boost] charge_time_1, charge_time_2
  Energy boost and refill ........ [energy] boost_time, push, offroad_push, refill_share (all of it), refill_time, fast_share, fast_refill_time, start_level
  Timed start and countdown ...... [start] boost_energy, boost_at, boost_window, boost_edge, ready_time, step_time
  Slide speed loss on throttle ... [steering] slide_speed_loss
  Size of the drift pop .......... [drift] hop, bump_height
  Momentum climb and ceiling ..... [momentum] climb_rate, max_extra
  Momentum losses ................ [momentum] brake_loss, lift_loss
  Camera distance at speed ....... [camera] speed_catch_up
  Camera distance and height ..... [camera] distance, height
  Mirror on / sharpness / rate ... [hud] mirror, mirror_resolution, mirror_every
  Gauge size and see-through ..... [hud] gauge_size, gauge_opacity, map_opacity
  Off-road, puddle, sand slowdown  [surface] offroad_*, water_*, sand_*
  Slick ice, bobsled runs ........ [surface] ice_*, run_*

Drift (Dec 24): a drift now holds a slide by itself, so it works on gentle
bends too. Let go of the stick and the craft stays sideways and curves
gently; steer in to tighten the line, or out a little to open it. Steering
into the slide charges the boost at full speed, a wide slide at 40%.
To go back to the old drift, see the note under [drift] in craft.cfg.

Detail (Dec 24): the title and pause screens have a DETAIL row with five
steps: PLAIN, LOW, MEDIUM, HIGH and MAX. Pick it and press left or right.
Your choice is saved between runs; a first run starts on MEDIUM.
PLAIN is the look the game had before. Each step adds more, cheapest first:
LOW adds sea glints, sky reflections and a soft glow on the coast, and the
first extra boat and building detail. MEDIUM adds longer, softer sun shadows
and more scenery. HIGH adds shadows from the small scenery pieces and
shading in corners. MAX adds a sharper shadow map
and 4x anti-aliasing, and costs the most.

Edges (Dec 24): where the bridge and the marina quay have no barrier, the
concrete strip past the kerb is solid and level with the road. Past it is
the drop into the sea. The yellow checkpoint posts are gone; checkpoints
still have to be driven through.

Midnight Skyway jump (Dec 24): the hill after the Prism Arcade now climbs
twice as high to a lip. Fly off it and land back on the road, which carries
on after a gap (see below).

Dec 24, evening build:
- Sound and music: car, slides, boosts, walls, start lights and laps, plus an
  original track for each big map. MUSIC and EFFECTS volume (0 to 10) are on
  the title and pause screens and saved between runs. [sound] in craft.cfg
  balances the car sounds.
- New road surfaces on Riviera Keys and Midnight Skyway above PLAIN.
- Lap number on the screen, and a lap board over the start line from lap 2.
- Midnight Skyway jump: an 82 m gap after the lip. Be over 200 km/h at the
  edge; miss it and you're put back on the run-up. The three turns after the
  landing are sharper.

Ghost (Dec 24): a see-through car replays your best lap. On lap 1 it's your
best first lap, after that your best lap on either route. GHOST on the track
list and the pause menu turns it on or off. Best times and ghosts are saved
per track and survive a restart; if a track's layout changes, its best time
starts fresh.

Dec 24, late build:
- Midnight Skyway: fixed the invisible hit after The Drop. It was the car's
  nose catching a seam in the road on landing; the craft now levels itself
  to the road after a hop. Wall hits cost what they did.
- The car is the Kingfisher. Its engine is the old one with less hiss and
  crackle. Press E (or D-pad right) while driving to switch between "Less
  hiss" and "Even less hiss"; also on the pause menu, and saved.
- Yozora Yokocho, a Japanese food court, around Midnight Skyway's hairpin.

Credits: the Japanese sign lettering is drawn from outlines of Noto Sans
CJK Bold, licensed under the SIL Open Font License 1.1. The game runs on the
Godot Engine and the .NET runtime: their copyright and license notices are
in LICENSES.txt.

Build number and marks (Dec 24): the build number is in the bottom left of
every screen. If something odd happens, press F9 (or press the right stick
in) right away: the game saves a screenshot, where you were and the last
8 seconds of driving as one small zip. Pause, choose OPEN MARKS FOLDER, and
drop the zip into the chat. The game never sends anything by itself.
If the game ever stalls for a moment, the same folder has hitches.log: one
line per stall, with where you were and whether the graphics card was
building shaders then. Drop that file into the chat too.

Eleven cars: pick one on the CAR row, on the title screen or the track list
(left and right, controller too). It's remembered, and each car has its own
best times and ghosts. A new player starts in the Swift; a car you've
picked stays picked.
- Swift (light), the one to start with: quickest off the line, sharpest in
  turns, lowest top speed, small slide boosts. Wall hits cost it the most.
- Kestrel (light, two prongs): quick exits. Its first slide boost comes early,
  so let go on orange and set up the next turn.
- Kingfisher: the all-rounder, unchanged.
- Osprey (heavier, one big engine): holds its speed in long slides. Commit
  early and wait for pink, its first boost takes longer.
- Condor (heavy, big engines), hard to handle: slow to get going and turns
  wide, then the highest top speed and the biggest slide boosts. Steadier
  over sand and rough ground.
- Magpie O (raised turbine): quick launch, and a short, strong energy boost.
- Magpie U (engine underneath): brakes late and swaps slides fast. Keep your
  slides short.
- Magpie X2 (heavy, twin turbines): slow to turn, strong on rough ground.
- Lyrebird (two rings): holds a clean line at speed. Its energy boost lasts
  longest, its slide boosts are small.
- Magpie (light, a sidecar): lively steering. Wall hits cost it a lot.
- Magpie Offset (sidecar and booster): smooth slides, early second boost.
In craft.cfg each car's own numbers are in its sections at the end: the
Swift's in [light.xxx], the Condor's in [heavy.xxx], and the others' go by
their names, such as [kestrel.xxx], [magpie_x2.xxx] and [lyrebird.xxx].

Tuning page: open tuning.html (Edge or Chrome), press Open craft.cfg and pick
the one in this folder. It explains each number, checks what you type and
saves into the file; a running game picks it up within half a second.
