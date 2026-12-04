# Current approved amendment: Phase 5B ? 4 December 2026

This isolated version starts from verified Phase5A, including 4B mute. Each existing stage Ready gate starts exactly 5 seconds of host-synchronized SpeechPreparation (HAZIRLAN!), then at most 40 seconds of live speech with simultaneous counterpropaganda. No STT/scoring/influence/donations during preparation. Three STT intervals: 15+15+10 seconds; up to eight evaluation records per atomic slot. Six slots across three cities; early End Speech retained. Ready review/summary, OpenAI-only scoring/advisor, equal-weight Overall, 3pp specialization, election/runoff/finale timers and all Phase5A UI remain unchanged. This amendment overrides older timing references below; see docs/PHASE5B_SPEECH_TIMING_RULES.md.

# Approved Phase 4A revision — 4 December 2026

Phase 4 is the baseline. Equal-weight valid stage Overall and city-aligned specialization at lock replace prior Overall rules only. Exact formula and limitations: `Backend/PoliticalAI/KnowledgeBase/Approved/overall-v1.md` and `election-v1.md`. Invalid/silent turns do not add samples. Specialization B=3×C×S²×A² percentage points, netted symmetrically, rounded and bounded by opposing votes. No NPC, phone, timer, Ready, API scoring or advisor UI changes.

# Approved Phase 2 revision — 4 December 2026

This revision overrides historical passive waits below: lobby Ready + AI readiness enters preparation immediately; preparation requires both Ready; the first completed/invalid atomic slot enters untimed results review, both Ready starts slot two; the second completed/invalid slot enters untimed city summary, both Ready loads the next preparation or election night after city three. No separate inter-city Ready/countdown. AI-pending Ready is rejected; identities/revisions reset each gate. Active speech30, election30, phone15, runoff/finale and AI120 are unchanged.

# POLITICIANS NEVER LIE (önceki çalışma adı: Political Mayhem)
## Onaylı gameplay kuralları — güncel revizyon
İlk tasarım: 27 Kasım 2026  
Güncelleme: **29 Kasım 2026**  
Durum: **Geliştirme devam ediyor; 29 Kasım kullanıcı değişiklikleri önceki kuralların ilgili kısımlarını geçersiz kılar.**

Bu dosya kullanıcı onaylı kararları bir araya getirir. 29 Kasım revizyonu daha önceki 20 saniye/maç iptal hükmünü ve UI davranışını değiştirir; geri kalan orijinal kurallar korunmuştur. **[VARSAYILAN]** işaretli noktalar, kullanıcı kalan soruları asistana devrettiği için uygulanabilirlik amacıyla belirlenmiştir. Bu varsayılanlar gerektiğinde değiştirilebilir. Teknik kapsam hedefi 4 gündür; bütün görsel ve ağ özelliklerinin eksiksiz tamamlanması garanti edilmez.

## 1. Temel oyun
- Unity 6, Photon Fusion 2 Host Mode ile **2 oyunculu** FPS (WASD + fare), mizahi siyasi strateji oyunu.
- Maçta **3 şehir** vardır, ziyaret sırası her maç rastgele belirlenir, her şehirde bir miting olur ve şehirler tekrarlanmaz.
- Şehirler ve sabit seçmen nüfusları: **İzmir 150.000; Konya 120.000; Erzincan 75.000**. Toplam 345.000 seçmen. Gerçek şehir isimleri kurmaca oyun bağlamındadır.
- Her şehirde altı ideolojinin seçmen yüzdesi **her maç tamamen rastgele** belirlenir ve toplam %100 olur; bir baskın görüş zorunluluğu yoktur. İdeolojiler: **Komünist, Kapitalist, Liberal, Sosyalist, Demokrat, Faşist**.
- Oyuncular mitingden önce şehrin ideolojik yüzdelerini görür; bireysel NPC profillerini göremez. **[29 KASIM DEĞİŞİKLİĞİ]** Oynanan şehrin altı ideolojisinin yüzdelik dağılımı, hazırlık ve miting boyunca ekranın **solunda açıkça okunabilir sabit bir liste** olarak görünür. Host tarafından duyurulan kamusal şehir dağılımı kullanılır; gizli NPC profilleri ve şehir oy/destek oranları gösterilmez.
- Galibiyet **daha fazla şehir** kazanarak sağlanır; 3 şehir ve her şehirde zorunlu bir galip ile kazanan en az 2 şehir alır. Nüfus toplamı galibiyet ölçütü değildir.

