# Valet Ngebut — Progress, Architecture & Design Handoff

Dokumen ini merangkum arsitektur kode, desain sistem, struktur scene `MainGame.unity`, progres implementasi, dan status pengujian terakhir untuk melanjutkan pengembangan **Valet Ngebut** di percakapan berikutnya.

---

## 1. Environment & Tech Stack
- **Engine:** Unity `6000.3.6f1` (URP 2D, 100 PPU)
- **Packages:** `Unity.Cinemachine` (`3.1.8`), `Unity.InputSystem`, TextMeshPro (`TMP`), NUnit (`EditMode` & `PlayMode` Test Runner)
- **Scene Utama:** `Assets/Scenes/MainGame.unity`
- **Setup Script:** `AgentScripts/SetupProjectSettings.cs` (`TagManager` layers & `Physics2D` collision matrix)
- **Legacy Prototype Builder:** `AgentScripts/BuildValetArena.cs`
  > **PENTING:** `MainGame.unity` saat ini sudah memiliki **artwork custom** (`MapBackground`, prefab mobil/tamu/player bertema, `WaypointPathEditor`, `ColliderGroupGizmos`, serta kurva `LobbyEntryPath`/`LobbyExitPath` yang di-edit manual di scene). **Jangan menimpa `MainGame.unity` dengan `BuildValetArena.BuildAll()`**; lakukan perubahan scene langsung pada `MainGame.unity` atau lewat script editor non-destruktif.

---

## 2. Arsitektur & Pembagian Script (OOP & Pemisahan Tanggung Jawab)

Aturan ketergantungan utama: **`ValetNgebut.World` tidak boleh mereferensikan `ValetNgebut.Entities`** (komunikasi antrian menggunakan `object` / `Transform` dan event `Action` yang dijembatani `ShiftSpawnerBridge`).

### A. Data (`Assets/Scripts/Data/`)
- `Enums.cs`: `GameState` (`MainMenu`, `ShiftIntro`, `ShiftActive`, `Paused`, `ShiftSummary`, `UpgradeShop`, `GameOver`, `Victory`), `CarState` (`IncomingLobby`, `WaitingDropOff`, `DrivenToPark`, `Parked`, `RequestedPickUp`, `DrivenToPickUp`, `Leaving`, `AbandonedLocked`), `CarType` (`CityCar`, `Sport`, `SUV`), `NPCState` (`Cruising`, `Blocked`), `UpgradeType` (`Speed`, `Handling`, `Mood`, `Tip`), `GuestType` (`Normal`, `VIP`), `GuestMode` (`DropOff`, `PickUp`).
- `CarDataSO.cs`: Dimensi visual/collider serta parameter pengendalian (`maxForwardSpeed`, `maxReverseSpeed`, `acceleration`, `brakeDeceleration`, `turnSpeedDeg`, `baseDriftFactor`, `handbrakeDriftFactor`).
- `ShiftConfigSO.cs`: Konfigurasi per shift (durasi, interval spawn tamu & NPC, variasi mobil, peluang VIP, `rainFrictionPenalty`, durasi sabar `dropOffPatienceSec` & `pickUpPatienceSec`).
- `EconomyConfigSO.cs`, `UpgradeDataSO.cs`, `PlayerProgressData.cs`, `TipCalculator.cs`: Aturan ekonomi, bintang reputasi, upgrade, dan formula tip Drop-Off / Pick-Up / damage.

