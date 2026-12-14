# Valet Ngebut — Game Design Document (GDD)

## 1. Gambaran Umum Game
* **Judul:** Valet Ngebut
* **Genre:** 2D Top-Down Time-Management, Arcade Valet Driving & Endless Wave Survival
* **Tema & Latar:** Petugas valet di **Grand Megah Hotel** yang harus melayani tamu hotel dari pagi hingga larut malam—mengambil kunci mobil di lobi, memarkirkan kendaraan dengan rapi di area parkir, lalu mengembalikannya tepat waktu sambil menghindari lalu lintas jalan utama dan menjaga reputasi hotel.
* **Engine & Spesifikasi Teknis:** Unity `6000.3.6f1` (URP 2D, `100` PPU), `Unity.Cinemachine` (`3.1.8`), `Unity.InputSystem`, TextMeshPro.
* **Target Pengalaman Bermain:** Cepat, tegang namun memuaskan (*snappy arcade feel*). Pemain harus menyeimbangkan kecepatan lari, ketepatan menyetir dengan fisika Ackermann 2D, prioritas kesabaran tamu, serta kehati-hatian menghadapi lalu lintas NPC dan cuaca hujan.

---

## 2. Core Gameplay Loop & Alur Permainan

### A. Siklus State Game (`GameState`)
1. **`MainMenu`:** Layar utama Grand Megah Hotel dengan ringkasan kontrol dan tombol **MULAI WAVE**.
2. **`ShiftIntro` (Wave Intro):** Banner transisi berdurasi `2.4` detik menampilkan nomor dan nama Wave (contoh: `WAVE 1 / Pagi Cerah / SIAP KERJA!`).
3. **`ShiftActive` (Wave Berlangsung):** Fase gameplay utama sampai seluruh kuota tamu pada wave tersebut selesai dilayani/keluar atau Bintang reputasi habis (`0`).
4. **`Paused`:** Permainan dijeda (`Time.timeScale = 0`), kontrol gameplay dinonaktifkan, menampilkan panduan kontrol, tombol **LANJUT**, dan **MENU UTAMA**.
5. **`ShiftSummary` (Ringkasan Wave):** Struk ringkasan performa wave: jumlah mobil diparkir & tip Drop-Off, jumlah mobil diambil & tip Pick-Up, total pendapatan wave, bintang hilang, sisa bintang (`/5`), dan total saldo (`$`).
6. **`UpgradeShop` (Toko Upgrade):** Fase belanja antar-wave menggunakan saldo `$` untuk membeli 4 upgrade permanen (Lv 1–5) dan/atau memulihkan Bintang reputasi (`+1 Bintang`), lalu menekan **WAVE BERIKUTNYA**.
7. **`GameOver`:** Terpicu seketika saat Bintang reputasi mencapai `0` di tengah wave (`DIPECAT!`). Pemain dapat menekan **COBA LAGI** atau kembali ke **MENU UTAMA**.

### B. Siklus Layanan Setiap Pelanggan
```text
[IncomingLobby] ──(Masuk Slot Lobi)──► [WaitingDropOff] ──(Ambil Kunci [E])──► [DrivenToPark]
                                             │                                       │
                                      (Patience Habis)                      (Parkir di Slot [E])
                                             ▼                                       ▼
                                         [Leaving] ◄───────────────────────────── [Parked]
                                             ▲                                  (15–35 dtk)
                                             │                                       │
                                    (Handover [E])                                   ▼
                                      [DrivenToPickUp] ◄──(Ambil Mobil [E])── [RequestedPickUp]
                                             │
                                      (Patience Habis)
                                             ▼
                                     [AbandonedLocked] ──(Keluar / Auto-Tow 15 dtk)──► [Leaving]
```

