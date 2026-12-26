# Iron Caravan: oyun tasarım özeti

## 1. High Concept

1887'yi andıran bir dünyada büyük deprem yolları yıkmış, şehirler birbirinden kopmuştur. Oyuncu, makinist Nevra Demirci olarak dedesinden kalan "Black Devotion" lokomotifini sürer; yolcu ve yük taşıyarak, haydutlara karşı koyarak altı şehri demiryoluyla yeniden bağlar.

**Tür:** 3D izometrik tren ve ticaret oyunu. **Platform:** PC. **Motor:** Unity 6, URP, C#.

## 2. Core Loops

**Ana döngü**

1. **İstasyon:** Yolcuları sırayla bindir, rotanı seç.
2. **Yolculuk:** Treni sür, duraklarda yük al veya indir, haydutları vur.
3. **Pazar:** Malı ucuz olduğu yerden al, pahalı olduğu yerde sat.
4. **Geliştirme:** Kazandığın altınla yeni vagon al, vagonları ve lokomotifi yükselt, sıralarını düzenle.

Daha uzun tren daha çok yük ve yolcu, yani daha çok altın demektir. Bağlanan şehir sayısı arttıkça haydut saldırıları kalabalıklaşır.

**Yolculuk içindeki kısa döngü:** tehlikeyi gör, vur veya fren yap, hata yaptıysan zamanı geri sar, yeniden dene.

## 3. MVP

**Kontroller**

| Tuş | İşlev |
|---|---|
| W / S | İleri / geri |
| Space | Fren |
| 1 / 2 | Durakta birinci / ikinci malı yükle |
| Q | Durağın istediği malı indir |
| Sol tık | Haydutlara ateş et |
| R (basılı tut) | Son 10 saniyeyi geri sar (saat yükseltmesiyle 15) |
| Esc | Menüde geri dön, oyunu duraklat |

**Kaydetme:** Oyun her kalkışta, her varışta ve istasyonda çıkarken kendiliğinden kaydedilir. Yolda çıkan oyuncu son kalktığı istasyondan devam eder. Oyun kaybedilince kayıt silinir.

**Temel mekanikler ve altlarındaki veri yapıları**

| Mekanik | Veri yapısı |
|---|---|
| Vagon ekleme, kopma, yeniden bağlama, yer değiştirme | Çift yönlü bağlı liste |
| Yolcu sırası, telgraf mesajları, haydut dalgaları | Queue (dairesel dizi) |
| Kanyonda ray döşerken geri al / yinele, menüde geri | Stack |
| Zamanı 10 saniye geri sarma | Ring buffer |
| Pazar tablosu, vagonları otomatik dizme, sıralama listesi | Insertion, Merge ve Quick Sort |
| VIP yolcular, zamanlanmış olaylar | Min-heap (öncelik kuyruğu) |
| En hızlı rota önerisi | Dijkstra ve BFS |

**MVP içeriği:** 6 şehir, 8 hat, 5 yük durağı, 11 mal, 4 araç türü (lokomotif, yük, yolcu, zırhlı) ve her birinin 3 seviyesi, 3 haydut dalgası ve 1 ray döşeme bulmacası. Oyun Türkçe ve İngilizce oynanır.

## 4. Win / Lose Conditions

**Kazanma:** Altı şehrin hepsine trenle ulaşıp onları hatta bağlamak. Son şehir Skyhaven için önce kanyon bulmacasını çözüp kapalı hattı açmak gerekir.

**Kaybetme:** İki yolu var.

1. **Soygun:** Haydutlar bağlantıyı keser ve oyuncu kopan vagonları geri almadan şehre varırsa bu bir soygun sayılır. Üçüncü soygunda oyun biter.
2. **İflas:** Oyuncunun hiç vagonu kalmaz ve en ucuz vagonu alacak altını da yoksa oyun biter.

**Kurtarma şansı:** Haydutları vurmak, kopan vagonlara geri gidip bağlanmak veya zamanı geri sarmak soygunu önler. Oyun kazanıldıktan sonra oyuncu ticarete devam edebilir, artık kaybedemez.

## 5. Visual and Auditory Style

**Görsel:** Çizgi roman görünümü: koyu kenar çizgili, az poligonlu (low-poly) kendi modellerimiz ve sabit izometrik kamera. Bej bozkır zemini üzerinde yeşil orman, gri ve kızıl kaya, kiremit çatılar. Siyah, kırmızı ve pirinç renkli lokomotif her zaman en dikkat çeken nesnedir. Arayüz kısa metin, renkli mal simgeleri ve tuş işaretleri kullanır.

**İşitsel (plan):** Hıza göre değişen buhar ve ray sesi, kalkışta düdük, telgraf tıkırtısı, haydut gelince nal sesi ve geri sararken ters çalınan ses. İstasyonda sakin, saldırıda hızlanan bir müzik.

## 6. Out of Box (kapsam dışı)

- Görevler ve yol olayları (sürü, kaya, barikat): denendi, oyunu sade tutmak için çıkarıldı
- Çok oyunculu mod
- Beş bölümlük tam hikâye, ara sahneler ve seslendirme
- Serbest dolaşım: oyuncu trenden inip yürümez
- Haritanın her yerine serbest ray döşeme (yalnızca kanyon bulmacasında var)
- Steam Deck ve mobil sürüm
- Gerçekçi tren fiziği ve raydan çıkma