### B. Core & Input (`Assets/Scripts/Core/`, `Assets/Scripts/Input/`)
- `GameEvents.cs`: Static event bus terpusat (`OnGameStateChanged`, `OnShiftStarted`, `OnShiftTimerUpdated`, `OnRushHourStarted`, `OnMoneyChanged`, `OnStarsChanged`, `OnCarParked`, `OnCarPickedUp`, `OnCarDamaged`, `OnGuestRageQuit`, `OnNPCAngry`, `OnLobbyOverflowChanged`, `OnFloatingTextRequested`, `OnCameraTargetChanged`, `OnCameraShakeRequested`, `OnAudioSfxRequested`) + `[RuntimeInitializeOnLoadMethod]` `ClearAll()`.
- `GameInputReader.cs`: Wrapper Input System (`MoveInput`, `IsSprintHeld`, `OnInteractPressed`, `OnPausePressed`, `SetGameplayEnabled`, serta `SetSyntheticMove` untuk test).
- `GameManager.cs`: Mengelola state game, alur antar-shift (`BeginShiftIntro`, `ShiftSummary`, `UpgradeShop`, `GameOver`, `Victory`), `Time.timeScale`, dan `GameInputReader`.
- `ShiftManager.cs`: Timer shift berjalan, Rush Hour trigger, penjadwalan spawn mobil tamu & NPC traffic.
- `EconomyManager.cs`: Saldo `$`, bintang reputasi, level upgrade (`Speed`, `Handling`, `Mood`, `Tip`).
- `CameraFollowController.cs`: Kontrol `CinemachineCamera`, `CinemachinePositionComposer`, `CinemachineConfiner2D`, dan `CinemachineImpulseSource` (`onFootOrthoSize = 3.4f`, `drivingOrthoSize = 3.4f`, tanpa `Lookahead` agar perpindahan target Player ↔ Mobil halus tanpa getaran).
- `AudioManager.cs`, `RainOverlayController.cs`: Audio SFX hook & overlay hujan.

### C. Entities (`Assets/Scripts/Entities/`)
- **Player (`Player/`):**
  - `PlayerMovement.cs`: Jalan kaki & sprint WASD, knockback sementara, multiplier dari upgrade `Speed`.
  - `PlayerInteractor.cs`: Deteksi `IInteractable` dalam `interactRadius`, masuk/keluar kendaraan (`EnterVehicle` menonaktifkan `Collider2D` solid dan `_rb.simulated = false` agar tidak menabrak mobil dari dalam), serta `ForceResetToSpawn()` saat ganti shift.
  - `PlayerVisuals.cs`: Animasi & visibilitas visual saat jalan kaki vs mengemudi.
- **Car (`Car/`):**
  - `CarStateMachine.cs`: State lifecycle mobil, timer durasi parkir, reservasi antrian `PickUpZone`, serta auto-tow jika `AbandonedLocked` tidak disentuh.
  - `CarPhysics2D.cs`: Fisika berkendara Ackermann (`MinSteerSpeed = 0.35f`, `MinTurningRadius = 0.85f`, `HighSpeedUndersteerStart = 3.0f`, `HighSpeedMinTurnFactor = 0.78f`), tidak bisa berputar di tempat, dekomposisi kecepatan lateral (drift hanya saat handbrake / slip keras), `rb.mass = 30f` & `angularDamping = 8f` agar tidak terlempar (*fling*) oleh Player.
  - `CarAutopilot.cs`: AI mobil berbasis **Arc-Length Centripetal Catmull-Rom Spline (`alpha = 0.5`)**:
    - `FollowPath` / `FollowControlPoints` (dengan opsi `brakeOnArrival` untuk mengerem mulus `0.90 u` sebelum slot lobi).
    - `FollowExitWithOvertake`: Tamu Drop-Off yang *rage-quit* menyalip melalui jalur paralel (`bypassLaneX = -5.85f`) tanpa menabrak mobil di depannya.
    - `FollowExitSmart`: Mobil yang diserahkan di `PickUpZone` memutar mulus jika menghadap arah berlawanan sebelum keluar ke jalan selatan.
    - `FollowParkingLotExit`: Mobil `PickUp` yang *rage-quit* saat masih di slot parkir langsung keluar via lorong atas/bawah ke `MainRoad` selatan.
    - Sensor `BoxCastAll` mengikuti tangen kurva di depan (`HasObstacleAhead`) + anti-deadlock (`exitUnblockTimeoutSec = 1.4f`).
  - `CarInteraction.cs`: Interaksi ambil kunci, masuk/keluar mobil, parkir **tanpa auto-snap** (mempertahankan posisi & kemiringan alami mobil di dalam `ParkingSlot.CanParkHere`), handover di `PickUpZone`, serta pelepasan otomatis jika keluar dari mobil `AbandonedLocked`.
  - `CarDamageHandler.cs`: HP mobil (`100`), damage tabrakan dengan cooldown immunity (`2.5s` pada prefab `CityCar`, `SportCar`, `SUVCar`, plus `GrantCollisionImmunity(1.0s)` saat baru masuk mobil & `IsCollisionImmune` blink feedback di `CarVisuals.cs`), camera shake & SFX.
  - `CarVisuals.cs`: Warna mobil, hazard lights, headlights, roof target indicator, skid trails.