1. **Kedatangan (`IncomingLobby` → `WaitingDropOff`):**
   * Mobil tamu muncul dari jalur utara hotel mengikuti kurva spline lobi (*Arc-Length Centripetal Catmull-Rom Spline*, `alpha = 0.5`) dan mengerem mulus ke antrean FIFO 3 slot (`DropOffSlot_0` terdepan, diikuti `Slot_1` dan `Slot_2`).
   * Jika ke-3 slot lobi penuh, maksimal 1 mobil tambahan menunggu di `OverflowWaitPoint`, memicu status **Lobby Overflow** (penalti kesabaran `1.5x` lebih cepat).
   * Saat mobil berhenti di slot lobi, tamu turun ke trotoar (`0.72 u` di samping mobil), lampu hazard berkedip, dan timer kesabaran **Drop-Off** mulai berjalan.
2. **Parkir (`DrivenToPark` → `Parked`):**
   * Pemain mendekati mobil/tamu (`radius = 0.95 u`) dan menekan `[E]` untuk mengambil kunci dan masuk ke kursi pengemudi.
   * Slot depan yang ditinggalkan mengizinkan antrean belakang maju setelah mobil keluar menjauh `> 1.05 u`.
   * Pemain menyetir ke salah satu **Parking Slot** (reguler atau **Bonus Slot**). Saat mobil berada dalam batas valid tanpa auto-snap paksa, slot menyala hijau; pemain menekan `[E]` untuk keluar dan mengunci parkir.
   * Pemain langsung mendapat **Drop-Off Tip**. Mobil tetap berada di posisi dan sudut kemiringan alami saat diparkir.
3. **Pengambilan (`Parked` → `RequestedPickUp` → `DrivenToPickUp` → `Leaving`):**
   * Setelah durasi parkir acak `15–35` detik, tamu berjalan menuju salah satu dari 4 titik tunggu di **Pick-Up Zone** (jika zona antre penuh, mobil menunggu giliran sebelum meminta jemput).
   * Indikator panah atap (*roof target arrow*) muncul di atas mobil yang diminta, dan tamu menampilkan bubble ikon mobil beserta ring kesabaran **Pick-Up**.
   * Pemain masuk kembali ke mobil tersebut (`[E]`), menyetir ke area serah-terima `PickUpZone`, lalu menekan `[E]` untuk menyerahkan mobil.
   * Pemain menerima **Pick-Up Tip** yang dipengaruhi jenis tamu, rating bintang saat ini, kondisi HP mobil, bonus upgrade, dan peluang Critical Tip. Mobil tamu keluar melalui jalur keluar selatan (*smart exit spline*).

---

## 3. Kontrol & Mekanik Pergerakan

### A. Kontrol Input (`GameInputReader`)
| Aksi | Tombol Utama | Tombol Alternatif | Fungsi Saat Jalan Kaki | Fungsi Saat Mengemudi |
| :--- | :--- | :--- | :--- | :--- |
| **Gerak / Setir** | `W A S D` | `Arrow Keys` | Gerak 8 arah | `W/S`: Gas & Mundur/Rem, `A/D`: Setir |
| **Sprint / Drift** | `Space` | `Left Shift` | Lari cepat (`1.55x`) | Handbrake & Drift |
| **Interaksi** | `E` | `Enter` | Ambil kunci / Masuk mobil | Parkir di slot / Serahkan di Pick-Up / Keluar |
| **Pause** | `Escape` | `P` | Jeda / Lanjutkan game | Jeda / Lanjutkan game |

### B. Pergerakan Jalan Kaki (`PlayerMovement` & `PlayerInteractor`)
* **Kecepatan Jalan Dasar:** `3.2 u/s`, Sprint multiplier `1.55x` (`4.96 u/s` di Lv 0), dipercepat oleh upgrade **Speed**.
* **Masuk & Keluar Kendaraan:**
  * Saat masuk mobil, collider solid pemain dinonaktifkan dan `Rigidbody2D.simulated = false` agar pemain tidak bertabrakan dari dalam mobil.
  * Saat keluar mobil (`kecepatan < 0.50 u/s`), sistem mencari posisi keluar yang aman (`FindSafeExitPosition`) memeriksa rintangan di kiri, kanan, belakang, dan depan mobil agar pemain tidak terjepit di tembok atau antar mobil.