## 2. Lobi, miting ve hareket
- İki oyuncu lobide **Hazırım** der; 5 saniye geri sayım başlar.
- Her şehirden önce **15 saniye hazırlık**. **[UYGULANMIŞ SONRAKİ KARAR]** 1→2, 2→3 şehir geçişlerinde önce mevcut 10 saniyelik şehir özeti gösterilir, sonra iki oyuncu da ayrı ayrı Ready vermeden geçilmez; ikisi hazır olduğunda 3 saniyelik senkron geri sayım başlar. 3. şehir bitiminde doğrudan ElectionNightPending korunur.
- **[M5 — 30 KASIM ONAYLI DEĞİŞİKLİK]** Her şehirde ilk konuşmacı rastgele belirlenir; oyuncular dönüşümlü **birer sahne konuşması**, toplam **iki slot** yapar.
- Her konuşmanın süresi **en fazla 30 saniye**, oyuncu isterse erkenden bitirebilir; biterse karşı propaganda da aynı anda sona erer.
- İki slot arasında **30 saniyelik sonuç inceleme** vardır. Host geri sayımı ancak o slotun sahne ve karşı propaganda son değerlendirmeleri tamamlandığında veya slot geçersiz sayıldığında başlatır. Paneller bu sürede etkileşimlidir; roller ve konumlar **geri sayımın sonunda** otomatik değiştirilir. İkinci konuşmadan sonra ek inceleme aralığı yoktur; değerlendirme sınırından doğrudan 10 saniyelik şehir özeti ve mevcut Ready akışına geçilir.
- Kürsüdeki oyuncu sahne üzerinde dolaşabilir ama sahneden çıkamaz. Karşı propaganda yapan rakip kalabalıkta serbest dolaşır ancak sahneye çıkamaz veya mitingden uzaklaşamaz. **[29 KASIM DEĞİŞİKLİĞİ]** **Tab** ile etkileşimli UI/sekme/butonlar ve serbest fare imleci açılır; Tab tekrar basılınca panel kapanır, fare kilitlenerek FPS kontrolüne dönülür. "Enter FPS Mode" butonuna ihtiyaç kalmaz. Sol şehir ideolojileri listesi bu geçişten etkilenmez. Ready ve End Speech gibi yetkili kontroller erişilebilir kalır.
- **Yalnızca mikrofon** ile konuşulur (yazıyla konuşma yok); STT konuşmayı metne çevirir, Ollama değerlendirir. Mikrofon hatasında konuşma sayacı durmaz.
- Kürsü konuşması hoparlör ile bütün kalabalığa gider. Karşı propaganda yapan oyuncunun sesini ve propaganda etkisini yalnızca **6 metre yarıçapındaki** NPC'ler alır. Seçim gecesi aynı odadaki oyuncular normal sesli sohbet eder.
- Rakip karşı propagandayı **30 saniyeye kadar kesintisiz** yapabilir; bireysel NPC diyaloğu veya fiziksel sabotaj/kavga yoktur. NPC'ler dinlemek için oyuncuya dönebilir, sonra sahneye döner.

