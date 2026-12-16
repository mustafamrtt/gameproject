# Otonom Yarış Simülasyonu ve Takviyeli Öğrenme (DQN) Tabanlı Yapay Zekâ Sistemi

Bu proje, **Unity** oyun motoru üzerinde geliştirilen çok ajanlı (multi-agent) 3B savaş-yarış (combat racing) oyunu ile **Python (PyTorch)** tabanlı Derin Q-Ağı (**Double DQN**) yapay zekâ sunucusunun **TCP/IP soket protokolü** üzerinden gerçek zamanlı olarak haberleştiği hibrit bir otonom sürüş sistemidir.

## 🔗 Hızlı Erişim Bağlantıları

* **🎮 Oynanabilir Oyun (Build / İndirme Bağlantısı):** [Oyunu İndir ve Oyna](https://github.com/mustafamrtt/gameproject/releases)
* **🎬 Oynanış Videosu (Gameplay):** [Oynanış Videosunu İzle](https://drive.google.com/file/d/1SZLIkTjlzNxNOyL0dW7_athCEy2t-2cZ/view?usp=sharing)

## 📖 Oyun Hikayesi ve Oynanış

### Hikaye
Yakın gelecekte otonom sürüş teknolojilerinin sınırlarını test etmek amacıyla kurulan **Apex Circuit** turnuvasında, sürücüler yalnızca hızlarıyla değil, pist üzerindeki taktiksel silah sistemleriyle de hayatta kalmaya çalışır. Oyuncu, kendi kendini eğiten yapay zekâ pilotlarına karşı yüksek tempolu pistlerde birinci olmaya çalışırken hem viraj hakimiyetini korumalı hem de pistten topladığı yetenekleri rakiplerini yavaşlatmak için doğru anda kullanmalıdır.

### Oynanış Mekaniği
* **Yarış ve Tur Sistemi:** Araçlar spline tabanlı pist üzerindeki checkpoint'lerden sırayla geçerek turları tamamlar. Pist dışına çıkma (off-track) tekerlek tutuşunu ve hızı etkiler.
* **Toplanabilir Yetenek Kutuları (Skill Pickups):** Pistin belirli noktalarında periyodik olarak yenilenen yetenek kutuları üzerinden geçildiğinde araç 3 farklı yetenekten birini kuşanır:
  1. **Lazer (Laser - 5 Şarj):** Önündeki rakiplere çift namlulu enerji atışı yaparak darbe ve zıplatma etkisiyle hızlarını keser.
  2. **Güdümlü Bomba (Homing Bomb):** Görüş konisindeki en yakın rakibe kilitlenip takip eder ve çarpışma anında itme kuvveti uygular.
  3. **Yağ Tuzağı (Oil Slick):** Aracın arkasına kaygan yağ birikintisi bırakır; üzerinden geçen rakiplerin kontrolünü kaybedip kendi etrafında dönmesine ($360^\circ$ spin) yol açar.
* **Oyun Modları:** Kullanıcı ister eğitilmiş yapay zekâ ajanlarına karşı yarışabilir (`test` modu), ister sıfırdan veya mevcut ağırlıklar üzerinden ajanların öğrenme sürecini canlı izleyebilir (`train` modu).

## 🖼️ Oyun İçi Görseller

| Pist Başlangıcı ve Yarış Mücadelesi | Yetenek Kullanımı ve Yapay Zekâ Sensörleri |
| :---: | :---: |
| ![Oyun İçi Görsel 1](ss_0.png) | ![Oyun İçi Görsel 2](ss_1.png) |

---

## 1. Teknik Mimari ve Sistem Yapısı

* **Ayrık Mimari (Decoupled Architecture):** Fizik simülasyonu, sensör algılama ve ödül hesaplama işlemleri Unity tarafında yürütülürken; sinir ağı çıkarımı (*inference*), deneyim tekrarı (*Experience Replay*) ve gradyan güncelleme adımları Python sunucusunda gerçekleştirilir.
* **Çoklu Ajan Toplu İşleme (Batch Multi-Agent RL):** Pistteki tüm yapay zekâ ajanlarının **20 boyutlu durum (state)** vektörleri tek bir JSON paketinde toplanarak sunucuya iletilir; sunucu tüm ajanlar için tek bir toplu ileri yayılım (*batch forward pass*) ile **11 aksiyondan** birini üretir.
* **Adım Senkronizasyonu:** Eğitim ve test sürecinde deterministik fizik adımları elde etmek amacıyla Unity fizik motoru `SimulationMode.Script` moduna alınarak sunucu yanıtlarına kilitlenir.

```text
+-------------------------------------------------------+
|                   UNITY (C# Client)                   |
|                                                       |
|  SpawnManager ──► CarAIAgent[] (20 State & Ödül)      |
|                         │                             |
|                 SimulationManager                     |
|         (Physics.Simulate & Adım Döngüsü)             |
|                         │                             |
|               TcpAiClient (Client.cs)                 |
+-------------------------┼─────────────────────────────+
                          │  TCP/IP (127.0.0.1:7000)
                          │  Newline-Delimited JSON (\n)
                          ▼
+-------------------------------------------------------+
|               PYTHON AI BACKEND (PyTorch)             |
|                                                       |
|  server.py (TCP Sunucusu & Paket Ayrıştırıcı)         |
|      ├──► training.py (Double DQN + ReplayMemory)     |
|      └──► inference.py (11 Action Maskeli Çıkarım)    |
+-------------------------------------------------------+
```

---

## 2. Dizin ve Script Yapısı

### A. Python AI Backend (`Backend/`)
| Dosya | Görev |
| :--- | :--- |
| `server.py` | `127.0.0.1:7000` üzerinde çalışan TCP sunucusudur. `--mode` (`train`/`test`) ve `--model` (`trained`/`untrained`) argümanlarını ayrıştırır, `\n` ayraçlı JSON paketlerini işler ve hazır olduğunda `SERVER_READY` sinyali üretir. |
| `dqn.py` | **20 girişli durum (state)** vektörünü **11 ayrık aksiyonun (action)** Q-değerlerine dönüştüren 3 katmanlı Tam Bağlantılı (MLP: `20 -> 128 -> 128 -> 11`, ReLU) sinir ağı mimarisidir. |
| `experience.py` | Maksimum $100.000$ geçiş kapasiteli (`deque`) deneyim tekrarı belleği (`ReplayMemory`) yapısını içerir. |
| `training.py` | Double DQN algoritması, yumuşak hedef ağ güncellemesi ($\tau = 0.005$), $\epsilon$-greedy keşif stratejisi, geçersiz aksiyon maskeleme ve otomatik checkpoint kaydı (`checkpoint.pth`, `trained.pth`) işlemlerini yürütür. |
| `inference.py` | Eğitim tamamlandıktan sonra `trained.pth` veya `untrained.pth` ağırlıklarını yükleyerek maskeli açgözlü (*greedy*) politika ile aksiyon tahmini yapar. |
| `server.spec` | Python sunucusunu bağımsız çalıştırılabilir `server.exe` haline getirmek için kullanılan PyInstaller yapılandırma dosyasıdır. |

### B. Unity Simülasyon ve Oyun Sistemleri (`Assets/Scripts/`)
| Dosya | Görev |
| :--- | :--- |
| `SimulationManager.cs` | Bağlantı durumuna göre fizik modunu (`FixedUpdate` $\leftrightarrow$ `Script`) yönetir, ajan gözlemlerini toplar, sunucuya gönderir ve gelen aksiyonları `_actionRepeat` adımı boyunca fizik motoruna uygular. |
| `PythonServerLauncher.cs` | Oyun/eğitim başladığında arka planda `server.exe` sürecini başlatır, `SERVER_READY` çıktısını bekler ve TCP istemcisini bağlar. |
| `Client.cs` & `ProtocolModels.cs` | Asenkron TCP soket yönetimi (`ConnectWithRetryAsync`, `SendBatchObservationAsync`), `SemaphoreSlim` tabanlı iş parçacığı güvenliği ve JSON veri paketlerini (`ObservationPacket`, `BatchObservationPacket`, `ActionPacket`, `BatchActionPacket`) tanımlar. |
| `CarAIAgent.cs` | **20 boyutlu durum (state)** vektörünü derler, adım bazlı ve olaya dayalı ödül/ceza hesaplamalarını yapar, terminal durumları (`OffTrack`, `ReverseTimeout`, `CheckpointTimeout`) denetler ve bölüm sıfırlama (`ResetAgent`) işlemlerini yönetir. |
| `CarSensors.cs` | 7 yönlü kenar ışın taraması (raycast) ve pist spline yönelimine göre işaretli mesafe hesabı, tekerlek pist dışı oranı, ileri hız normalizasyonu ve yakın rakip/pickup/yağ taraması yapar. |
| `CarController.cs` | Hıza duyarlı direksiyon yumuşatma (`_steerFadeSpeed`), motor/fren torku dağılımı ve 3 aktif yeteneğin (Lazer, Güdümlü Bomba, Yağ) kullanım mantığını yürütür. |
| `CheckpointTracker.cs` & `GameManager.cs` | Spline üzerindeki checkpoint'leri sıralar, düzlem geçişi ve tetikleyici kontrolleriyle tur/checkpoint takibi yapar, eğitimde rastgele başlangıç noktası üretir. |
| `SpawnManager.cs` | Yarış başlangıcında araçları grid düzeninde piste yerleştirir ve belirli yoğunlukta (`_skillDensity`) yetenek kutularını periyodik olarak oluşturur. |
| `RaceManager.cs` | Tur sayısı, geçilen checkpoint indeksi ve bir sonraki hedefe olan mesafeye göre araçların anlık sıralamasını hesaplar. |
| `ProjectileController.cs`, `LaserController.cs`, `BombController.cs`, `OilController.cs`, `RoadSlimeProjector.cs`, `SkillContainer.cs` | Toplanabilir yetenek kutularını, lazer itme/zıplatma fiziğini, hedef takipli bombaları ve yol yüzeyine projeksiyon yapan kaygan yağ tuzaklarını yönetir. |
| `Audio/Engine.cs`, `Audio/Skill.cs`, `Audio/AudioSettings.cs` | Hıza bağlı çok katmanlı motor sesi sentezini, 3B uzamsal yetenek ses efektlerini ve kalıcı ses ayarlarını yönetir. |

---

## 3. Yapay Zekâ Modeli ve Matematiksel Formülasyon

### A. Durum Uzayı (State Space — 20 Boyut, $\mathbb{R}^{20}$)
| İndeks | Değişken | Aralık | Açıklama |
| :---: | :--- | :---: | :--- |
| `[0..6]` | Kenar Mesafe Sensörleri | $[-1, 1]$ | Saat yönünde 7 raycast; $0$: engel yok, $\pm 1$: çarpışma yakınlığı (spline merkezine göre işaretli). |
| `[7]` | Normalize İleri Hız | $[-1, 1]$ | Aracın ileri yönündeki hızının maksimum hıza ($35\text{ m/s}$) oranı. |
| `[8]` | Pist Dışı Tekerlek Oranı | $[0, 1]$ | `Ground` etiketli zemine temas eden tekerlek sayısı / $4$. |
| `[9..10]` | En Yakın Rakip Konumu | $[-1, 1]$ | Aracın yerel koordinat sisteminde en yakın rakibin göreli $(X, Z)$ konumu. |
| `[11..12]` | Hedef Checkpoint Konumu | $[-1, 1]$ | Sıradaki checkpoint'in araca göre göreli $(X, Z)$ vektörü. |
| `[13..15]` | Yetenek Hazır Durumu | $\{0, 1\}$ | Sırasıyla **Lazer** (`[13]`), **Bomba** (`[14]`) ve **Yağ** (`[15]`) yeteneklerinin aktiflik durumu. |
| `[16..17]` | En Yakın Yetenek Kutusu | $[-1, 1]$ | Ajanın elinde yetenek yoksa en yakın `Pickup` objesinin göreli $(X, Z)$ konumu. |
| `[18..19]` | En Yakın Yağ Tuzağı | $[-1, 1]$ | Çevredeki en yakın `Oil` tehlikesinin göreli $(X, Z)$ konumu. |

### B. Aksiyon Uzayı ve Maskeleme (Action Space — 11 Ayrık Aksiyon, $|\mathcal{A}| = 11$)
Ajan **11 ayrık aksiyondan** birini seçer: `[Direksiyon, Gaz/Fren, Yetenek ID]`

| ID | Vektör | Açıklama | ID | Vektör | Açıklama |
| :---: | :--- | :--- | :---: | :--- | :--- |
| **0** | `[0.0, 1.0, 0]` | Düz Gaz | **6** | `[-1.0, -1.0, 0]` | Sol + Fren |
| **1** | `[-1.0, 1.0, 0]` | Sol + Gaz | **7** | `[1.0, -1.0, 0]` | Sağ + Fren |
| **2** | `[1.0, 1.0, 0]` | Sağ + Gaz | **8** | `[0.0, 1.0, 1]` | Gaz + **Lazer Ateşle** |
| **3** | `[0.0, -1.0, 0]` | Düz Fren | **9** | `[0.0, 1.0, 2]` | Gaz + **Bomba Fırlat** |
| **4** | `[-1.0, 0.0, 0]` | Sol + Gazsız | **10** | `[0.0, 1.0, 3]` | Gaz + **Yağ Bırak** |
| **5** | `[1.0, 0.0, 0]` | Sağ + Gazsız | | | |

> **Aksiyon Maskeleme (Action Masking):** Sinir ağının çıkış katmanında, envanterde bulunmayan yetenek aksiyonları (`8, 9, 10`) ve araç durma noktasındayken geri gitmesini önlemek amacıyla fren aksiyonları (`3, 6, 7`) $-\infty$ (`-1e9`) ile maskelenir.

### C. Ödül Fonksiyonu (Reward Shaping)
* **İlerleme ve Hız Ödülleri:** Bir sonraki checkpoint'e yaklaşma miktarı ($\Delta d \cdot 0.12$), checkpoint geçişi ($+2.0$), tam tur tamamlama ($+10.0$), pist içinde ileri yönlü hız ($v \cdot \cos\theta \cdot 0.015$) ve yetenek kutusu toplama ($+0.25$).
* **Cezalar ve Terminal Durumlar:** Adım başına zaman cezası ($-0.005$), ani direksiyon salınımı ($-|\Delta \text{steer}| \cdot 0.01$), checkpoint'ten uzaklaşma ($\Delta d \cdot 0.20$), duvar yakınlığı uyarısı, kısmi pist dışı sürüş ($-0.12 \cdot \text{oran}$), yağ tuzağına yakalanma ($-0.40$) ve bölüm sonlandırıcı cezalar (`OffTrack`: $-5.0$, `ReverseTimeout`: $-5.0$, `CheckpointTimeout`: $-4.0$).

### D. Double DQN Eğitim Hiperparametreleri
* **Algoritma:** Double DQN + Huber Loss (`SmoothL1Loss`) + Gradyan Kırpma (`clip_grad_value_ = 100`)
* **Optimizasyon:** AdamW (`amsgrad=True`), Öğrenme Oranı $\alpha = 3 \times 10^{-4}$, İndirgeme Faktörü $\gamma = 0.99$
* **Hedef Ağ Güncellemesi:** Polyak Averaging ($\tau = 0.005$)
* **Bellek ve Yığın:** `ReplayMemory` kapasitesi $100.000$, ısınma eşiği $4.096$, `BATCH_SIZE = 128`
* **Keşif ($\epsilon$-greedy):** $\epsilon_{\text{start}} = 0.90 \rightarrow \epsilon_{\text{end}} = 0.02$ (`EPS_DECAY = 75000`)

---

## 4. Kurulum ve Çalıştırma

### Gereksinimler
* **Unity:** Unity 6 (veya `Awaitable` ve `Unity.Splines` paketlerini destekleyen güncel sürüm)
* **Python:** Python 3.10+ (`torch`, `numpy`)

### Adım 1: Python Sanal Ortamının Hazırlanması
```bash
cd Backend
python -m venv .venv
.venv\Scripts\activate
pip install torch numpy
```

### Adım 2: Sunucuyu Başlatma (Manuel veya Otomatik)
* **Manuel Başlatma (Geliştirme/Eğitim):**
  ```bash
  python server.py --host 127.0.0.1 --port 7000 --mode train --model untrained
  ```
  *(Eğitilmiş ağırlıklarla test etmek için `--mode test --model trained` parametrelerini kullanın.)*
* **Otomatik Başlatma (Build):** `PythonServerLauncher` bileşeni, `StreamingAssets/Backend/server.exe` dosyasını otomatik olarak başlatır ve `SERVER_READY` sinyalini aldıktan sonra TCP bağlantısını kurar.

### Adım 3: Unity Simülasyonunu Çalıştırma
1. Sahnede `GameManager`, `SpawnManager`, `SimulationManager` ve `TcpAiClient.Client` bileşenlerinin aktif olduğundan emin olun.
2. Eğitim hızlandırma için `SimulationManager` üzerinden `_fastSimulation = true` ve `_actionRepeat = 4` ayarlarını kullanın.
3. Unity Editor'da **Play** butonuna basın; bağlantı kurulduğunda fizik motoru otomatik olarak sunucu adımlarına senkronize olacaktır.