* **Knockback:** Jika tertabrak mobil NPC di jalan utama, pemain terpental (`4.2 u/s`, durasi `0.35` detik) tanpa kehilangan HP.

### C. Fisika Mengemudi 2D Ackermann (`CarPhysics2D`)
* **Kemudi Realistis:** Mobil tidak dapat berputar di tempat; setir hanya aktif saat mobil melaju di atas `MinSteerSpeed` (`0.35 u/s` saat digas, `0.55 u/s` saat meluncur bebas).
* **Radius Putar & Understeer:**
  * Radius belok minimum dasar `0.85 u` (menyempit saat handbrake `0.80x` atau dengan upgrade **Handling**).
  * Di atas kecepatan `3.0 u/s`, mobil mengalami *high-speed understeer* progresif hingga faktor belok minimum `0.78x`.
* **Dekomposisi Kecepatan Lateral & Drift:** Kecepatan samping diredam setiap `FixedUpdate` sesuai `baseDriftFactor` atau `handbrakeDriftFactor`, ditambah penalti licin saat hujan (yang dapat dinetralkan oleh upgrade **Handling**). Jejak ban (*skid trails*) muncul otomatis saat drifting.
* **Massa Berat (`mass = 30`, `angularDamping = 8`):** Mobil terasa kokoh dan tidak terlempar saat tersenggol oleh pemain yang sedang berjalan kaki.

### D. Aturan Parkir (`ParkingSlot`)
* Tidak ada *auto-snap* paksa; mobil mempertahankan posisi dan sudut terakhirnya.
* **Syarat Parkir Sah (`CanParkHere`):**
  * Slot kosong (`!IsOccupied`).
  * Jarak pusat mobil ke pusat slot `<= 0.42 u`.
  * Selisih sudut mobil terhadap slot (menghadap depan atau mundur `180°`) `<= 45°`.
  * Kecepatan mobil `< 0.50 u/s`.

### E. Tipe Kendaraan (`CarDataSO`)
| Tipe Mobil | Ukuran Collider (World) | Max Speed (Maju / Mundur) | Akselerasi / Rem | Max Turn Rate | Base Drift / Handbrake Drift |
| :--- | :--- | :--- | :--- | :--- | :--- |
| **City Car** | `0.50 × 1.00 u` | `5.6 / 2.5 u/s` | `9.5 / 12.5` | `170°/dtk` | `0.18 / 0.93` |
| **Sport** | `0.52 × 1.10 u` | `6.8 / 2.8 u/s` | `11.5 / 13.5` | `195°/dtk` | `0.28 / 0.95` |
| **SUV / Van VIP** | `0.54 × 1.18 u` | `5.0 / 2.3 u/s` | `8.0 / 11.0` | `145°/dtk` | `0.16 / 0.91` |

---

## 4. Sistem Tamu, Kesabaran, Kerusakan & Lalu Lintas

### A. Jenis Tamu & Penalti Kesabaran (`GuestController`)
* **Tamu Normal vs. VIP:** Tamu VIP memiliki lencana VIP, warna mobil emas khas, dan memberi tip dasar `2x` lipat dibanding tamu Normal.
* **Timer Kesabaran:**
  * Dipercepat `1.5x` jika lobi sedang **Overflow** (`Drop-Off` saja).
  * Diperlambat oleh upgrade **Mood**.
* **Konsekuensi Waktu Habis (*Rage Quit*):**
  * Mengurangi **-1 Bintang** reputasi.
  * **Drop-Off Rage Quit:** Tamu meninggalkan lobi; mobil AI menyalip antrean melalui jalur paralel (`bypassLaneX = -5.85`) dan keluar dari map.
  * **Pick-Up Rage Quit (saat mobil masih di slot parkir):** Slot parkir langsung dibebaskan dan mobil AI keluar otomatis melalui lorong parkir menuju jalan utama.
  * **Pick-Up Rage Quit (saat mobil sedang disetir pemain):** Status berubah menjadi `AbandonedLocked`. Saat pemain keluar, mobil otomatis pergi meninggalkan map; jika tidak disentuh selama `15` detik, mobil diderek (*auto-tow*) dan slot dibebaskan.

