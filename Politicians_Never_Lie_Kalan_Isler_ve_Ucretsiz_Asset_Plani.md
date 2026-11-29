# Politicians Never Lie — Kalan İşler, Sıralama ve Ücretsiz Asset Planı

**Güncelleme:** 29 Kasım 2026  
**Proje:** Unity 6.3.9f1 · URP · Photon Fusion 2.1.4 (2 oyuncu, Host Mode)  
**Oyun adı:** Politicians Never Lie (eski tasarım dosyalarında Political Mayhem)

## 1. Şu anki durum

- **Tamamlanmış ve Codex tarafından otomatik doğrulanmış:** Task 1–8C, Task 9A; kampanya, iki taraflı konuşma/karşı propaganda, 100 NPC, gizli oylar, beş şehir, seçim gecesi 30 sn sayım, 15 sn telefon harcamaları, şehir galipleri, eşitlik ve 60 saniyelik balkon konuşması.
- **Sıradaki mekanik iş:** **Task 9B — depo finali + maçın tamamlanması + menüye güvenli dönüş.** Task 9C şu an planlı değil.
- **Henüz manuel doğrulanmamış kritik alan:** İki fiziksel PC'de **tam bir maç**, iki gerçek mikrofon ve hoparlör, ses aktarımı, telefon etkileşimleri, sonuçlar, balkon, depo.
- **Bilinen kalite riski:** Yerel `llama3.1:8b` ideoloji/konuşma tutarlılığı değerlendirmelerinde anlamsal hatalar yapabiliyor. API'ye geçiş veya uzun model kıyaslaması planlanmıyor; bunu bilinen sınırlama olarak izliyoruz.
- **Güncel oyun kuralı:** AI kritik değerlendirmesine 120 saniye; başarısızlıkta yalnız ilgili tur etkisiz, maç devam eder. Oyuncu bağlantısı koparsa maç iptal olur. Konuşmalar arası inceleme 30 saniye, şehirler arası iki oyuncunun da Ready vermesi zorunlu.

## 2. Kararlaştırılan geliştirme sırası

| Sıra | Aşama | Yapılacaklar | Bitiş ölçütü |
|---:|---|---|---|
| 1 | **Task 9B** | Kazananın depo finali, kazanana özel E etkileşimi, mizahi/grafik şiddet içermeyen sahne, MatchComplete, sonuç ekranı, menüye dönüş | Host/Client deterministik test + temiz Release build |
| 2 | **İki gerçek PC ile tam maç testi** | İki mikrofon ve hoparlör, beş şehir, 30 sn konuşma incelemesi, Ready, gizli telefon blöfü, sayım, eşitlik, balkon, depo | Test listesi + hata kayıtları; kritik sorun yok |
| 3 | **Görsel sanat/ortam entegrasyonu** | Önce miting alanı + 100 NPC, sonra toplantı odası/dev TV, masa telefonları, balkon ve depo; mevcut mantığın üzerine asset ekle | Her sahne 1080p/768p görünür kontrol + gizlilik/etkileşim regresyonları |
| 4 | **Animasyon ve ses** | NPC alkış/yuhalama/turn-to-speaker, karakter animasyonları, telefon ahizesi/blöf, TV yayını efektleri, kalabalık ambiyansı, balkon/final | İki tarafta doğru ses/animasyon; ses seviyesi ve performans stabil |
| 5 | **Son UI / debug temizliği** | Geliştirici metinlerini Release'de gizle; asıl hata durumlarını doğru göster; tema, erişilebilirlik, son metinler, giriş ekranı | Oyuncuya debug dökümü görünmüyor; destek için log korunuyor |
| 6 | **Performans ve dağıtım** | Nihai görsellerle FPS/frametime profili; sahnelerde LOD/instancing/anim optimizasyonu; Windows paketleme, otomatik STT, Host'ta backend/Ollama yönetimi | Oyuncu PowerShell açmadan çalıştırabiliyor; kaynakları güvenli kapatıyor |
| 7 | **Final QA ve Release** | Temiz kurulumlu iki PC'de tam maç, ağ/AI servis hatası, timeout, yeniden oynama, lisanslar ve teslim build'i | Final sürüm + test kayıtları + lisans/credits dosyası |

**Bağımlılık:** 1 → 2 → 3 → 4 → 5 → 6 → 7. Kritik test hatası bulunursa ilgili aşamada düzeltilir; büyük görsel değişikliklerden önce mekanikler kararlı tutulur.

## 3. Görsel tasarım kararları

