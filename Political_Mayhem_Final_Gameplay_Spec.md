# POLITICAL MAYHEM / POLITICIANS NEVER LIE
## Onaylı gameplay tasarımı ve MVP uygulama planı
Tarih: 27 Kasım 2026  
Durum: **TASARIM TAMAMLANDI — HENÜZ İMPLEMENTASYON İZNİ VERİLMEDİ**

Bu dosya konuşmadaki kullanıcı onaylı kararları bir araya getirir. **[VARSAYILAN]** işaretli noktalar, kullanıcı kalan soruları asistana devrettiği için uygulanabilirlik amacıyla belirlenmiştir. Bu varsayılanlar gerektiğinde değiştirilebilir. Teknik kapsam hedefi 4 gündür; bütün görsel ve ağ özelliklerinin eksiksiz tamamlanması garanti edilmez.

## 1. Temel oyun
- Unity 6, Photon Fusion 2 Host Mode ile **2 oyunculu** FPS (WASD + fare), mizahi siyasi strateji oyunu.
- Maçta **5 şehir** vardır, ziyaret sırası her maç rastgele belirlenir, her şehirde bir miting olur ve şehirler tekrarlanmaz.
- Şehirler ve sabit seçmen nüfusları: **İzmir 150.000; Konya 120.000; Silivri 90.000; Erzincan 75.000; Merkür 60.000**. Toplam 495.000 seçmen. Gerçek şehir isimleri kurmaca oyun bağlamındadır.
- Her şehirde altı ideolojinin seçmen yüzdesi **her maç tamamen rastgele** belirlenir ve toplam %100 olur; bir baskın görüş zorunluluğu yoktur. İdeolojiler: **Komünist, Kapitalist, Liberal, Sosyalist, Demokrat, Faşist**.
- Oyuncular mitingden önce şehrin ideolojik yüzdelerini görür; bireysel NPC profillerini göremez.
- Galibiyet **daha fazla şehir** kazanarak sağlanır; 5 şehir ve her şehirde zorunlu bir galip ile kazanan en az 3 şehir alır. Nüfus toplamı galibiyet ölçütü değildir.

## 2. Lobi, miting ve hareket
- İki oyuncu lobide **Hazırım** der; 5 saniye geri sayım başlar.
- Her şehirden önce **15 saniye hazırlık**.
- Her şehirde ilk konuşmacı rastgele belirlenir; oyuncular dönüşümlü **3'er konuşma**, toplam **6 konuşma** yapar.
- Her konuşmanın süresi **en fazla 60 saniye**, oyuncu isterse erkenden bitirebilir; biterse karşı propaganda da aynı anda sona erer.
- Konuşmalar arasında **5 saniye** geçiş: yeni konuşmacı sahneye, önceki konuşmacı seyirci bölümüne **otomatik konumlandırılır**.
- Kürsüdeki oyuncu sahne üzerinde dolaşabilir ama sahneden çıkamaz. Karşı propaganda yapan rakip kalabalıkta serbest dolaşır ancak sahneye çıkamaz veya mitingden uzaklaşamaz.
- **Yalnızca mikrofon** ile konuşulur (yazıyla konuşma yok); STT konuşmayı metne çevirir, Ollama değerlendirir. Mikrofon hatasında konuşma sayacı durmaz.
- Kürsü konuşması hoparlör ile bütün kalabalığa gider. Karşı propaganda yapan oyuncunun sesini ve propaganda etkisini yalnızca **6 metre yarıçapındaki** NPC'ler alır. Seçim gecesi aynı odadaki oyuncular normal sesli sohbet eder.
- Rakip karşı propagandayı **60 saniyeye kadar kesintisiz** yapabilir; bireysel NPC diyaloğu veya fiziksel sabotaj/kavga yoktur. NPC'ler dinlemek için oyuncuya dönebilir, sonra sahneye döner.

