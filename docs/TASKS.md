# How the work is split

Two people, **A** and **B**. Both present data structures and Unity code.

The game was first written as a whole, with AI assistance, and then split into two halves. Each person uploads one half from their own account and presents it. The halves need each other, so the game opens once both are merged.

| Who | Branch | Topic | Contents |
|---|---|---|---|
| A | `feature/train-and-world` | Stack | `ArrayStack`, `docs` |
| A | | Doubly linked list, ring buffer | `DoublyLinkedList`, `RingBuffer`, `InsertionSort`, `LinkedMergeSort` |
| A | | Undo and redo with stacks, BFS | `Simulation/Track`, `TelegraphFeed`, `Phrases` (sorted array, binary search) |
| A | | The train, riders, rewinding | `Simulation/Train`: wagons and their levels, `TimeCompass` |
| A | | Unity side | `GameDirector`, views, `Runtime/UI`, `UI/`, `Scripts/Editor`, `Prefabs`, `Data`, `Art`, `Blender`, `Scenes`, settings |
| B | `feature/data-and-session` | Queue | `RingQueue`, `BannedApiTests` |
| B | | Heap, sorting | `MinHeap`, `MergeSort`, `QuickSort`, `TopK` |
| B | | Passengers, market, Dijkstra | `Simulation/Station`, `Simulation/Market`, `Simulation/Route` |
| B | | Rules of the game, ScriptableObjects | `GameSession` with saving, freight stops, `Runtime/Definitions` |
| B | | Play Mode and translation tests | `Tests/PlayMode`, `PhrasesTests`, `GuideTests` |

Tests travel with the code they check. An earlier split into 12 smaller pull requests was closed and replaced by these two.

## Working rules

1. No direct pushes to `main`. Branch names look like `feature/topic` or `fix/topic`.
2. Small commits, and a `.meta` file always travels with its asset.
3. The other person reviews the pull request before it is merged.
4. We work in prefabs, not in the same scene at the same time.