### B. Kerusakan Mobil (`CarDamageHandler`)
* Setiap mobil memiliki **`100` HP** dan cooldown tabrakan **`0.5` detik** (kecepatan impak minimal `0.45 u/s`).
* **Damage Dasar per Tabrakan:** `25` HP (dikurangi oleh upgrade **Handling** hingga `60%` pada Lv 5, yaitu `10` HP per benturan).
* **Mobil Rusak Parah (`0` HP):** Mengurangi **-1 Bintang** reputasi (maksimal sekali per mobil) dan memicu efek partikel, camera shake, serta SFX tabrakan.

### C. Lalu Lintas NPC Jalan Utama (`NPCTrafficController`)
* **Aktif Sejak Wave 1:** Mobil NPC melintas dua arah (utara ↔ selatan) di `MainRoad` dan mengabaikan collider jembatan pejalan kaki (`PedestrianBridge`).
* **Pencegahan Tabrakan Spawn:** Spawn NPC dicek terlebih dahulu menggunakan `OverlapCircle` (`radius = 1.35 u`) terhadap layer `NPCCar` dan `PlayerCar`.
* **Sistem Kemarahan Adil:**
  * Jika ada kendaraan di depan (`rayDistance = 0.85 u`), NPC berhenti (`NPCState.Blocked`).
  * Jika yang menghalangi adalah **mobil tamu AI yang sedang autopilot** (sedang masuk lobi atau keluar map), NPC menunggu dengan sopan tanpa mengurangi Bintang pemain.
  * Jika yang menghalangi adalah **mobil yang disetir/ditinggalkan pemain**, NPC membunyikan klakson tiap `1.8` detik dan mengurangi **-1 Bintang** setelah terhalang `> 5.0` detik.
  * **Global Cooldown `3.5` detik:** Mencegah antrean beberapa mobil NPC di belakang satu kemacetan menyedot beberapa Bintang sekaligus.

---

## 5. Sistem Endless Wave & Kurva Kesulitan

Permainan menggunakan **sistem Wave berbasis kuota (Endless)** tanpa batas akhir (*Victory*):
* Setiap wave memunculkan **N tamu secara bertahap**.
* **Rush Hour** aktif otomatis saat sisa tamu yang belum muncul mencapai `<= 35%` dari kuota wave (mempercepat interval spawn `0.78x` dengan batas minimal `2.5` detik).
* Wave hanya dinyatakan selesai apabila **seluruh kuota tamu telah di-spawn DAN seluruh mobil aktif telah selesai dilayani atau keluar (`ActiveGuests == 0`)**.
* **Bintang reputasi (`5` Bintang maksimal) bersifat persisten antar-wave**—tidak di-reset gratis saat pindah wave.

### Tabel Progresi Wave
| Wave | Nama Wave | Kuota Tamu | Interval Spawn Tamu | Variasi Mobil | Peluang VIP | Kesabaran (Drop / Pick) | Traffic NPC (Interval & Speed) | Cuaca / Penalti Slip |
| :---: | :--- | :---: | :---: | :--- | :---: | :---: | :--- | :--- |
| **1** | Pagi Cerah | `5` | `9.0 – 12.0s` | CityCar | `0%` | `30s / 34s` | `10.0 – 13.0s` (`2.0–2.5 u/s`) | Cerah (`0`) |
| **2** | Siang Ramai | `7` | `7.5 – 10.5s` | City, Sport, SUV | `15%` | `27s / 31s` | `7.5 – 10.5s` (`2.2–2.8 u/s`) | Cerah (`0`) |
| **3** | Malam Hujan & VIP | `9` | `6.0 – 9.0s` | City, Sport, SUV | `25%` | `24s / 28s` | `5.5 – 8.5s` (`2.4–3.0 u/s`) | Hujan (`0.12`) |
| **4+** | *Endless Procedural* | `5 + 2×(W-1)` | `max(3.2, 9 - 0.65×(W-1))` (+`2.5s`) | City, Sport, SUV | `5% + 6%×(W-1)` (maks `50%`) | Turun `-1s/wave` (lantai `18s / 20s`) | Interval turun ke min `2.0–4.0s`, Speed naik ke maks `3.4–4.0 u/s` | Hujan tiap kelipatan wave `3` (`0.10 + 0.03×(W/3)`, maks `0.22`) |