## 3. NPC ve AI değerlendirme
- Her mitingde **100 görünür NPC** vardır; kendi altı ideolojilik profilleri bulunur ve şehrin rastgele dağılımını temsil ederler.
- NPC'ler konum değiştirmez, ancak yüzünü çevirme, alkışlama, yuhalama ve beden dili animasyonları oynatır.
- Her NPC'nin anlık tepki puanı: **%50 ideolojik uyum + %50 o anki konuşma kalitesi**.
- Tepkiler **0–39 yuhalama/protesto**, **40–59 sessiz/kararsız**, **60–100 alkış/tezahürat**.
- Ollama yaklaşık her **15 saniyede** konuşmaları değerlendirir (30 saniyede en fazla iki segment). Geç yanıt gelirse NPC önceki tepkisini sürdürür. Konuşma bitince **iki rolün son değerlendirmesi beklenir**; slot tamamlanınca veya geçersiz sayılınca ilk slotta 30 saniyelik inceleme başlar, ikinci slotta doğrudan şehir özetine geçilir.
- **[29 KASIM ONAYLI DEĞİŞİKLİĞİ — ESKİ 20 SN KURALINI GEÇERSİZ KILAR]** Bir kritik AI değerlendirme isteğinin (kuyrukta bekleme dâhil) **120 saniyelik** yanıt süresi sınırı vardır. AI yanıt vermiyorsa **maç iptal edilmez**; yalnızca ilgili konuşma sırası/turu **etkisiz ve geçersiz** sayılır, normal konuşma/geçiş sırası devam eder. O tur için puan, bağış, Overall güncellemesi veya NPC oy/destek etkisi uygulanmaz; tur içinde daha önce geçici işlenmiş etkiler host tarafından geri alınır/kalıcılaştırılmaz. Gecikmiş AI yanıtları eski tura işlenemez. Oyunculara açık "AI zaman aşımı — bu tur etkisiz" mesajı gösterilir. Bu kural yalnızca AI değerlendirme hatası içindir; oyuncu bağlantısı koparsa maçın iptal edilmesi kuralı korunur. Maç başlamadan önceki servis/AI hazır olma başarısızlığı ayrı bir başlangıç engelidir; henüz başlamamış bir turu geçersiz saymaz.
- Her NPC miting boyunca hem kürsü konuşmasından hem karşı propagandadan etkilenerek taraf değiştirebilir. Aynı NPC'ye ardışık propaganda giderek daha az etki eder.
- Karşı propaganda oyuncu başına şehir genelinde (M5: tek karşı propaganda penceresi boyunca) **en fazla +10 yüzde puanlık oy kaymasına** neden olabilir. Bu etki NPC desteğinde işlenir; seçim gecesinde bir daha bonus olarak eklenmez.
- **[VARSAYILAN]** Seyirci bazlı etkiler host tarafında deterministik hesaplanır ve replikasyon ile gösterilir; her NPC için LLM çağrısı yapılmaz. Her 15 saniyelik segment için azami bir AI değerlendirmesi alınır; 6 metrelik konum kontrolü segmentin sonunda yapılır.
- **[VARSAYILAN]** Azalan etki katsayısı, aynı NPC'ye aynı şehirde ardışık geçerli karşı propaganda segmentlerinde sırasıyla 1, 0,5, 0,25, 0,125...; toplam +10pp şehir sınırı her koşulda korunur. İlk iki oyuncunun ilk konuşmaları arasında nötr tepki varsayılır.

## 4. Overall ve ideoloji tutarlılığı
- Oyuncunun Overall'ı altı bağımsız 0–100 ideoloji değerinden oluşur. **İlk konuşmanın** değerlendirilen puanları doğrudan başlangıç Overall'ını oluşturur; başlangıçta bütün değerler 50 değildir.
- Sonraki her konuşmada her ideoloji için: **Overall = bu maçtaki geçerli tamamlanmış sahne konuşmalarının eksen puan toplamı / gerçek geçerli konuşma sayısı** (eşit ağırlık; sessiz/geçersiz tur ve karşı propaganda sayılmaz).
- İdeolojik gerilim + konuşmalar arası tutarsızlık oyuncuya seçim etkisi bakımından dezavantaj doğurur; oyuncu şehir için kimlik değiştirme riskini alır.
- Oyuncular birbirlerinin altı ideolojilik Overall değerlerini görebilir (**aşama 66=A**). Gizli para ve şehir destek/oy oranları bu kapsama girmez.
- **[VARSAYILAN]** Komünist↔Kapitalist ekseni ve diğer açıkça çelişen vaatlerin metinsel tutarlılığı; AI kalite skoru içindeki 'politicalConsistency' bileşeniyle temsil edilir. İdeolojilerin tamamını mekanik olarak sıfır toplamlı yapmayız. Ayrı ek gizli oy cezası eklemeyiz; çift sayım önlenir. Gerekirse içerik bazlı tutarlılık gözden geçirilir.