- **Miting:** 100 farklı görünen ama hafif rig'li karakter, kürsü, arka sahne/şehir dekoru, seyirci bariyeri. NPC'ler statik konumlarını korur; mevcut oy/ideoloji algoritması değişmez.
- **Seçim gecesi:** Ortak toplantı odası, dev TV'de mevcut canlı sayım arayüzü; gerçek masa telefonları E ile açılır. Diğer oyuncu **telefon kullanımını görür**, ancak bakiye, satın aldığı seçenek ve kesin oy etkisini göremez. Telefona bakıp hiçbir şey satın almamak mümkün (**blöf**).
- **Balkon:** Kazananın 60 saniyelik konuşması için geniş kalabalık ve sabit coşkulu alkış; AI/oy/bağış yok.
- **Depo:** Kısa mizahi, grafik şiddet/gore içermeyen teatral kapanış; yeni rekabet/damage sistemi yok.
- **Mevcut UI korunur:** Solda şehrin halka açık altı ideoloji yüzdesi ve hemen altında Overall, sağda şehir/konuşma geçmişi, Tab ile UI/FPS, 30 sn konuşma incelemesi. `load_screen.png` yalnızca maç başlamadan önceki ekranlarda.

## 4. Ücretsiz asset kısa listesi (doğrulanmış indirme sayfaları)

**İlk indirilecek önerilen set**: karakter, ofis, şehir, depo, telefon, animasyon, UI sesleri. Farklı sanat stillerini tek sahnede karıştırmadan önce ekran görüntüsüyle uyumu kontrol et.

