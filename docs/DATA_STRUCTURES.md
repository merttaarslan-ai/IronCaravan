# Data structures

The gameplay code uses no built-in C# collection, no LINQ and no reflection. These places used them during development:

| Before | Now | Cost |
|---|---|---|
| `Dictionary` inside `MinHeap` | An array by number: `_slots[number]` holds the item's place in the heap | Find O(1), change priority O(log n) |
| `Dictionary` for translations | An array sorted with our Merge Sort, and binary search | Build O(n log n), find O(log n) |
| `Dictionary` and `List` in the train view | A plain array of at most 10 vehicles, searched from the start | O(n), n is at most 10 |
| `List` while drawing track | Arrays whose size is calculated first | O(n), no growing |
| LINQ in the Editor code | A small helper method | |
| Reflection in the Editor code | Unity's `SerializedProperty` | |
| `Dictionary` while importing models | Sort corners by position and number the equal neighbours | O(n log n) |

## Questions we expect

- **Why does the heap want a number?** When Dijkstra finds a shorter way to a station it lowers that station's priority, so it must know where the station is in the heap. Station numbers start at 0, so an array is enough. Without numbers the heap searches from the start: O(n).
- **Why does the compass sometimes hold 750 records?** It starts with 10 seconds x 50 Hz = 500 records. The clock upgrade makes it 15 seconds. The structure is the same ring buffer.

## Used, but not mentioned in the course slides

UI Toolkit, saving with `JsonUtility` and our own shaders. None of them replaces a data structure. Editor tools and tests may use the built-in `List`; they are not part of the game.