## 5. Bağış ve oy dönüşümü
- Başarıyla değerlendirilen her geçerli konuşma sonunda oyuncu **0–1000 PartyCredits** bağış kazanır. **AI zaman aşımı nedeniyle geçersiz sayılan turdan hiçbir bağış kazanılmaz ve sonuç puanı uygulanmaz.** Değerlendirme **%50 konuşma kalitesi + %50 seyirci desteği** ile belirlenir. Revision Phase 1: 3 sahne konuşması/oyuncu => teorik maksimum 3.000 PC. Başlangıç bakiyesi sıfırdır; formül ve telefon maliyetleri değişmez. Üst HUD'da sayacın hemen solundaki PartyCredits kutusu yalnızca yerel oyuncunun yetkili bakiyesini gösterir.
- Para maçta birikir; **seçim gecesi dışında hiçbir şeye harcanmaz**. Rakibin toplam bütçesi ve özel harcamaları gizlidir.
- Her konuşmadan sonra oyuncuya kendi **konuşma puanı, güncel Overall'ı ve o konuşmada aldığı bağış** gösterilir. Miting sonunda kısa **kişisel puan/bağış özeti** gösterilir, fakat şehir oy/destek oranları **seçim gecesine kadar gizlidir**. Diğer oyuncunun toplam parası gösterilmez.
- **[PHASE G — KONUŞMA GEÇMİŞİ]** Oyuncu şehir seçerek kendi bir sahne konuşmasını ayrı ayrı inceler; karşı propaganda kayıtları ayrı bölümde tutulur. Önceki şehirler maç sonuna kadar erişilebilir. Üstteki altı eksenli güncel Overall, seçilen eski konuşmadan bağımsızdır. Her kayıtta mevcut konuşma olarak AI'ya verilen aynen birleştirilmiş STT metni (ayrı geçmiş bağlam hariç), konuşma etkinliği, beş kalite ölçütü, o konuşmanın altı ideoloji puanı/açıklaması, ilgili bağış ve durum gösterilir. Başlamamış/devam eden/bekleyen/tamamlanan/geçersiz kayıtlar ayırt edilir; geçersiz slotta eldeki STT korunur, puan veya bağış uydurulmaz. Segmentler, karşı propaganda ve sonraki şehirler eski son kayıtların üzerine yazmaz. Geçmiş oyuncuya özeldir, maç başına sınırlıdır; ses dosyası kaydedilmez ve görüntüleme için ek LLM çağrısı yapılmaz.
- Miting sonunda NPC seçmen tercihleri kilitlenir; sonradan başka şehirdeki konuşmalar o şehrin oylarını değiştirmez.
- Her NPC en sonunda A ya da B'ye oy verir; oy kullanmama/çekimserlik yoktur. **100 NPC şehrin tamamını temsil eder**; 60/40 NPC sonucu %60/%40 oya ölçeklenir, ardından şehir nüfusundan sayısal oy hesaplanır.
- **[VARSAYILAN]** Kararsız veya eşit destekli NPC'ler miting sonunda şehrin rastgele seed'iyle deterministik olarak A/B'ye atanır. Nüfusa ölçekleme sonucu kişi sayısı tam sayı kalacak şekilde dağıtılır. Sahnedeki yaklaşık NPC oranı ile kapalı seçim oranları aynı kalır.
- Konuşma ve karşı propaganda NPC desteğinde işlenir, seçim gecesi tekrar uygulanmaz. Phase 4A ile yalnızca şehir kilidinde bir kez, kamusal şehir ideolojisine uyumlu Overall uzmanlaşma farkı için en fazla 3 yüzde puanlık ek aktarım uygulanır; nüfus korunur.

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
- Daha fazla şehir (en az 2/3) alan oyuncu maçı kazanır. Kazananın **60 saniyelik balkon konuşması** vardır; halk ne derse desin coşkuyla alkışlar (AI scoring veya oy etkisi yoktur).
- Ardından mizahi **etkileşimli depo finali**: kazanan FPS kontrolünde hareket edip kurgusal silahlı final eylemini tetikler. **[VARSAYILAN]** Grafik şiddet/gore yok, kısa teatral animasyon ve maç sonu ekranı kullanılır; bu mekanik ekstra rekabet avantajı sağlamaz.
- Oyuncu koparsa maç **iptal edilir ve kazanan yoktur**; yeniden bağlanma/otomatik hükmen kazanma yok.

