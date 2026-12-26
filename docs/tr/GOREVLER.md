# Görev dağılımı

İki kişi: **A** ve **B**. İkisi de hem veri yapısı hem Unity tarafı yazar.

Oyun önce bütün olarak yazıldı, sonra 12 parçaya bölündü. Parçalar **bu sırayla** yüklenir:
her parça yalnızca kendinden öncekilere dayanır, bu yüzden `main` her adımda derlenir.

| Sıra | Kim | Dal | Ne anlatır | İçerik |
|---|---|---|---|---|
| 1 | A | `feature/array-stack` | Stack | `ArrayStack` + testler, `docs` |
| 2 | B | `feature/ring-queue` | Queue | `RingQueue` + testler, `BannedApiTests` |
| 3 | A | `feature/wagon-list` | Çift yönlü bağlı liste, ring buffer | `DoublyLinkedList`, `RingBuffer`, `InsertionSort`, `LinkedMergeSort` |
| 4 | B | `feature/heap-and-sorting` | Heap, sıralama | `MinHeap`, `MergeSort`, `QuickSort`, `TopK` |
| 5 | A | `feature/track-editor` | Stack ile geri al/yinele, BFS | `Simulation/Track`, `TelegraphFeed`, `Phrases` (çeviri: sıralı dizi, ikili arama) |
| 6 | B | `feature/station-market-route` | Queue, sıralama, Dijkstra | yolcular, `Simulation/Market`, `Simulation/Route` |
| 7 | A | `feature/train` | Bağlı liste, ring buffer | `Simulation/Train`: vagonlar ve yükseltmeleri, haydutlar, `TimeCompass` |
| 8 | B | `feature/game-session` | Kuralların birleşmesi, ScriptableObject | `GameSession` (kaydetme dahil), `FreightStop`, `FreightDock` (yük durakları, `RingQueue` kullanır), `Runtime/Definitions` |
| 9 | A | `feature/world-view` | Spline, LateUpdate, object pool | `GameDirector`, `SaveFile`, `ObjectPool`, ray, tren, kamera, haydut, yük durağı ve vagon görüntüsü |
| 10 | B | `feature/menus-and-platform` | Ekran stack'i, UI Toolkit | `Runtime/UI`, `UI/`, `PlatformView` |
| 11 | A | `feature/world-scene` | Prefab Variant, sahne | `Scripts/Editor`, `Prefabs`, `Data`, `Art`, `Blender`, `Scenes`, ayarlar |
| 12 | B | `feature/playmode-tests` | Play Mode testi | `Tests/PlayMode`, `PhrasesTests` |

**Her PR'da:** testler yeşil, Big-O notu, parçayı yükleyen kişinin kendi cümleleriyle kısa açıklaması.
Herkes kendi parçasını hocaya anlatabilecek kadar okur; diğeri PR'da en az bir soru sorar.

## Çalışma şekli

1. `git switch main`, `git pull`, `git switch -c feature/konu`
2. Küçük commit'ler at, dalı push'la, PR aç.
3. PR'ı diğer kişi inceler ve birleştirir.
4. Aynı sahneyi aynı anda değiştirmeyin; prefab üzerinde çalışın.
