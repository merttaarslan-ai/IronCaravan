# Iron Caravan

A 3D isometric railway and trading game. Every mechanic runs on a data structure we wrote ourselves.

The Great Earthquake cut six cities off from each other. As engine driver Nevra Demirci you take the locomotive "Black Devotion", carry passengers and goods, hold off riders and connect the cities again.

**Engine:** Unity 6 LTS (6000.3.30f1), URP, C#. **Platform:** PC. **Languages in the game:** English and Turkish.

- [Game design: high concept, core loops, MVP, win and lose conditions, style, out of box](docs/GAME_DESIGN.md)
- [How the work is split into 12 pull requests](docs/TASKS.md)
- [What replaced the built-in collections, and why](docs/DATA_STRUCTURES.md)

## What the player sees, what we wrote

| The player sees | We wrote | Class |
|---|---|---|
| Wagons that break off, get inserted and turn around | Doubly linked list | `TrainChain` |
| Platform line, telegraph messages, bandit waves | Queue (circular buffer) | `PlatformQueue`, `TelegraphFeed`, `BanditRaid` |
| Undo and redo while laying track, Back in the menus | Stack and Command | `TrackEditHistory`, `UIScreenStack` |
| Time Compass: rewind the last 10 seconds | Ring buffer (deque) | `TimeCompass` |
| Market table, Auto-Arrange, leaderboard | Insertion, Merge and Quick Sort | `MarketBoard`, `TrainChain`, `Leaderboard` |
| VIP passengers, scheduled world events | Min-heap | `VipLine`, `EventScheduler` |
| Fastest route suggestion on the map | BFS and Dijkstra | `RoutePlanner` |

## Open the project

1. Install [Git LFS](https://git-lfs.com) and run `git lfs install` once.
2. Clone the repository.
3. In Unity Hub choose Add, then Add project from disk. Use Unity **6000.3.30f1**.
4. Open `Assets/_Project/Scenes/World.unity` and press Play.

## Controls

| Key | Action |
|---|---|
| W / S | Forward / reverse |
| Space | Brake |
| 1 / 2 | Load the first / second good at a freight stop |
| Q | Unload the good the stop wants |
| Left click | Shoot at riders |
| R (hold) | Rewind time |
| Esc | Back, or pause |

## Structure

| Assembly | Contents | Knows Unity? |
|---|---|---|
| `Game.Runtime` | MonoBehaviours, input, views | Yes |
| `Game.Simulation` | Rules of the game | No |
| `Game.Collections` | Data structures and sorting | No |

Dependencies point downward only. `ProjectStructureTests` checks this.

## Team rules and how we check them

| Rule | Check |
|---|---|
| Write your own collections | `BannedApiTests` fails on `Stack`, `Queue`, `LinkedList`, `PriorityQueue`, `List.Sort`, `Array.Sort` and `OrderBy` in gameplay code |
| Pure C# core | `noEngineReferences: true` in `Game.Collections` and `Game.Simulation` |
| Thin MonoBehaviours | Rules live in `Game.Simulation`, components only bridge input and visuals |
| Zero-GC target | `JourneyStep_AllocatesNothing`, and the Profiler capture below |
| Data lives in assets | Wagons, goods, stations, stops and waves are ScriptableObjects in `Assets/_Project/Data` |
| No merge without tests | 117 EditMode and 16 PlayMode tests; run them in Window > General > Test Runner |

### Profiler capture

Taken in the Editor during a rider attack. Every script callback of the game shows 0 B in the GC Alloc column. Over 281 recorded frames, 276 allocated nothing in our scripts. The other five were single events: a telegraph message (at most 818 B) and riders appearing (at most 200 B).

![Unity Profiler, GC Alloc column at 0 B](docs/profiler.png)
