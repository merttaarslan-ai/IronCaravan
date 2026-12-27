# Iron Caravan: game design summary

## 1. High Concept

In a world that resembles 1887, an earthquake has cut the cities off from each other and only the old railway is left. The player drives the locomotive "Black Devotion", trades, holds off riders and connects six cities again.

**Genre:** 3D isometric railway and trading game. **Platform:** PC. **Engine:** Unity 6, URP, C#.

## 2. Core Loops

**Main loop**

1. **Station:** board the passengers in order and choose a route.
2. **Journey:** drive the train, load or unload at freight stops, shoot at riders.
3. **Market:** buy goods where they are cheap, sell them where they are expensive.
4. **Upgrade:** spend the gold on new wagons, wagon levels and the locomotive, and arrange the train.

A longer train carries more goods and passengers, so it earns more. Rider attacks grow as more cities are connected.

**Short loop inside a journey:** see the danger, shoot or brake, rewind time after a mistake, try again.

## 3. MVP

- 6 cities, 8 lines, 5 freight stops, 11 goods
- 4 kinds of vehicle (locomotive, cargo, passenger, armored) with 3 levels each
- Rider attacks in 3 kinds of wave, and wagons that can be cut off and coupled again
- Rewinding the last 10 seconds, 15 with the clock upgrade
- A market with a sortable table
- One track-laying puzzle in the canyon, with undo and redo
- Saving at stations, English and Turkish

| Mechanic | Data structure |
|---|---|
| Adding, losing, recoupling and moving wagons | Doubly linked list |
| Platform line, telegraph messages, rider waves | Queue (circular array) |
| Undo and redo in the canyon, Back in the menus | Stack |
| Rewinding time | Ring buffer |
| Market table, arranging wagons, leaderboard | Insertion, Merge and Quick Sort |
| VIP passengers, scheduled events | Min-heap (priority queue) |
| Fastest route | Dijkstra and BFS |

## 4. Win / Lose Conditions

**Win:** reach all six cities by train. The last one, Skyhaven, first needs the canyon puzzle solved to open its line.

**Lose:**

1. **Robbery:** riders cut a coupling and the player arrives without the lost wagons. The third robbery ends the game.
2. **Bankruptcy:** the player has no wagon left and not enough gold for the cheapest one.

Shooting the riders, backing up to recouple or rewinding time prevents a robbery. After winning, the player can keep trading and can no longer lose.

## 5. Visual and Auditory Style

**Visual:** a comic book look with dark outlines, our own low-poly models and a fixed isometric camera. Green forest, grey and red rock and tiled roofs stand on beige steppe. The black, red and brass locomotive always draws the eye first. The interface uses short text, coloured goods icons and key signs.

**Auditory (planned, not in this version):** steam and rail sounds that follow the speed, a whistle at departure, telegraph clicks, hooves when riders come and reversed sound while rewinding. Calm music at stations, faster music during attacks.

## 6. Out of Box (out of scope)

- Quests and road events (herds, rocks, barricades): we built them, then removed them to keep the game simple
- Multiplayer
- The full five-chapter story, cutscenes and voice acting
- Walking around outside the train
- Laying track anywhere on the map (only in the canyon puzzle)
- Steam Deck and mobile versions
- Realistic train physics and derailing