## 3. NPC ve AI değerlendirme
- Her mitingde **100 görünür NPC** vardır; kendi altı ideolojilik profilleri bulunur ve şehrin rastgele dağılımını temsil ederler.
- NPC'ler konum değiştirmez, ancak yüzünü çevirme, alkışlama, yuhalama ve beden dili animasyonları oynatır.
- Her NPC'nin anlık tepki puanı: **%50 ideolojik uyum + %50 o anki konuşma kalitesi**.
- Tepkiler **0–39 yuhalama/protesto**, **40–59 sessiz/kararsız**, **60–100 alkış/tezahürat**.
- Ollama yaklaşık her **15 saniyede** konuşmaları değerlendirir. Geç yanıt gelirse NPC önceki tepkisini sürdürür. Konuşma bitince **son değerlendirme beklenir**, ardından 5 saniye geçiş başlar.
- Ollama **20 saniye boyunca yanıt vermiyorsa maç iptal edilir** (kazanan yok). **[VARSAYILAN]** Bu sınır tek bir kritik AI isteğinin timeout süresidir; aşımda oyunculara açık hata gösterilir.
- Her NPC miting boyunca hem kürsü konuşmasından hem karşı propagandadan etkilenerek taraf değiştirebilir. Aynı NPC'ye ardışık propaganda giderek daha az etki eder.
- Karşı propaganda oyuncu başına şehir genelinde (3 tur boyunca) **en fazla +10 yüzde puanlık oy kaymasına** neden olabilir. Bu etki NPC desteğinde işlenir; seçim gecesinde bir daha bonus olarak eklenmez.
- **[VARSAYILAN]** Seyirci bazlı etkiler host tarafında deterministik hesaplanır ve replikasyon ile gösterilir; her NPC için LLM çağrısı yapılmaz. Her 15 saniyelik segment için azami bir AI değerlendirmesi alınır; 6 metrelik konum kontrolü segmentin sonunda yapılır.
- **[VARSAYILAN]** Azalan etki katsayısı, aynı NPC'ye aynı şehirde ardışık geçerli karşı propaganda segmentlerinde sırasıyla 1, 0,5, 0,25, 0,125...; toplam +10pp şehir sınırı her koşulda korunur. İlk iki oyuncunun ilk konuşmaları arasında nötr tepki varsayılır.

## 4. Overall ve ideoloji tutarlılığı
- Oyuncunun Overall'ı altı bağımsız 0–100 ideoloji değerinden oluşur. **İlk konuşmanın** değerlendirilen puanları doğrudan başlangıç Overall'ını oluşturur; başlangıçta bütün değerler 50 değildir.
- Sonraki her konuşmada her ideoloji için: **yeni Overall = 0,80 × eski Overall + 0,20 × yeni konuşmanın ideoloji puanı**.
- İdeolojik gerilim + konuşmalar arası tutarsızlık oyuncuya seçim etkisi bakımından dezavantaj doğurur; oyuncu şehir için kimlik değiştirme riskini alır.
- Oyuncular birbirlerinin altı ideolojilik Overall değerlerini görebilir (**aşama 66=A**). Gizli para ve şehir destek/oy oranları bu kapsama girmez.
- **[VARSAYILAN]** Komünist↔Kapitalist ekseni ve diğer açıkça çelişen vaatlerin metinsel tutarlılığı; AI kalite skoru içindeki 'politicalConsistency' bileşeniyle temsil edilir. İdeolojilerin tamamını mekanik olarak sıfır toplamlı yapmayız. Ayrı ek gizli oy cezası eklemeyiz; çift sayım önlenir. Gerekirse içerik bazlı tutarlılık gözden geçirilir.