| Öncelik | Paket / indirme sayfası | Oyunda kullanım | Doğrulanmış durum / not |
|---|---|---|---|
| ★ | [Low Poly People — David Jalbert](https://assetstore.unity.com/packages/3d/characters/humanoids/low-poly-people-by-david-jalbert-274814) | Mitingdeki 100 NPC için başlangıç karakter seti | Ücretsiz; 18 karakter, rig'li, yaklaşık 1.200 üçgen/karakter; idle/walk/run/wave, URP için materyal ayarı gerekebilir. Unity Asset Store EULA. |
| ★ | [Office Pack — Free (nappin)](https://assetstore.unity.com/packages/3d/props/interior/office-pack-free-258600) | Toplantı odası, konferans masası, sandalyeler, projektör, duvar ve dekor | Ücretsiz; URP uyumlu/ayarlama gerekebilir, Unity Asset Store EULA. |
| ★ | [City Kit (Commercial) — Kenney](https://kenney.nl/assets/city-kit-commercial) | Mitingin kentsel arka planı | Ücretsiz, CC0; 50 şehir/bina modeli. |
| ★ | [Factory Kit — Kenney](https://kenney.nl/assets/factory-kit) | Depo ve endüstriyel final objeleri | Ücretsiz, CC0; 140 model, bazı animasyon seçenekleri. |
| ★ | [Corded Phone With Buttons — dudecon](https://sketchfab.com/3d-models/corded-phone-with-buttons-b11bc340cda14a75b1d8c1d63e79f8dd) | Masadaki telefon etkileşimi ve blöf | Ücretsiz indirilebilir, 942 üçgen, **CC BY: eser sahibine atıf gerekli**. |
| ★ | [Universal Animation Library — Quaternius](https://quaternius.com/packs/universalanimationlibrary.html) | Oyuncu/NPC hareket, jest ve tepki animasyonları | Ücretsiz içerik sunuluyor; 120+ humanoid animasyon. Rig-retarget testi yapılmalı. Lisansı indirilen pakette doğrula. |
| ★ | [Interface Sounds — Kenney](https://kenney.nl/assets/interface-sounds) | UI tıklama, Ready, seçim menüsü | Ücretsiz, CC0, 100 ses. |
| ★ | [Small Crowd Sounds — SFXMint](https://sfxmint.com/sound-effects/small-crowd) | Alkış/yuhalama/seyirci tepkileri | Sayfada ücretsiz CC0 sesler. İndirdiğin her sesin lisans notunu sakla. |
| Ek | [Furniture Kit — Kenney](https://kenney.nl/assets/furniture-kit) | TV/oda mobilyası, dekor, balkon | Ücretsiz, CC0, 140 parça; office pack ile ihtiyaca göre kullan. |
| Ek | [City Kit (Roads) — Kenney](https://kenney.nl/assets/city-kit-roads) | Miting alanı çevresi, yollar ve trafik dekorları | Ücretsiz, CC0, 90 parça. |
| Ek | [Warehouse Pack (Free) — Low-Poly Warehouse Essentials](https://assetstore.unity.com/packages/3d/environments/warehouse-pack-free-low-poly-warehouse-essentials-407032) | Depo rafları/kapı/paletler | Ücretsiz; Unity Asset Store EULA. Alternatif: Factory Kit. |
| Ek | [Universal Base Characters — Quaternius](https://quaternius.com/packs/universalbasecharacters.html) | Başkan adayları için daha detaylı karakter prototipleri | Ücretsiz seçili dosyalar; humanoid rig, 6 model/20 saç; ~13k üçgen/karakter. Kalabalığın tamamına uygulama. |

### Lisans, uyumluluk ve teknik notlar

- **Kenney CC0:** Ticari oyunlarda kullanılabilir; atıf zorunlu değil. İndirme paketindeki lisansı koru.
- **Unity Asset Store EULA:** Assetleri oyuna dahil edebilirsin, ham dosyaları ayrı asset paketi olarak yeniden satma/dağıtma; lisansın tam şartlarını kontrol et.
- **Sketchfab CC BY:** Oyun credits/lisans dokümanına eser adı, sanatçı ve kaynak bağlantısını ekle; değişiklik yapıldıysa belirt.
- **Quaternius:** Bazı sayfalarda CC0 ibaresi görünse de güncel yayıncı lisans sayfasında **Quaternius Asset License (QAL)** bulunuyor. Hangi paketi hangi lisansla indirdiğini kaydet; ücretsiz kaynakların ham hâliyle yeniden dağıtımını yapma.
- **Unity 6.3.9f1 + URP:** Özellikle eski assetlerde Standard/Pink materyal dönüşümü ve humanoid rig eşleşmesini kontrol et. Paketleri otomatik olarak bütün projeye entegre etmeden önce küçük test sahnesinde aç.
- **100 NPC performansı:** Mevcut oyun 60 FPS civarında ölçülmüştü, fakat yeni karakter/animasyonlarla tekrar ölçmek zorunlu. NPC'ler için düşük üçgen, ortak malzeme, GPU instancing ve animasyon mesafe optimizasyonu düşün.
- **TV:** 3D bir TV modelinden çok, mevcut seçim sonuçlarını `RenderTexture`/world-space ekranla göstermeyi planla. Hazır TV modeli opsiyonel; basit mesh ile başlanabilir.
- **Kürsü:** Yukarıdaki paketlerde tam uygun bir siyasi konuşma kürsüsü garanti değil; gerektiğinde basit mevcut mesh üzerine görünüm modelini yerleştir veya özel ücretsiz model bul. Önce mekanik korunsun.

## 5. İndirme ve import yöntemi

1. Unity Asset Store paketlerinde **Add to My Assets → Open in Unity → Package Manager → My Assets → Download/Import** yolunu kullan. Import sırasında sürümler/bağımlılıklar kontrol edilmeli.
2. Kenney ve Quaternius ZIP'lerinden **yalnızca gereken FBX/GLB, doku ve animasyonları** seçip `Assets/Game/Art/Imported/<Publisher>/<Pack>/` altında tut. Var olan `.meta` ve prefab bağlantılarını gelişi güzel taşıma.
3. Başlangıçta **bir karakter paketi + bir miting çevresi paketi** import et. Görsel uyumu test edilince ofis, telefon ve depo varlıklarına geç.
4. Her paketin **kaynak URL'si, lisansı, sürümü, indirme tarihi** ile birlikte `THIRD_PARTY_ASSETS.md` kayıtlarını tut. CC BY atıflarını Credits ekranında da göster.
5. Codex'e önce **READ-ONLY ASSET INVENTORY** yaptır: gerçek prefab/mesh/rig/material dosyalarını ve URP uyumunu raporlasın. Onaydan sonra sadece ilgili sahnedeki primitive görselleri değiştirerek entegre etsin; gameplay `NetworkObject`, RPC ve gizli dataya dokunmasın.
6. **Her görsel aşamadan sonra** otomatik kontroller, 1920×1080 + 1366×768 görüntü, iki fiziksel PC'de kısa oynanış testi ve FPS ölçümü yap.

## 6. Codex'e başlangıçta söylenecek güvenlik sınırları

> İthal assetler YALNIZCA görünüm/animasyon/ses katmanına bağlanacak. Mevcut 100 NPC, altı ideoloji yüzdesi, gizli tekil NPC tercihleri, 6 metre propaganda, +10 puan sınırları, gizli PartyCredits ve oylar, beş şehir, 30 sn şehir sayımı, 15 sn telefon harcama, dört şehir Ready kapısı, 30 sn konuşma incelemesi, 120 sn AI tur iptali, iki oyuncu Fusion Host yetkisi ve balkon/depo sonuçları değişmeyecek. Telefona yaklaşma/ahizeyi kaldırma herkese görünür; satın alma içeriği gizli kalır. Yeni asset yüklenemese bile eski geçerli prototype görseli fallback olarak korunur. Commit/push yapılmayacak.

## 7. Bu belgeyi güncelleme biçimi

İndirilen paketlerin yanına `[INDIRILDI]`, Unity importu bittiğinde `[IMPORT]`, iki-PC testinden sonra `[TEST]` notunu ekle. Paket adı veya sürümü değiştiğinde yalnızca dosya yolunu değil, lisans ve kaynak URL'sini de güncelle. Görsel kararlar değişirse oyun kurallarından ayrı ayrı bu planda kaydet.
