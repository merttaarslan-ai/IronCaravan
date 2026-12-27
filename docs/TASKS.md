# How the work is split

Two people, **A** and **B**. Both present data structures and Unity code.

The game was first written as a whole and then split into 12 parts. The parts are merged **in this order**: each one depends only on the parts before it, so `main` compiles at every step.

| Part | Who | Branch | Topic | Contents |
|---|---|---|---|---|
| 1 | A | `feature/array-stack` | Stack | `ArrayStack` and tests, `docs` |
| 2 | B | `feature/ring-queue` | Queue | `RingQueue` and tests, `BannedApiTests` |
| 3 | A | `feature/wagon-list` | Doubly linked list, ring buffer | `DoublyLinkedList`, `RingBuffer`, `InsertionSort`, `LinkedMergeSort` |
| 4 | B | `feature/heap-and-sorting` | Heap, sorting | `MinHeap`, `MergeSort`, `QuickSort`, `TopK` |
| 5 | A | `feature/track-editor` | Undo and redo with stacks, BFS | `Simulation/Track`, `TelegraphFeed`, `Phrases` (sorted array, binary search) |
| 6 | B | `feature/station-market-route` | Queue, sorting, Dijkstra | Passengers, `Simulation/Market`, `Simulation/Route` |
| 7 | A | `feature/train` | Linked list, ring buffer | `Simulation/Train`: wagons and their levels, riders, `TimeCompass` |
| 8 | B | `feature/game-session` | Bringing the rules together, ScriptableObjects | `GameSession` with saving, freight stops (`FreightDock` uses `RingQueue`), `Runtime/Definitions` |
| 9 | A | `feature/world-view` | Splines, LateUpdate, object pool | `GameDirector`, `SaveFile`, `ObjectPool`, views of track, train, camera, riders and stops |
| 10 | B | `feature/menus-and-platform` | Screen stack, UI Toolkit | `Runtime/UI`, `UI/`, `PlatformView` |
| 11 | A | `feature/world-scene` | Prefab Variants, scene | `Scripts/Editor`, `Prefabs`, `Data`, `Art`, `Blender`, `Scenes`, settings |
| 12 | B | `feature/playmode-tests` | Play Mode tests | `Tests/PlayMode`, `PhrasesTests`, `GuideTests` |

**Every pull request has** green tests, a Big-O note and the Profiler capture.

## Working rules

1. No direct pushes to `main`. Branch names look like `feature/topic` or `fix/topic`.
2. Small commits, and a `.meta` file always travels with its asset.
3. The other person reviews the pull request before it is merged.
4. We work in prefabs, not in the same scene at the same time.