## 5. Bağış ve oy dönüşümü
- Her konuşma sonunda oyuncu **0–1000 PartyCredits** bağış kazanır. Değerlendirme **%50 konuşma kalitesi + %50 seyirci desteği** ile belirlenir. 15 konuşma/oyuncu => teorik maksimum 15.000 PC.
- Para maçta birikir; **seçim gecesi dışında hiçbir şeye harcanmaz**. Rakibin toplam bütçesi ve özel harcamaları gizlidir.
- Her konuşmadan sonra oyuncuya kendi **konuşma puanı, güncel Overall'ı ve o konuşmada aldığı bağış** gösterilir. Miting sonunda kısa **kişisel puan/bağış özeti** gösterilir, fakat şehir oy/destek oranları **seçim gecesine kadar gizlidir**. Diğer oyuncunun toplam parası gösterilmez.
- Miting sonunda NPC seçmen tercihleri kilitlenir; sonradan başka şehirdeki konuşmalar o şehrin oylarını değiştirmez.
- Her NPC en sonunda A ya da B'ye oy verir; oy kullanmama/çekimserlik yoktur. **100 NPC şehrin tamamını temsil eder**; 60/40 NPC sonucu %60/%40 oya ölçeklenir, ardından şehir nüfusundan sayısal oy hesaplanır.
- **[VARSAYILAN]** Kararsız veya eşit destekli NPC'ler miting sonunda şehrin rastgele seed'iyle deterministik olarak A/B'ye atanır. Nüfusa ölçekleme sonucu kişi sayısı tam sayı kalacak şekilde dağıtılır. Sahnedeki yaklaşık NPC oranı ile kapalı seçim oranları aynı kalır.
- Overall, konuşma ve karşı propaganda yalnızca NPC desteğini etkiler; **ayrıca oy bonusu olarak tekrar uygulanmaz**.

## 6. Seçim gecesi
- Seçim gecesi oyuncular bir odada sonuçları canlı yayında yorumlayabilir; **bu sohbet oy veya Overall değiştirmez**.
- Şehirler sırayla sayılır. Her şehir için **30 saniye kademeli oy sayımı** vardır. Ara oranlar gerçek sayım mantığıyla dalgalanabilir ve liderlik değişebilir; tam 30. saniyede **telefon harcaması öncesi gerçek oran** görünür.
- Sonra **15 saniye gizli telefon harcaması** açılır. Rakibin bakiye ve seçimleri gizli; oyuncu kendi harcamasının yaklaşık oy etkisi aralığını bilir. Süre bitince telefonlar kilitlenir, oy etkileri uygulanır, **kesin şehir galibi** açıklanır ve sonraki şehre geçilir.
- Her oyuncu her şehirde aşağıdaki **beş seçeneğin her birini en fazla bir kez** satın alabilir:

| Telefon eylemi | PC | Tahmini oy etkisi (yüzde puan) |
|---|---:|---:|
| Herkese çiğ köfte ısmarla | 300 | +0,5–1,5 |
| Seçmenlere bedava çay dağıt | 500 | +1–2 |
| Halka 30 TL Akbil dağıt | 800 | +1,5–3 |
| Ücretsiz otobüs seferi başlat | 1200 | +2–3,5 |
| Ülkede petrol bulduk de, medyaya yay | 2000 | +3–5 |

- Beşini satın alma bedeli **4800 PC**. Her oyuncunun harcama kaynaklı **net toplam oy avantajı en fazla +10 yüzde puan/şehir** olabilir; karşı propaganda için ayrı +10pp sınırı geçmiş miting aşamasına aittir.
- **[VARSAYILAN]** Oy kayması bir oyuncunun mevcut oy payından rakibine transferdir (ör. %48/%52 -> +4pp ile %52/%48), para harcaması host tarafından yetki ve bakiye kontrolünden geçer. Tahmin aralığındaki gerçek rakam host tarafından seed'li rastgele seçilir, seçim kararları eşzamanlı gizli tutulur, her iki oyuncunun net etkisi birlikte uygulanır. Yüzdeler [0,100] aralığında sınırlandırılır.
- Harcama sonrası bir şehirde **tam eşitlik** varsa iki oyuncu ayrı ayrı **30 saniyelik son konuşma** yapar. AI sonuçları **%50 konuşma kalitesi + %50 şehir ideolojik uyumu** ile kıyaslar; yüksek puanlı oyuncu şehri kazanır.
- **[VARSAYILAN]** Son düello puanı da tam eşitse önce o şehir mitinginde daha yüksek ortalama kalite puanı alan, bu da eşitse host-seed kura kazanan olur. Yeniden sonsuz düello açılmaz.