---

## 6. Sistem Ekonomi (`$1 / $2`), Upgrade & Restorasi Bintang

### A. Formula Pendapatan (`TipCalculator`)
1. **Drop-Off Tip (Saat Berhasil Parkir):**
   $$\text{DropOffTip} = \text{Round}\!\left(\text{BaseDropOff} \times \text{SlotMult} \times (1 + \text{TipBonus})\right)$$
   * `BaseDropOff`: **`$1`** (Normal) / **`$2`** (VIP).
   * `SlotMult`: **`1.5x`** di Bonus Parking Slot (membuat Normal Bonus = `$2`, VIP Bonus = `$3`), atau `1.0x` di slot biasa.
2. **Pick-Up Tip (Saat Menyerahkan Mobil):**
   $$\text{PickUpTip} = \text{Round}\!\left(\text{Lerp}(\text{MinStar}, \text{MaxStar}, r) \times \frac{\text{CarHealth}}{100} \times (1 + \text{TipBonus}) \times \text{CritMult}\right)$$
   * `BasePickUp`: **`$2`** (Normal) / **`$4`** (VIP).
   * **Multiplier Rating Bintang (`1–5` Bintang):**
     * `5★`: `1.00x – 1.25x` (`$2–$3` Normal, `$4–$5` VIP sebelum upgrade).
     * `4★`: `0.90x – 1.10x`
     * `3★`: `0.80x – 0.95x`
     * `2★`: `0.65x – 0.80x`
     * `1★`: `0.50x – 0.65x`
   * `CritMult`: **`1.5x`** jika roll Critical Tip berhasil.

### B. Daftar Upgrade Permanen (Lv 1 – Lv 5)
| Upgrade | Nama | Efek Mekanik | Bonus Per Level (Lv 1 → Lv 5) | Harga Per Level (Lv 1 → Lv 5) | Total Max |
| :--- | :--- | :--- | :--- | :--- | :---: |
| **Speed** | *Sepatu & Turbo Valet* | Menambah kecepatan lari/sprint (`1 + bonus`) **dan** top speed/akselerasi mobil (`1 + 0.5×bonus`) | `+12% / +24% / +36% / +48% / +60%` (Mobil: `+6%..+30%`) | `$8 / $18 / $32 / $52 / $78` | `$188` |
| **Handling** | *SIM & Ban Balap* | Memperkecil radius belok, meningkatkan grip & ketahanan slip hujan (`-0.35×bonus`), dan mengurangi damage tabrakan | `12% / 24% / 36% / 48% / 60%` | `$10 / $20 / $35 / $55 / $80` | `$200` |
| **Mood** | *Senyum Ramah* | Memperlambat laju penurunan timer kesabaran tamu (`1 - bonus`) | `10% / 20% / 30% / 40% / 50%` | `$10 / $22 / $38 / $60 / $88` | `$218` |
| **Tip** | *Pesona Valet* | Bonus tip pasti (`1 + bonus`) di **Drop-Off & Pick-Up** + peluang **Crit `1.5x`** (`5%` per level) di Pick-Up | `+25% / +50% / +75% / +100% / +130%` (+Crit `5%..25%`) | `$10 / $22 / $40 / $65 / $95` | `$232` |

