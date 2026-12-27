# Görev dağılımı

İki kişi: **A** ve **B**. İkisi de hem veri yapısı hem Unity tarafı yazar.

Oyun önce yapay zekâ yardımıyla bütün olarak yazıldı, sonra iki yarıya bölündü. Herkes bir yarıyı kendi hesabından yükler ve onu anlatır.
Yarılar birbirine ihtiyaç duyar: oyun ikisi birleşince açılır.

| Kim | Dal | Ne anlatır | İçerik |
|---|---|---|---|
| A | `feature/train-and-world` | Stack | `ArrayStack`, `docs` |
| A | | Çift yönlü bağlı liste, ring buffer | `DoublyLinkedList`, `RingBuffer`, `InsertionSort`, `LinkedMergeSort` |
| A | | Stack ile geri al/yinele, BFS | `Simulation/Track`, `TelegraphFeed`, `Phrases` |
| A | | Tren, haydutlar, geri sarma | `Simulation/Train`, `TimeCompass` |
| A | | Unity tarafı | `GameDirector`, görüntüler, `Runtime/UI`, `UI/`, `Scripts/Editor`, `Prefabs`, `Data`, `Art`, `Blender`, `Scenes`, ayarlar |
| B | `feature/data-and-session` | Queue | `RingQueue`, `BannedApiTests` |
| B | | Heap, sıralama | `MinHeap`, `MergeSort`, `QuickSort`, `TopK` |
| B | | Yolcular, market, Dijkstra | `Simulation/Station`, `Simulation/Market`, `Simulation/Route` |
| B | | Oyun kuralları, ScriptableObject | `GameSession` (kaydetme dahil), yük durakları, `Runtime/Definitions` |
| B | | Play Mode ve çeviri testleri | `Tests/PlayMode`, `PhrasesTests`, `GuideTests` |

Testler, denetledikleri kodla birlikte gelir. Önceki 12 küçük PR kapatıldı, yerlerine bu ikisi geçti.

## Çalışma şekli

1. `git switch main`, `git pull`, `git switch -c feature/konu`
2. Küçük commit'ler at, dalı push'la, PR aç.
3. PR'ı diğer kişi inceler ve birleştirir.
4. Aynı sahneyi aynı anda değiştirmeyin; prefab üzerinde çalışın.