- **Guest (`Guest/`):**
  - `GuestController.cs`: Mengelola timer kesabaran `DropOff` & `PickUp`, animasi menunggu di trotoar (`dropOffSidewalkOffset = 0.72f` di sebelah kiri mobil pada posisi karpet lobi), `guestCollider` (`CircleCollider2D` `Layer 12: Guest`) yang aktif saat menunggu, `NudgeOverlappingPlayerClear()` agar tidak menjebak Player saat spawn, serta logika *rage-quit* Drop-Off dan Pick-Up.
- **Traffic (`Traffic/`):**
  - `ShiftSpawnerBridge.cs`: Menerima event spawn dari `ShiftManager`, memilih titik `LobbyEntryPath` / slot FIFO (`BuildLobbySplinePoints`), meneruskan promosi antrian (`OnCarPromotedInQueue`), mengelola antrian overflow, membersihkan entitas saat reset/ganti shift, dan memanggil `PlayerInteractor.ForceResetToSpawn()` + `PickUpZone.ResetQueue()`.
  - `NPCTrafficController.cs`: Lalu lintas utara/selatan di `MainRoad`.

### D. World & Editor (`Assets/Scripts/World/`, `Assets/Scripts/Editor/`)
- `LobbyZone.cs`: Antrian FIFO terurut (`Slot[0] -> Slot[1] -> Slot[2]`), menahan promosi barisan belakang hingga mobil yang keluar bergerak menjauh `DepartClearDistance = 1.05f`, dan memancarkan `OnCarPromotedInQueue`.
- `PickUpZone.cs`: Zona serah-terima mobil dan 4 titik tunggu tamu Pick-Up + `ResetQueue()`.
- `ParkingSlot.cs`: Highlight slot & `CanParkHere` (`maxDistance = 0.42f`, `maxAngleDeg = 45f`, `maxSpeed = 0.50f`) tanpa auto-snap paksa; `EvaluateSnapCriteria` tetap dipertahankan untuk unit test EditMode.
- `WaypointPath.cs`, `ArenaBounds.cs`, `ColliderGroupGizmos.cs`, `WaypointPathEditor.cs`: Jalur spline & tool visualisasi Gizmos di Scene View.