### C. Restorasi Bintang di Toko (`Star Repair`)
* Pemain dapat membeli **`+1 Bintang`** di Upgrade Shop selama `Stars < 5`.
* **Harga Awal:** **`$12`**, bertambah **`+$6`** setiap kali dibeli dalam satu run (`$12 → $18 → $24 → $30 → ...`).

---

## 7. Antarmuka (UI), Kamera, Audio & Feedback Visual

* **HUD Gameplay (`HUDController`):**
  * Menampilkan **5 Ikon Bintang** reputasi, **Saldo `$`** (dengan animasi punch saat berubah), **Nama Wave** (`Wave X: ...`), **Progres Tamu** (`Tamu: resolved/total`), **Ikon Cuaca** (Cerah / Hujan), badge **Rush Hour** & **Lobby Overflow**, tombol **Pause**, dan **Interact Prompt** kontekstual (`[E] Ambil Kunci`, `[E] Parkir Mobil`, `[E] Serahkan Mobil`, `[E] Keluar`).
* **Indikator Dunia & Layar:**
  * `WorldSpaceBubbleUI`: Bubble di atas kepala tamu dengan ring countdown warna hijau → kuning → merah, ikon Kunci/Mobil berwarna mobil terkait, badge VIP, dan peringatan Overflow.
  * `OffscreenIndicatorUI`: Panah penunjuk di tepi layar menuju mobil yang menunggu Drop-Off (kuning) atau Requested Pick-Up (warna mobil) di luar kamera.
  * `FloatingTextSpawner`: Teks melayang untuk `+$X`, `+$X BONUS!`, `CRIT! +$X`, dan `-1 Bintang!`.
* **Kamera (`CameraFollowController`):**
  * Menggunakan `CinemachineCamera` + `CinemachinePositionComposer` + `CinemachineConfiner2D` (dibatasi `CameraBounds2D`) + `CinemachineImpulseSource` untuk efek getar tabrakan.
  * Mengikuti pemain saat jalan kaki (`onFootOrthoSize`) dan berpindah halus ke mobil saat mengemudi (`drivingOrthoSize = 3.4f`).
* **Visual & Audio (`CarVisuals`, `RainOverlayController`, `AudioManager`):**
  * Lampu depan aktif saat mobil melaju, lampu hazard berkedip saat menunggu Drop-Off atau menyala saat mengerem, efek partikel tabrakan, dan overlay + partikel hujan saat wave hujan.
  * `AudioManager` mendukung klip kustom maupun synthesizer prosedural fallback untuk seluruh SFX kunci (`KeyPickup`, `ParkClink`, `TipKaching`, `UpgradeBuy`, `CarDoor`, `Crash`, `NPCHonk`, `StarLost`, `RushHourBell`, `ShiftEndBell`, `GameOver`, `Victory`) dan pergantian BGM.

---

## 8. Layer Fisika 2D & Matriks Tabrakan (`Physics2D`)

| Layer | Nama | Bertabrakan Dengan | Mengabaikan |
| :---: | :--- | :--- | :--- |
| `6` | `Player` | `PlayerCar`, `NPCCar`, `WallPillar`, `TriggerZone`, `Guest` | `PedestrianBridge` |
| `7` | `PlayerCar` | `Player`, `PlayerCar`, `NPCCar`, `WallPillar`, `PedestrianBridge`, `Guest` | — |
| `8` | `NPCCar` | `Player`, `PlayerCar`, `NPCCar`, `WallPillar`, `Guest` | `PedestrianBridge` |
| `9` | `WallPillar` | `Player`, `PlayerCar`, `NPCCar` | — |
| `10` | `PedestrianBridge` | `PlayerCar` | `Player`, `NPCCar` |
| `11` | `TriggerZone` | `Player`, `PlayerCar` (sensor zona parkir/Pick-Up) | — |
| `12` | `Guest` | `Player`, `PlayerCar`, `NPCCar` | — |