## 8. Teknik ilkeler ve 4 günlük MVP önceliği
- Mevcut çalışan bileşenler: Unity 6.3, Photon Fusion 2 bağlantı testi, ASP.NET Core backend, Speech Evaluation, Ollama llama3.1:8b, MCP, BM25 RAG ve Unity Commander paneli. Bu servislerin çalışması **gerçek gameplay entegrasyonunun tamamlandığı anlamına gelmez**.
- Oyunun yetkili kaynağı Fusion **host** olacak. NPC profilleri, rastgele seed, sıra, süreler, bütçe, satın alma ve seçim sonuçları host tarafından yönetilecek. Her istemciye yalnızca yetkili bilgileri gönderilecek.
- Mikrofon sesli sohbeti + konuşmayı metne dökme (STT) ayrı iki teknik sorundur. Llama 3.1 ses tanıma yapmaz; mevcut Speech Evaluation metin alır. **[VARSAYILAN]** MVP'de yerel veya uygun basit STT çözümü kullanılacak; gerekirse canlı altyazı yalnızca debug amaçlı görünür, metin girme oyun mekaniği olmayacak.
- 15 saniyelik AI segmentleri ve **120 saniyelik kritik AI timeout** gecikmeleri gerçek donanımda performans testine tabidir. Sağlamlık, tüm ayrıntıları birebir sergilemekten önceliklidir.
- 4 günlük MVP aşamaları:
  - **Gün 1:** host-authoritative maç state machine; 2 oyuncu lobby ready; rastgele 3 şehir ve ideoloji; 15s hazırlık, 30s konuşmalar, geçişler; FPS sahne yerleşimi basit primitive objelerle.
  - **Gün 2:** mikrofon/STT entegrasyonu; konuşma+karşı propaganda değerlendirme köprüsü; 100 NPC veri profili ve basit tepkiler; Overall ve bağış hesaplaması.
  - **Gün 3:** kilitlenen şehir oyları, seçim gecesi 30s sayım ve 15s gizli telefon, beş satın alma, host gizlilik kontrolü, eşitlik ve galibiyet.
  - **Gün 4:** iki PC/iki instance multiplayer uçtan uca test, hata düzeltmeleri, minimum balkon+depo finali, UI düzeni ve teslim videosu.
- Zaman yetmezse: **önce oyuncuların iki instance ile tek tam maç oynayabilmesini sağlayın**. İleri NPC animasyonları, gelişmiş 3D sahne, ayrıntılı kamera, çok rafine STT ve final sinematiği sonradan sadeleştirilebilir. İşlevler çalışmadan görsel cilaya zaman harcanmamalıdır.
- **Güncel durum:** Kullanıcı sonraki mesajlarında geliştirmeye izin vermiştir. Bu belgenin 27 Kasım tarihli ilk sürümündeki "kodlama için henüz izin yok" ibaresi tarihsel durumdu; artık geçerli değildir. [VARSAYILAN] işaretli önceki varsayımlar, açıkça değiştirilmeyen yerlerde korunur.


## 9. 29 Kasım 2026 — Değişiklik özeti ve kabul ölçütleri

Bu bölüm, önceki onaylı kurallara karşı **yalnızca aşağıdaki son kullanıcı revizyonlarını** tanımlar. Ayrıntılı önceki kurallar aynen yürürlüktedir.

1. **Şehir ideoloji listesi:** Sol tarafta altı ideoloji adı ve yüzde değerleri; her maç rastgele belirlenmiş, toplam %100 olan kamusal mevcut-şehir verisi. Sahne hazırlığında ve altı konuşma sırasında görünür. Oyuncu Overall'ı, gizli NPC eğilimleri ve şehir oy yüzdeleriyle karıştırılmaz.
2. **Tab / FPS kontrolü:** Tab paneli açtığında fare görünür ve FPS kamera kontrolü durur; tekrar Tab ile UI paneli kapanır ve fare kilitlenir. Eski "Enter FPS Mode" zorunluluğu kaldırılır. Hazırlık, konuşma, özet ve Ready durumlarında odak ve kontrol yetkisi doğru korunur.
3. **AI yanıt sınırı:** 20 saniye yerine **120 saniye**, sunucu/host tarafından gerçek süreyle izlenir; bekleme, kuyruk ve geç gelen yanıtlar ayrı test edilir.
4. **Etkisiz tur:** 120 saniye içinde geçerli kritik değerlendirme tamamlanmazsa konuşmacı/karşı propagandacıdan oluşan **o konuşma slotu** uygulanmamış sayılır: sıfır puan yazmak yerine *skipped/invalid* durumu; bu slotun bağış, Overall, NPC yönelim/etki ve seçim desteği mutasyonları yapılmaz veya atomik geri alınır. Geçersiz slot iki turdan biri olarak tüketilir; sonraki sıraya geçilir. Başka turlar ve önceki şehirlerin kilitli oyları değişmez. Bu, kullanıcıdaki 'o turu etkisiz eleman gibi' ifadesi için tek bir slotu atomik sayan uygulama yorumudur; karşı propagandanın ayrı tutulması gerektiği görülürse açıkça raporlanır.
5. **Diğer iptal şartları:** Oyuncu kopması hâlâ maçı iptal eder. İlk lobi AI warmup/servis erişim sorunu için anlaşılır hata ve tekrar deneme sunulur; henüz başlamamış maçta tur atlanmaz.
6. **Test beklentileri:** Her iki PC'de aynı build, altı ideoloji listesinin doğru olması; Tab iki yönlü toggle ve fare kilidi; sahte geciken AI isteğinde 119/120+ saniye sınırları; sunucuda yalnızca bir slotun etkisiz oluşu; eski/geç cevapların göz ardı edilmesi; 5 şehir/10 slot, 4 Ready kapısı, gizli oy/para değişmezliği.

