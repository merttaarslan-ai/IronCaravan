# Iron Caravan

3D izometrik tren ve ticaret oyunu. Her mekaniğin altında elle yazılmış bir veri yapısı var.

- **Motor:** Unity 6000.3.30f1 (Unity 6.3 LTS), URP, C#
- **Görev dağılımı:** [docs/GOREVLER.md](docs/GOREVLER.md)

## Kurulum

1. Unity Hub'dan **6000.3.30f1** sürümünü kur. İkiniz de aynı sürümü kullanın.
2. [Git LFS](https://git-lfs.com) kur, bir kez `git lfs install` çalıştır.
3. Repoyu klonla, Unity Hub > Add > Add project from disk ile aç.
4. `Assets/_Project/Scenes/World.unity` sahnesini aç.
5. Sahne ve prefab çakışmaları için Smart Merge'i bir kez kur: `unity vcs merge-setup`
   (Unity CLI ister; ayar bilgisayara özeldir, repoyla gelmez).

## Katmanlar

| Assembly | İçerik | Unity'yi bilir mi? |
|---|---|---|
| `Game.Runtime` | MonoBehaviour, input, görüntü | Evet |
| `Game.Simulation` | Oyun kuralları | Hayır |
| `Game.Collections` | Veri yapıları ve sıralama | Hayır |

Bağımlılık yalnızca aşağı doğru gider. `ProjectStructureTests` bunu denetler.

## Kurallar

1. `Stack`, `Queue`, `LinkedList`, `PriorityQueue`, `List.Sort`, `Array.Sort`, `OrderBy` oyun kodunda yasak.
2. MonoBehaviour ince kalır: input, görüntü, yaşam döngüsü.
3. `Update` içinde `new`, LINQ, boxing, string birleştirme yok.
4. Vagon, yük, istasyon ve dalga verileri ScriptableObject'te durur.
5. Testsiz ve Big-O notsuz PR birleştirilmez.
6. `main`'e doğrudan push yok.