### E. UI (`Assets/Scripts/UI/`) & UI Asset Kit (`Assets/2D/UI/`)
- `HUDController.cs`: TopBar Wave/Reputasi/Saldo/Cuaca (`Tamu: X/Y` single-line `NoWrap`, tombol Pause HUD, animasi punch `$` & timer urgent), `RushHourBadge`, `LobbyOverflowBadge`, dan `InteractPrompt` (otomatis memangkas prefiks `[E] ` karena keycap `[E]` sudah tampil di sampingnya).
- `ActiveCarHUD.cs`: Widget pojok kanan bawah saat mengemudi (tipe mobil, badge `VIP`, misi aktif, serta bar HP `CarDamageHandler` real-time).
- `UIInteractiveButton.cs` & `UIPanelAnimator.cs`: Animasi *hover* (scale `1.07x`, lift `+3.5px`, highlight hangat) & *click* (squash + spring rebound) berbasis `Time.unscaledDeltaTime` (visual-only saat hover, tetap mulus saat `Paused`), serta transisi `PopInOnEnable` modal dan `ContinuousPulse` badge.
- `ShiftSummaryUI.cs`, `UpgradeShopUI.cs`, `UpgradeCardUI.cs`, `PauseAndOutcomeUI.cs`: Nota Wave berbingkai krem & `UI_Tile_CreamLinen`, 4 kartu upgrade **5-level** (`PipTrack_0..4` + ikon `UpgradeDataSO` + pulsing `UpgradableBadge` `UI_Icon_Upgradable` saat affordable), satu **Star Repair Bar** terpadu (`StarRepairBar` tanpa duplikasi `StarRepairStatusPill` kecil), serta modal `MainMenu`, `ShiftIntro`, `Pause`, `GameOver`, `Victory`.
- **Tipografi TMP Kustom (`Assets/UI/Fonts/`):** 3 Static `TMP_FontAsset` (80pt sampling, 8px padding, `1024×1024` SDFAA, `Scale = 1.0`, fallback `LiberationSans SDF`): `Limelight-Regular SDF` (headline *Art-Deco*), `PlusJakartaSans-Bold SDF` (tombol, deskripsi, label), dan `SpaceGrotesk-Bold SDF` (angka saldo, counter `Tamu: X/Y`, harga, level, keycaps, floating text).
- `WorldSpaceBubbleUI.cs`, `OffscreenIndicatorUI.cs`, `FloatingTextSpawner.cs`, `FloatingTextItem.cs`: Bubble speech frame tamu dengan radial ring, ikon kunci/mobil (tint `CarColor`), mahkota VIP, warning `!`, pin offscreen, dan pop-in floating text.
- **Editor Utility (`Assets/Scripts/Editor/ValetUISetupUtility.cs`):** Setup non-destruktif (`ValetNgebut/Apply Grand Hotel UI Overhaul`) untuk `MainCanvas`, prefab (`Guest.prefab`, `FloatingText.prefab`), ikon `Upgrade_*.asset`, dan importer sprite UI:
  - `Assets/2D/UI/Tiled/*` (`UI_Tile_CarpetPattern`, `UI_Tile_NavyPinstripe`, `UI_Tile_CreamLinen`): `TextureWrapMode.Repeat`, `SpriteMeshType.FullRect`, `spriteBorder = Vector4.zero`.
  - `Assets/2D/UI/Frames/*`: `SpriteMeshType.FullRect` dengan `spriteBorder` terkalibrasi (termasuk `UI_Pill_Badge`, `UI_Tag_Small`, `UI_Keycap_Plate`, dan `UI_Box_CompactSlate`); setiap `Image.Type.Sliced` di `MainCanvas` dijaga agar `rect.width >= border.L + border.R` dan `rect.height >= border.B + border.T` sehingga sudut tidak terjepit.

---

## 3. Physics2D Layers & Matriks Tabrakan (`SetupProjectSettings.cs`)
- Layer `6`: `Player` — bertabrakan dengan `PlayerCar`, `NPCCar`, `WallPillar`, `TriggerZone`, `Guest` (mengabaikan `PedestrianBridge`).
- Layer `7`: `PlayerCar` — bertabrakan dengan `Player`, `PlayerCar`, `NPCCar`, `WallPillar`, `PedestrianBridge`, `Guest`.
- Layer `8`: `NPCCar` — bertabrakan dengan `Player`, `PlayerCar`, `NPCCar`, `WallPillar`, `Guest` (mengabaikan `PedestrianBridge` agar bisa melintas lurus utara-selatan).
- Layer `9`: `WallPillar`
- Layer `10`: `PedestrianBridge`
- Layer `11`: `TriggerZone`
- Layer `12`: `Guest` — bertabrakan dengan `Player`, `PlayerCar`, `NPCCar`.

---

## 4. Layout `MainGame.unity` Saat Ini
- `MapBackground`: `pos=(0, 0, 0)`, `scale=(1.2, 1.2, 1)`, bounds `Center (0, 0)`, Extents `(9.60, 5.48)`.
- `LobbyZone/LobbyEntryPath`: `WP_0 (-0.370, 6.200)` → `WP_1 (-0.370, 4.350)` → `WP_2 (-0.750, 3.550)` → `WP_3 (-1.800, 3.327)` → `WP_4 (-3.200, 3.314)` → `WP_5 (-4.475, 3.128)` → `WP_6 (-5.471, 2.572)` → `WP_7 (-6.064, 1.947)` → `WP_8 (-6.492, 1.319)` → `WP_9 (-6.785, 0.413)` → `WP_10 (-6.835, -0.250)`.
- `LobbyZone/DropOffSlot_0`: `(-6.835, -0.250)`, `rotZ = 180°` (di tengah area kanopi hotel).
- `LobbyZone/DropOffSlot_1`: `(-6.500, 1.250)`, `rotZ = 158°` (antri di belakang Slot 0).
- `LobbyZone/DropOffSlot_2`: `(-5.500, 2.520)`, `rotZ = 132°` (antri di belakang Slot 1).
- `LobbyZone/OverflowWaitPoint`: `(-3.300, 3.300)`.
- `PickUpZone`: `(-3.150, 3.050)`.