## 7. Final
- Daha fazla şehir (en az 3/5) alan oyuncu maçı kazanır. Kazananın **60 saniyelik balkon konuşması** vardır; halk ne derse desin coşkuyla alkışlar (AI scoring veya oy etkisi yoktur).
- Ardından mizahi **etkileşimli depo finali**: kazanan FPS kontrolünde hareket edip kurgusal silahlı final eylemini tetikler. **[VARSAYILAN]** Grafik şiddet/gore yok, kısa teatral animasyon ve maç sonu ekranı kullanılır; bu mekanik ekstra rekabet avantajı sağlamaz.
- Oyuncu koparsa maç **iptal edilir ve kazanan yoktur**; yeniden bağlanma/otomatik hükmen kazanma yok.

## 8. Teknik ilkeler ve 4 günlük MVP önceliği
- Mevcut çalışan bileşenler: Unity 6.3, Photon Fusion 2 bağlantı testi, ASP.NET Core backend, Speech Evaluation, Ollama llama3.1:8b, MCP, BM25 RAG ve Unity Commander paneli. Bu servislerin çalışması **gerçek gameplay entegrasyonunun tamamlandığı anlamına gelmez**.
- Oyunun yetkili kaynağı Fusion **host** olacak. NPC profilleri, rastgele seed, sıra, süreler, bütçe, satın alma ve seçim sonuçları host tarafından yönetilecek. Her istemciye yalnızca yetkili bilgileri gönderilecek.
- Mikrofon sesli sohbeti + konuşmayı metne dökme (STT) ayrı iki teknik sorundur. Llama 3.1 ses tanıma yapmaz; mevcut Speech Evaluation metin alır. **[VARSAYILAN]** MVP'de yerel veya uygun basit STT çözümü kullanılacak; gerekirse canlı altyazı yalnızca debug amaçlı görünür, metin girme oyun mekaniği olmayacak.
- 15 saniyelik AI segmentleri ve 20 saniyelik timeout gecikmeleri gerçek donanımda performans testine tabidir. Sağlamlık, tüm ayrıntıları birebir sergilemekten önceliklidir.
- 4 günlük MVP aşamaları:
  - **Gün 1:** host-authoritative maç state machine; 2 oyuncu lobby ready; rastgele 5 şehir ve ideoloji; 15s hazırlık, 60s konuşmalar, geçişler; FPS sahne yerleşimi basit primitive objelerle.
  - **Gün 2:** mikrofon/STT entegrasyonu; konuşma+karşı propaganda değerlendirme köprüsü; 100 NPC veri profili ve basit tepkiler; Overall ve bağış hesaplaması.
  - **Gün 3:** kilitlenen şehir oyları, seçim gecesi 30s sayım ve 15s gizli telefon, beş satın alma, host gizlilik kontrolü, eşitlik ve galibiyet.
  - **Gün 4:** iki PC/iki instance multiplayer uçtan uca test, hata düzeltmeleri, minimum balkon+depo finali, UI düzeni ve teslim videosu.
- Zaman yetmezse: **önce oyuncuların iki instance ile tek tam maç oynayabilmesini sağlayın**. İleri NPC animasyonları, gelişmiş 3D sahne, ayrıntılı kamera, çok rafine STT ve final sinematiği sonradan sadeleştirilebilir. İşlevler çalışmadan görsel cilaya zaman harcanmamalıdır.
- **Oyun kuralları için uygulama yetkisi hâlâ verilmedi.** Kodlama kullanıcı 'başlayalım' dediğinde yapılır. Bu dosyada [VARSAYILAN] işaretli değerler eksik kararların öneriyle tamamlanmasıdır, kullanıcı geçmiş kararlarını değiştirmez.
