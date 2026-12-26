# Proje sürümü

Oyun kodunda hazır C# koleksiyonu, LINQ ve reflection yok. Geliştirme sırasında bunları kullanan yerler şöyle değişti:

| Neydi | Yerine ne geldi | Maliyet |
|---|---|---|
| `MinHeap` içinde `Dictionary` | Numaraya göre dizi: `_slots[numara]` öğenin heap'teki yerini tutar | Yer bulma O(1), öncelik değiştirme O(log n) |
| Çeviri tablosunda `Dictionary` | Kendi Merge Sort'umuzla sıralı dizi ve ikili arama | Kurma O(n log n), arama O(log n) |
| Tren görünümünde `Dictionary` ve `List` | En çok 10 araçlık düz dizi, baştan sona arama | O(n), n en çok 10 |
| Ray çiziminde `List` | Boyu baştan hesaplanan diziler | O(n), dizi büyütme yok |
| Editörde LINQ | Küçük bir yardımcı metot | |
| Editörde reflection | Unity'nin `SerializedProperty` yolu | |
| Model içe aktarırken `Dictionary` | Köşeleri yerine göre sırala, yan yana düşenlere aynı numarayı ver | O(n log n) |

## Sorulursa

- **Heap neden numara istiyor?** Dijkstra bir istasyona daha kısa yol bulunca onun önceliğini düşürür. Önce heap'teki yerini bilmesi gerekir.
  İstasyonların numarası 0'dan başladığı için bir dizi yeter. Numara verilmezse heap öğeyi baştan sona arar: O(n).
- **Pusula neden bazen 750 kayıt?** 10 saniye x 50 Hz = 500 kayıtla başlar. Lokomotife saat takılınca 15 saniye olur. Yapı aynı halka tampon.

## Hâlâ PDF'te geçmeyenler

UI Toolkit, `JsonUtility` ile kayıt ve kendi shader'larımız. PDF arayüz, kayıt ve görünüm için araç belirtmiyor, bunlar veri yapısı kurallarına dokunmuyor.
Editör araçları ve testler hazır `List` kullanır; oyuna girmezler.
