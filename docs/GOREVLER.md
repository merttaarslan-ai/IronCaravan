# Görev dağılımı

İki kişi: **A** ve **B**. İkisi de hem veri yapısı hem Unity tarafı yazar.

| Sprint | A | B |
|---|---|---|
| 1. İskelet | `ArrayStack` + testler, rayda giden lokomotif | `RingQueue` + testler, kamera, gaz/fren, `BannedApiTests` |
| 2. Vagonlar | `DoublyLinkedList`, `TrainChain` | `WagonDefinition`, vagon prefab'ları, `TrainFollowView` |
| 3. İstasyon | `ObjectPool`, `TelegraphFeed` | `PlatformQueue`, yolcular, sabır süresi |
| 4. Ray editörü | `TrackEditHistory`, ray döşeme, kanyon bulmacası | `UIScreenStack`, menüler, Geri tuşu |
| 5. Pazar | Insertion Sort, bağlı listede Merge Sort, Auto-Arrange | Merge Sort, Quick Sort, `MarketBoard`, liderlik tablosu, Auto-Load |
| 6. Demo | Ring buffer, `TimeCompass`, haydutlar | `MinHeap`, `EventScheduler`, BFS + Dijkstra, en kârlı 5 rota |

**Birlikte:** her sprint sonunda birleştirme, Profiler ölçümü, deneme oyunu; sonda sunum.

## Sprint 1

### A: `feature/array-stack`, sonra `feature/locomotive`
- [ ] `ArrayStack<T>`: `Push`, `TryPop`, `TryPeek`, `Clear`, `Count`, dolunca 2 kat büyüme
- [ ] Testler: boşken `TryPop`, büyüme sonrası sıra, `Clear` sonrası referansların bırakılması
- [ ] Spline ray ve mesafeye göre ilerleyen lokomotif

### B: `feature/ring-queue`, sonra `feature/camera-input`
- [ ] `RingQueue<T>`: `Enqueue`, `Dequeue`, `TryDequeue`, `Count`, dolunca 2 kat büyüme
- [ ] Testler: boşken `Dequeue`, başa sarma (wrap), sarmışken büyüme
- [ ] `BannedApiTests`: yasaklı koleksiyon ve sıralama çağrılarını yakalar
- [ ] İzometrik kamera, gaz ve fren tuşları

**Bitti sayılması için:** testler yeşil, zero GC, Big-O notlu PR.

## Çalışma şekli

1. `git switch main`, `git pull`, `git switch -c feature/konu`
2. Küçük commit'ler at, dalı push'la, PR aç.
3. PR'ı diğer kişi inceler ve birleştirir.
4. Aynı sahneyi aynı anda değiştirmeyin; prefab üzerinde çalışın.