---

## 5. Progress Selesai & Status Verifikasi Terakhir
Semua perbaikan mekanik, collider, AI, dan transisi shift berikut telah diimplementasikan dan terverifikasi:
1. Input callback `MissingReferenceException` pada `PlayerInteractor` & `GameInputReader` sudah di-guard & di-unsubscribe.
2. Fisika mobil Ackermann realistis tanpa muter di tempat, lincah di tikungan, berat `mass = 30` sehingga tidak terlempar saat disenggol Player.
3. Kamera `CinemachineBrain` `LateUpdate` + penonaktifan `Lookahead` & `Player` solid collider saat naik mobil (menghilangkan getaran masuk mobil).
4. Parkir tidak melakukan auto-snap paksa — mobil tetap berada pada posisi dan sudut miring alami.
5. Spawn mobil tamu dimulai dari luar map utara (`(-0.370, 6.200)`), mengikuti kurva spline lobi, mengerem mulus ke posisi tengah `DropOffSlot_0 (-6.835, -0.250)`, dan antrian FIFO maju terurut setelah mobil depan menjauh `> 1.05 u`.
6. Tamu memiliki `CircleCollider2D` aktif saat menunggu dan menggeser Player bila overlap saat spawn agar Player tidak terjebak.
7. Mobil Pick-Up yang ditinggal *rage-quit* langsung melepas slot parkir dan keluar arena melalui `FollowParkingLotExit()` (tidak lagi nyangkut), dan pergantian ke Shift 2 mengembalikan Player ke spawn serta me-retarget kamera.
8. **Overhaul UI Grand Hotel Art-Deco & Perbaikan 9-Slice/Tiled:** Seluruh `MainCanvas`, `Guest.prefab` bubble, dan `FloatingText.prefab` menggunakan aset `Assets/2D/UI/` (3 pola *seamless tiled* terverifikasi `2×2`, bingkai & tombol 9-slice, ikon kustom termasuk 4 ikon `Upgrade_*.asset`, teks 100% **TextMeshPro**, animasi hover/click unscaled-time, HUD `Tamu: X/Y` `NoWrap` + `UI_Icon_GuestWave`, 5 pip level upgrade, dan Star Repair Bar di `UpgradeShopPanel`). Seluruh bug 9-slice (`UI_Keycap_Plate`, `UI_Pill_Badge`, `UI_Box_CompactSlate`) sudah diperbaiki dan dijaga oleh `UIAssetAndSetupTests`.

**Hasil Test Terakhir:**
- **EditMode Tests:** `19 / 19 Passed` (`AutoSnapCriteriaTests`, `EconomyProgressionTests`, `TipCalculatorTests`, `UIAssetAndSetupTests`, `AudioSetupTests`).
- **PlayMode Tests:** `32 / 32 Passed` (`CarPhysicsAndCollisionTests`, `CoreLoopAndTrafficTests`, `PlayerMovementTests`, `ShiftProgressionTests`, `AudioSystemTests`).
- **Unity Console:** `0` errors, `0` warnings.

---

## 6. Saran Fokus untuk Percakapan Berikutnya
- Playtest menyeluruh alur Shift 1 → Shift 2 → Shift 3 dengan artwork custom terbaru (cek apakah posisi `DropOffSlot_0..2`, `PickUpZone`, `ParkingSlots`, dan `Colliders` di `MainGame.unity` sudah pas secara visual untuk ketiga ukuran mobil: `CityCar`, `SportCar`, `SUVCar`).
- Penambahan klip audio SFX & BGM nyata ke `AudioManager` (saat ini masih menggunakan hook `GameEvents.RaiseAudioSfx`).
- Polishing animasi karakter valet & tamu (`Animator` transitions, arah hadap, partikel tabrakan/ban, serta UI Shop & Shift Summary).