**Uygulama notu:** Bu dosya yeni kabul edilen hedef davranışları tanımlar; önceden alınan Task 7.5 Phase E build'leri bunları henüz uygulamıyor olabilir. Codex uygulaması ve iki PC doğrulaması gereklidir.

## 10. Phase G — onaylı inceleme ve geçmiş revizyonu

Şehir içi 5 saniyelik rol geçişi, yukarıda tanımlanan **30 saniyelik host-senkron sonuç inceleme süresiyle** değiştirilmiştir. M5 ile bu süre her şehirdeki tek konuşmacı değişimine uygulanır. “Latest Update / Previous Final / Next Final” yerine şehir, bir sahne konuşması ve ayrı karşı propaganda geçmişi kullanılır. Tab, soldaki kamusal şehir listesi, 30 saniyelik konuşma, 15 saniyelik hazırlık, iki Ready kapısı, 120 saniyelik atomik AI hata kuralı, puan/Overall/bağış/oy hesapları ve bağlantı kopunca iptal kuralı korunur. Seçim gecesi bu değişikliğin kapsamı dışındadır.

## 11. M5 — TARİHSEL / §12 ile geçersiz kılınan süre ve şehir sayısı


Önceki altı slot/60 saniye hükümleri yerine beş şehirde toplam on slot, oyuncu başına beş sahne konuşması ve slot başına en fazla 90 saniye geçerlidir. Her slotta karşı propaganda eşzamanlıdır. Birleştirilmiş STT metni en fazla altı adet 15 saniyelik segmentten oluşur. Sahne ve karşı propaganda final değerlendirmeleri aynı atomik slotun parçasıdır; 120 saniyelik hata/geçersizleştirme kuralı değişmez. İlk Overall kurulumu ve sonraki eşit ağırlıklı geçerli sahne ortalaması, NPC 6 metre etkisi, bağış ve telefon formülleri değişmez. Dört Ready kapısı, seçim sayımı, runoff, 60 saniyelik balkon ve depo finali korunur. Yerel PartyCredits göstergesi bilgi amaçlıdır ve karşı oyuncunun özel verisini içermez.

## 12. Revision Phase 1 — 3 Aralık 2026 onaylı değişiklik

Bu dalda güncel kampanya yalnızca İzmir (150.000), Konya (120.000) ve Erzincan (75.000) şehirleridir: toplam 345.000 seçmen, rastgele tekrarsız sıra. Silivri ve Merkür aktif oyunda yoktur; tarihsel kaynakları/sanat varlıkları korunur. Şehir başına oyuncular birer kez konuşur: iki slot × en fazla 30 saniye; maç toplamı altı sahne konuşması. Eşzamanlı karşı propaganda ve erken bitirme korunur. Rol başına en fazla iki adet 15 saniyelik STT segmenti (erken bitişte kısmi segment), iki rolün finalleriyle slot başına en fazla altı değerlendirme kaydı. 120 saniyelik kuyruk dâhil atomik geçersizleştirme korunur. 1→2 ve 2→3 Ready kapıları değişmeden çalışır; üçüncü şehir özetinden doğrudan seçim gecesine geçilir. Maç kazananı en az iki şehri alır. 30 saniyelik sayım, 15 saniyelik telefon, beş satın alma seçeneği/fiyatları, runoff, 60 saniyelik balkon, depo ve WIN akışı değişmez. Başlangıç parası sıfır; oyuncu başına üç bağış fırsatı, teorik tavan 3000 PartyCredits. Ekonomi otomatik dengelenmez. Llama puanlama, Overall eşit ağırlıklı ortalama, STT, VoiceFix.1, 60 FPS ve M1–M6 asistan davranışı korunur.
