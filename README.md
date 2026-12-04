# Current revision: Phase 4A

Based on verified Phase 4 contextual advisor. Overall is the equal-weight mean of valid stage speeches; city-aligned specialization transfers at most 3 percentage points once at city lock. See `PHASE4A_OVERALL_VERIFICATION.md` and approved public rule corpus. Other Phase 4 systems are preserved.

# Current isolated revision: Phase 5B Speech Timing

The Phase1.5 OpenAI baseline is preserved in its own packages. This source uses three cities, two 40-second slots per city and nine untimed two-player gates (preparation, first-slot review, city summary). Summary Ready loads the next city directly or enters election night after city three. Pending AI cannot accept Ready; AI120 and active election/phone/finale timers are unchanged. Both stage Ready gates now start a single host-synchronized 5-second HAZIRLAN countdown, then live speech. See `PHASE5B_SPEECH_TIMING_VERIFICATION.md` and `docs/PHASE5B_SPEECH_TIMING_RULES.md`. All verified Phase5A UI and Phase4B mute remain intact.

> **Phase 1.5 current runtime:** OpenAI Responses replaces all local LLM inference. See `Backend/PoliticalAI/OpenAI/README.md` and `PHASE_1_5_OPENAI_API_MIGRATION_VERIFICATION.md`. Earlier provider/setup descriptions below are historical; do not start Ollama for this version.

# Politicians Never Lie

Unity 6000.3.9f1 ve Photon Fusion Host Mode üzerinde iki oyunculu siyasi kampanya oyunu. Güncel oyun: üç şehir (İzmir, Konya, Erzincan), şehir başına iki adet en fazla 40 saniyelik sahne slotu, eşzamanlı karşı propaganda, özel PartyCredits ve seçim gecesi. Kazanan en az iki şehri kazanır. Yetkili kurallar: `Politicians_Never_Lie_Guncel_Gameplay_Spec_2026-11-29.md` §12 ve sonraki doğrulama raporları.

## M6.1 taşınabilir özel test

- Host PC: `D:/PNL_Distribution/M6/Host/PoliticiansNeverLie.exe`
- Client PC: `D:/PNL_Distribution/M6/Client/PoliticiansNeverLie.exe`
- Geliştirme build'i: `D:/PNL_Distribution/M6/Development/`
- Sonuç ve dosya hash'leri: `D:/PNL_Distribution/M6/M6_FINAL_RELEASE_VERIFICATION.md` ve `Verification/`.

Klasörün tamamını hedef PC'ye kopyalayın. EXE'yi açın, isim girin, Host oda kursun ve Client aynı odaya katılsın. Servis hazırlığı tamamlanınca iki oyuncu Ready verir. Player için Python/.NET SDK/Ollama/Unity Hub kurulumu gerekmez. Windows x64, güncel GPU sürücüsü, mikrofon izni ve Photon internet erişimi gerekir. Tek kullanıcıda aynı anda tek paketli oyun çalışır.

Her PC kendi STT'sini 8765'te çalıştırır. Yalnız Host, PoliticalAI/MCP 5166 ve Ollama 11434 kullanır. Client AI isteği Fusion Host gateway üzerinden gider. Bu portları LAN/internete açmayın. M6 Host yoksa süreç içinde rastgele `PNL_MCP_HOST_KEY` üretir; açıkça ayarlanmış anahtarı korur. Uyumlu hizmetler yeniden kullanılır, yabancı/uyumsuz port sahibi kapatılmaz. Oyunun başlattığı süreçler normal çıkışta veya parent kapanınca temizlenir. Hatalarda paket dosyaları/port çakışması kontrol edilip Retry kullanılabilir.

## AI entegrasyonu

`Backend/PoliticalAI` .NET 9 backend, resmî MCP ASP.NET SDK, mevcut llama3.1:8b, BM25 ve schema-valid phone ActionPlan içerir. Beş araç: `get_current_city_public`, `get_public_overall_profiles`, `get_match_phase`, `get_public_recent_events`, `search_game_knowledge`. İlk dört canlı public state okur; gizli oy, NPC verisi, bakiye veya satın alma modele aktarılmaz.

İki isimli oyuncu bağlandıktan sonra lobi/inceleme/Ready ekranında AI Campaign Assistant açılır. Bileşik örnek: “Mevcut şehrin ideolojik dağılımını ve benim kamusal Overall profilimi güncel oyun kurallarıyla karşılaştır.” Araçları model seçer; evidence/citations görünümünde gerçek çağrı ve source/chunk incelenir. RAG örnekleri: “Overall nasıl güncellenir?”, “Çiğ köfte kaç PC?”, “AI zaman aşımında ne olur?”

Seçim sayımında “En düşük maliyetli tek telefon seçeneğini öner. Bakiye bilinmiyor.” sorusuyla plan istenir. Öneri otomatik yürütülmez. Mevcut 15 saniyelik spending fazında kendi telefonda E, ardından AI proposal/review → Approve veya Reject kullanılır. Host güncel sahiplik, faz, mesafe, expiry ve bakiye/mask doğrular. Başarısız öneride normal manuel telefon akışı korunur.

## Geliştirme ve kanıt

Unity kaynağı `Assets`, `Packages`, `ProjectSettings`; backend testleri:

```powershell
dotnet test Backend/PoliticalAI/Tests/PoliticalAI.Tests.csproj --no-restore
```

İlk geliştirme kurulumunda .NET 9 SDK/NuGet restore ve Unity paket erişimi gerekir. PhotonAppSettings yerel sağlanır, Git'te/akademik kaynak arşivinde credential asset'i yoktur. M6 player paketleri derlenmiş test yapılandırmasını içerir. `Tools/Verification` test driver'ları final player'a dahil edilmez. Unity inherited check girişi `M5Checks.Verify`; D: yerel clean-build girişi `M6Build.Deliverables`. Script'lerin isolated clone/yerel yol varsayımlarını başka makinede uyarlayın.

M1–M5 raporları kökte, frozen M4 dataset ve raw ölçümler `evaluation/cse377` altında. 79/99 tool decisions, 5,327s mean, 3/3 valid plan ve 23 güvenlik olgusu **M4 baseline**'dır. Başarısızlıklar korunur. Bu ölçümler M6 yeni benchmark'ı veya fiziksel iki-PC kabulü değildir.

Özel akademik materyal ve dokuz-demo rehberi `Deliverables/CSE377_Final/` ve `docs/CSE377_Presentation/` içinde hazırlanır; bu iki klasör bilinçli Git-ignored. Özel repo: https://github.com/arik-xlr8/Politicians-Never-Lie. Kaynak/artwork kamu dağıtımı için lisans temizliği yapılmış sayılmaz. `ONE_CLICK_DEPENDENCY_INVENTORY.md` ve audio attribution dosyasını koruyun. RTS tema eşdeğerliği/C# MCP yazılı onayı, öğrenci katkı beyanı, temiz Windows ve fiziksel iki-PC/90s mikrofon kabulü ayrıca gereklidir.
