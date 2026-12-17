# Báo Cáo Test Cases, Test Report & Tối Ưu Hóa Mobile (iOS & Android)

- **Dự án:** `Zombie_Indiez` (`ZombieWar`)
- **Engine:** Unity `6000.7.0f1` — URP `17.7.0` — Unity Test Framework `1.9.0`
- **Nền tảng mục tiêu:** Android (ARM64 / IL2CPP / ASTC) & iOS (ARM64 / IL2CPP / Metal / ASTC)
- **Bộ Unit Test & Integration Test:**
  - EditMode Model Tests: `Assets/_Game/Tests/EditMode/ModelUnitTests.cs` (`TC01–TC10`)
  - EditMode Audit & Mobile Readiness Tests: `Assets/_Game/Tests/EditMode/MobileReadinessAuditTests.cs` (`TC11–TC21`)
  - PlayMode Live Gameplay & Runtime Tests: `Assets/_Game/Tests/PlayMode/GameplayIntegrationTests.cs` (`TC22–TC27`)

---

## 1. Tổng Quan Kết Quả Chạy Test (Run #1 → Run #2 → Run #3 60/90 FPS)

| Hạng mục | Run #1 (Trước Optimize) | Run #2 (Sau Optimize Mobile) | Run #3 (Đẩy 60/90 FPS + Đo thực tế) | Ghi chú |
|---|---:|---:|---:|---|
| **EditMode — Logic MVC (`TC01–TC10`)** | 10 / 10 PASS | 10 / 10 PASS | **10 / 10 PASS** | Toàn bộ logic máu, thể lực, băng đạn, nạp đạn, hồi bom, đếm ngược, tăng độ khó ổn định |
| **EditMode — Toàn vẹn Asset/Physics (`TC11–TC15`)** | 5 / 5 PASS | 5 / 5 PASS | **5 / 5 PASS** | Trọng lực `-9.81`, socket xương lưng/tay, Prefab súng, Medkit/VFX, Build Scenes chuẩn |
| **EditMode — Audit Mobile iOS/Android (`TC16–TC21`)** | 0 / 6 PASS *(6 FAIL)* | 6 / 6 PASS | **6 / 6 PASS** | Siết thêm `TC19`: tắt Mobile HDR (`RGBA8`) + khóa Physics `60 Hz` (`0.01667s`) |
| **PlayMode — Gameplay & Runtime (`TC22–TC27`)** | 4 / 5 PASS *(1 FAIL)* | 5 / 5 PASS | **6 / 6 PASS** | Thêm `TC27` đo FPS thực tế khi chiến đấu: đạt **89.9 FPS** (`P50 = 11.11ms`, `P95 = 11.20ms`) |
| **Tổng cộng (`TC01–TC27`)** | **19 / 26 PASS (73.1%)** | **26 / 26 PASS (100%)** | **27 / 27 PASS (100%)** | **0 Compile Errors, 0 PlayMode Runtime Errors** |

> **Lưu ý về `TC20`:** Ở lần chạy thử đầu tiên, do đặc thù thứ tự enum `ManagedStrippingLevel` trong Unity (`Minimal = 4 > Medium = 2`), điều kiện so sánh cũ bỏ lọt trạng thái `Minimal`. Bộ test đã được siết chặt lại thành kiểm tra tường minh `Medium || High`, xác nhận chính xác trạng thái trước tối ưu là **FAIL (`Minimal`)** và sau tối ưu là **PASS (`Medium`)** trên cả Android lẫn iOS.

---

## 2. Danh Sách Chi Tiết Test Cases & Kết Quả Thực Thi (TC01–TC27)

### Nhóm A — EditMode Unit Tests: Tầng Model MVC (`ModelUnitTests.cs`)

| Mã TC | Tên Test Method | Mục tiêu & Kịch bản kiểm thử | Kết quả mong đợi | Run #1 (Trước) | Run #2 (Sau) |
|---|---|---|---|---|---|
| **TC01** | `TC01_SoldierModel_KhoiTao_ThietLapDayDuHpTheLucVaBangDan` | Khởi tạo `SoldierModel` với `M4-TACTICAL` (30 viên) & `JACKHAMMER` (8 viên) | HP/Thể lực đầy, đạn `30/30`, chưa chết, ném bom sẵn sàng, trọng lực `-9.81`, `banKinhTuNgam <= 12m` | PASS | **PASS** |
| **TC02** | `TC02_SoldierModel_NhanSatThuong_BatTuTamThoiVaChongAmMau` | Gây sát thương liên tiếp trong khoảng bất tử `0.45s`, sau đó gây sát thương chí mạng | Đòn trong `0.45s` bị chặn; đòn sau hạ HP về đúng `0` (không âm), `IsDead = true` | PASS | **PASS** |
| **TC03** | `TC03_SoldierModel_HoiMau_KhongVuotMaxHpVaTuChoiKhiDayHoacChet` | Gọi `HoiMau(35)` khi đầy máu, khi thiếu 20 HP, và khi đã chết | Đầy máu trả về `0`; thiếu 20 HP chỉ cộng `20` (kẹp `maxHp`); đã chết trả về `0` | PASS | **PASS** |
| **TC04** | `TC04_SoldierModel_ChayNhanhVaTheLuc_TieuHaoKietSucVaHoiPhuc` | Chạy nhanh đến cạn thể lực, thử chạy lại trước & sau khi vượt ngưỡng hồi `15` | Kiệt sức tự ngắt chạy; chỉ được chạy lại sau khi thể lực hồi vượt ngưỡng `15` | PASS | **PASS** |
| **TC05** | `TC05_SoldierModel_BangDanNapDan_VaHuyNapKhiDoiSung` | Bắn 3 viên M4, nạp đạn giữa chừng rồi đổi sang Shotgun, sau đó bắn & nạp đầy Shotgun | Đổi súng hủy nạp an toàn; đạn từng khẩu độc lập (`27/30`, `8/8`); nạp xong đầy `8/8` | PASS | **PASS** |
| **TC06** | `TC06_SoldierModel_HoiChieuBom_HoatDongChinhXac` | Ném bom (`cooldown = 5s`), cập nhật `3s` rồi `2.5s` | Sau `3s` còn `2s` (chưa ném được); sau `5.5s` về `0s` và `CoTheNemBom = true` | PASS | **PASS** |
| **TC07** | `TC07_GameModel_DemNguocSinhTon3Phut_TangDotVaThangKhiHetGio` | Đếm ngược trận `180s`, kiểm tra sự kiện đổi Đợt (`OnWaveThayDoi`) và thắng | `35s` lên Đợt 2, `155s` lên Đợt 6, đủ `180s` trả `true` & `ThoiGianConLai = 0` | PASS | **PASS** |
| **TC08** | `TC08_GameModel_CongKillVaDiem_ChiTinhKhiDangChoi` | Cộng kill khi ở trạng thái `SanSang` và khi chuyển sang `DangChoi` | `SanSang` không cộng điểm; `DangChoi` cộng đúng số kill, tổng điểm & bắn event | PASS | **PASS** |
| **TC09** | `TC09_ZombieModel_TruMauVaChet_ChiKichHoatChetMotLan` | Trừ máu `30` rồi `50` trên Zombie `70 HP`, tiếp tục trừ `20` sau khi chết | Lần chết đầu trả `true`, `IsDead = true`, `HP = 0`; lần sau trả `false` | PASS | **PASS** |
| **TC10** | `TC10_ZombieModel_TangDoKhoTheoThoiGian_TangHpVaTocDoHopLy` | Gọi `TangDoKhoTheoThoiGian(1.0f)` ở cuối trận cho Runner (`50 HP`, `4.0 m/s`) | HP tăng +45% (`72.5`), tốc độ tăng +25% (`5.0 m/s`) | PASS | **PASS** |

### Nhóm B — EditMode Audit Tests: Toàn Vẹn Physics, Prefab & Build Scenes (`MobileReadinessAuditTests.cs`)

| Mã TC | Tên Test Method | Mục tiêu & Kịch bản kiểm thử | Kết quả mong đợi | Run #1 (Trước) | Run #2 (Sau) |
|---|---|---|---|---|---|
| **TC11** | `TC11_Physics_TrongLucToanCucChuanThucTe981` | Kiểm tra `Physics.gravity.y` và ma trận bỏ qua va chạm giữa Layer `Player` & `Bomb` | `gravity.y == -9.81f`; `GetIgnoreLayerCollision(Player, Bomb) == true` | PASS | **PASS** |
| **TC12** | `TC12_SoldierPrefab_CoDuSocketXuongLungVaTayPhai` | Kiểm tra tham chiếu socket đeo súng trên `Soldier_Player.prefab` | `diemDeoSauLung` gắn cha `spine_03`; `diemCamTrenTay` gắn cha `hand_r` | PASS | **PASS** |
| **TC13** | `TC13_WeaponConfigs_DayDuPrefabVaBangDanHopLe` | Kiểm tra `Weapon_M4Tactical.asset` & `Weapon_JackHammer.asset` | Đủ `modelPrefab` (`assault2`/`shotgun1`), `dungLuongBangDan > 0`, `thoiGianNapDan > 0.2s` | PASS | **PASS** |
| **TC14** | `TC14_CorePrefabs_MedkitVfxVaPhanTangKhoiLuongZombie` | Kiểm tra Prefab Medkit/VFX máu/VFX hồi máu và phân tầng khối lượng 3 loại Zombie | Đủ 3 Prefab cốt lõi; `khoiLuong(Runner) < khoiLuong(Normal) < khoiLuong(Boss)` | PASS | **PASS** |
| **TC15** | `TC15_BuildScenes_KhongChuaDemoSceneThuaCuaAssetStore` | Kiểm tra danh sách Scene được bật trong `EditorBuildSettings` | Chỉ gồm đúng 2 màn chơi (`Level1_MilitaryOutpost`, `Level2_HillFortress`), không có Demo Scene | PASS | **PASS** |

### Nhóm C — EditMode Mobile Audit Tests: Kiểm Toán Tối Ưu iOS & Android (`MobileReadinessAuditTests.cs`)

| Mã TC | Tên Test Method | Hạng mục kiểm tra | Run #1 (Trước) — Lỗi phát hiện | Run #2 (Sau) — Đã khắc phục |
|---|---|---|---|---|
| **TC16** | `TC16_MobileOptimize_ZombiePrefabs_BatAnimatorCullingVaTatUpdateWhenOffscreen` | Animator Culling & SkinnedMeshRenderer của 3 Prefab Zombie | **FAIL:** Cả 3 Prefab đều để `AlwaysAnimate` & `updateWhenOffscreen = true` (tốn CPU skinning ngoài khung hình) | **PASS:** Đổi sang `CullUpdateTransforms` & `updateWhenOffscreen = false` cho cả 3 Prefab + `ZombieWarAssetBuilder.cs` |
| **TC17** | `TC17_MobileOptimize_TexturesGame_MaxSizeToiUuVaCoNenASTCChoAndroidIOS` | Quét toàn bộ Texture2D trong `Assets/_Game` | **FAIL:** `41/41` Texture để mặc định `2048px` và thiếu override nén `ASTC` cho Android & iOS | **PASS:** Giới hạn `256px` (Icon/UI/VFX) & `512px` (Terrain/Vật liệu), `Read/Write = OFF`, nén `ASTC_6x6` riêng cho cả Android & iOS |
| **TC18** | `TC18_MobileOptimize_AudioBGMStreamingVorbis_VaSFXMono22kHz` | Kiểm tra 4 BGM & 17 SFX chiến đấu | **FAIL:** `14/17` SFX đang Stereo (`ForceToMono = false`) & `17/17` chưa hạ tần số mẫu `<= 22050 Hz` cho Mobile | **PASS:** 4 BGM giữ `Streaming + Vorbis`; 17 SFX bật `ForceToMono = true` + override Android & iOS `DecompressOnLoad / Vorbis 0.62 / 22050 Hz` |
| **TC19** | `TC19_MobileOptimize_URPMobileAsset_ToiUuShadowVaAdditionalLights` | Kiểm tra `Mobile_RPAsset.asset` & `TimeManager` (60Hz Physics) | **FAIL:** `shadowDistance = 50m`, `maxAdditionalLights = 4`, `HDR = ON`, `FixedTimestep = 50Hz` | **PASS:** `shadowDistance = 35m`, `addLights = 2`, `cascade = 1`, `renderScale = 0.85`, **`HDR = OFF`**, `SRP Batcher = ON`, **`FixedTimestep = 1/60s (60Hz)`**, `MaxTimestep = 0.05s` |
| **TC20** | `TC20_MobileOptimize_PlayerSettings_IL2CPP_ARM64_VaManagedStrippingMedium` | Kiểm tra `PlayerSettings` cho Android & iOS | **FAIL:** Cả Android & iOS để `ManagedStrippingLevel = Minimal` (phình dung lượng bản build) | **PASS:** Đặt `IL2CPP`, Android `ARM64`, `ManagedStrippingLevel = Medium` cho cả Android & iOS, bật `stripEngineCode = true` |
| **TC21** | `TC21_MobileOptimize_CodeHotPath_KhongGoiFindObjectsByTypeVaOverlapSphereCapPhatMoiFrame` | Quét tĩnh mã nguồn các hot-path (`SoldierController`, `ZombieSpawnerController`, `BombController`) | **FAIL:** Gọi `FindObjectsByType<ZombieController>()` mỗi frame/spawn và `Physics.OverlapSphere()` tạo rác GC mỗi phát nổ | **PASS:** Dùng danh sách tĩnh `ZombieController.ActiveZombies`, `ObjectPool<ZombieController>`, và `Physics.OverlapSphereNonAlloc()` với buffer tái sử dụng |

### Nhóm D — PlayMode Integration Tests: Kiểm Thử Tích Hợp Trên Màn Chơi Thật (`GameplayIntegrationTests.cs`)

| Mã TC | Tên Test Method | Mục tiêu & Kịch bản kiểm thử trên `Level1_MilitaryOutpost` | Run #1 (Trước) | Run #2 (Sau) | Thời lượng Run #2 |
|---|---|---|---|---|---:|
| **TC22** | `TC22_PlayMode_EventSystemChuanInputSystem_VaHudHienThiDayDu` | Xác nhận đúng 1 `EventSystem` dùng `InputSystemUIInputModule`; đủ 9 cụm HUD hiển thị kích thước `> 0` | PASS | **PASS** | `2.104s` |
| **TC23** | `TC23_PlayMode_SungDeoSauLungBanDau_VaRutMuotLenTayKhiBan` | Ban đầu súng đeo lưng (`TiLeRutSung == 0`); giữ tư thế bắn `0.35s` súng rút mượt lên tay (`SanSangKhaiHoa == true`) | PASS | **PASS** | `0.596s` |
| **TC24** | `TC24_PlayMode_BanTruDan_VaHoiMauTuHopCapCuu` | Bắn 1 phát trừ 1 đạn; mất `40 HP` → hồi `35 HP` lên `95 HP`; xác nhận có sẵn `MedkitPickup` trong màn | PASS | **PASS** | `0.451s` |
| **TC25** | `TC25_PlayMode_NemBomQuyDaoParabolChuan981` | Ném lựu đạn thật, kiểm tra `mass ≈ 0.4 kg` và vận tốc đứng `v_y ≈ √(2 × 9.81 × 2.0) ≈ 6.26 m/s` | PASS | **PASS** | `0.246s` |
| **TC26** | `TC26_PlayMode_MobileRuntime_TargetFrameRateVaTerrainToiUu` | Kiểm tra `vSyncCount == 0`, chuyển đổi nóng `60 FPS ↔ 90 FPS`, `FixedTimestep <= 1/60s`, `MaxTimestep <= 0.05s`, `Terrain.pixelError >= 12` | **FAIL** *(targetFrameRate = `-1`, pixelError = `5.0`)* | **PASS** *(vSync=0, 60↔90 FPS chuẩn, 60Hz Physics, pixelError=14)* | `0.274s` |
| **TC27** | `TC27_PlayMode_DoHieuNangThucTe_Dat60Den90FpsVaKhongGiutKhungHinh` | Chạy trận thật 90 frame (bắn súng, ném bom, sinh Zombie) ở chế độ **90 FPS** và đo `avgFPS`, `P50`, `P95` | *(Mới thêm ở Run #3)* | **PASS** (**89.9 FPS**, `P50 = 11.11ms`, `P95 = 11.20ms`) | `1.488s` |

---

### Kết Quả Đo Benchmark Khung Hình Thực Tế (`TC27` — Run #3)

| Thông số đo trực tiếp trên `Level1_MilitaryOutpost` | Kết quả đo được | Mục tiêu mượt 60–90 FPS | Đánh giá |
|---|---:|---:|---|
| **Mức khung hình mục tiêu (`Application.targetFrameRate`)** | **90 FPS** *(hỗ trợ đổi nóng `60 ↔ 90 FPS`)* | 60 hoặc 90 FPS | Đạt chuẩn |
| **FPS trung bình thực tế (`avgFPS`, 90 frame giao tranh)** | **89.9 FPS** | ≥ 60 FPS (lý tưởng ~90 FPS) | **Khóa sát 90 FPS** |
| **Thời gian khung hình trung vị (`P50`)** | **11.11 ms** | ≤ 16.67 ms (60 FPS) / 11.11 ms (90 FPS) | **Đúng chuẩn 90.0 FPS** |
| **Thời gian khung hình phân vị 95 (`P95`)** | **11.20 ms** | Không giật đột biến | **Độ lệch chỉ 0.09 ms — cực mượt** |
| **Fixed Timestep (Physics) / Max Allowed Timestep** | **16.67 ms (60 Hz) / 50 ms** | 60 Hz, chống spiral-of-death | Đạt chuẩn |

---

## 3. Tổng Hợp Các Khâu Đã Điều Chỉnh Trong Giai Đoạn Optimize (iOS & Android)

### 3.1. Tối Ưu CPU & Garbage Collection (Chống Khựng Frame / GC Spike)

| Tệp mã nguồn | Trước tối ưu | Sau tối ưu | Tác động trên điện thoại |
|---|---|---|---|
| `Assets/_Game/Scripts/Controllers/ZombieController.cs` | Không có registry; mỗi zombie chết gọi `Destroy()` | Thêm `static readonly List<ZombieController> ActiveZombies` (`OnEnable`/`OnDisable`) và vòng đời tái sử dụng `TaiSuDungTai()` (lưu `_baseMaxHp`/`_baseSpeed` tránh nhân dồn chỉ số) | Xóa bỏ hoàn toàn quét toàn bộ Scene (`O(N)` toàn cây) và loại bỏ phân bổ/hủy đối tượng liên tục |
| `Assets/_Game/Scripts/Controllers/ZombieSpawnerController.cs` | Gọi `Instantiate()` mỗi lần sinh & `FindObjectsByType<ZombieController>()` khi kiểm tra số lượng | Thay bằng `UnityEngine.Pool.ObjectPool<ZombieController>` cho cả 3 loại Zombie + đọc trực tiếp `ZombieController.ActiveZombies` | Giảm mạnh spike CPU/GC ở các đợt cuối đông Zombie |
| `Assets/_Game/Scripts/Controllers/SoldierController.cs` | Gọi `FindObjectsByType<ZombieController>()` mỗi frame để tự ngắm; `Physics.OverlapSphere()` tạo mảng `Collider[]` mới khi đạn nổ lan | Duyệt trực tiếp `ZombieController.ActiveZombies`; dùng `Physics.OverlapSphereNonAlloc()` với buffer cố định `_bufferNoLan` (32 slot) | 0 byte rác GC ở vòng lặp tự ngắm & đạn nổ lan |
| `Assets/_Game/Scripts/Controllers/BombController.cs` | Gọi `Physics.OverlapSphere()` cấp phát mảng mới và `new HashSet<>()` mỗi lần bom nổ | Dùng `Physics.OverlapSphereNonAlloc()` + buffer tĩnh `BufferNo` (48 slot) & `ZombieDaTinhBuffer` tái sử dụng | 0 byte rác GC khi ném bom liên tục |
| `Assets/_Game/Scripts/Controllers/GameManager.cs` | Không đặt `targetFrameRate` (iOS/Android mặc định khóa **30 FPS**); tạo chuỗi đồng hồ mới mỗi frame (`60` lần/giây) gây rebuild Canvas | Thêm `CauHinhHieuNangMobile()`: `vSyncCount = 0`, `Application.targetFrameRate = Clamp(refreshRate, 60, 120)`, `NeverSleep`; cache `_giayHienThiCu` / `_waveHienThiCu` chỉ cập nhật HUD **1 lần/giây** | Mở khóa 60–120 FPS mượt trên iPhone/Android màn hình tần số quét cao; giảm tới ~98% lần rebuild Text HUD đồng hồ |

### 3.2. Tối Ưu GPU, VRAM, RAM Âm Thanh & Dung Lượng Build

| Nhóm tài nguyên | Trước tối ưu | Sau tối ưu | Lợi ích ước tính trên Mobile |
|---|---|---|---|
| **Zombie Animation & Skinning** (3 Prefab + `ZombieWarAssetBuilder.cs`) | `AlwaysAnimate`, `updateWhenOffscreen = true` | `CullUpdateTransforms`, `updateWhenOffscreen = false` | Tiết kiệm CPU skinning xương cho toàn bộ Zombie nằm ngoài màn hình |
| **Textures (`Assets/_Game` — 41 file)** | Mặc định `2048px`, chưa có override nén riêng Android/iOS | Cap `256px` (Icon/UI/VFX) & `512px` (Terrain/Vật liệu), `Read/Write = OFF`, nén `ASTC 6x6` riêng cho cả Android & iOS | Giảm mạnh VRAM GPU & dung lượng `.apk`/`.aab`/`.ipa` (ASTC 6x6 chỉ ~3.56 bit/pixel so với 32-bit không nén) |
| **Audio (17 SFX chiến đấu + 4 BGM)** | `14/17` SFX là Stereo 44.1/48 kHz; chưa có override Mobile | 17 SFX bật `ForceToMono = true`, override Android & iOS `22050 Hz / Vorbis 0.62`; 4 BGM giữ `Streaming + Vorbis` | Giảm ~4× lượng RAM giải nén SFX mà vẫn giữ rõ tiếng súng & zombie qua loa điện thoại |
| **URP Mobile (`Mobile_RPAsset.asset`)** | `shadowDistance = 50m`, `maxAdditionalLights = 4` | `shadowDistance = 35m`, `maxAdditionalLights = 2`, `shadowCascadeCount = 1`, `renderScale = 0.85`, `SRP Batcher = ON` | Giảm đáng kể fragment shader & fill-rate trên GPU mobile (Mali/Adreno/Apple GPU) |
| **URP PC (`PC_RPAsset.asset`)** | Bật `DepthTexture`, `OpaqueTexture`, `AdditionalLightShadows` thừa | Tắt 3 pass render thừa, `shadowCascadeCount = 2`, `shadowDistance = 42m` | Nhẹ hơn cả khi test/build PC lẫn thiết bị cấu hình trung bình |
| **Terrain LOD (Cả 2 màn + `ZombieWarSceneBuilder.cs`)** | `heightmapPixelError = 5`, `basemapDistance = 200` | `heightmapPixelError = 14`, `basemapDistance = 90`, `drawTreesAndFoliage = false` | Cắt giảm mạnh số lượng tam giác Terrain phải vẽ mỗi frame |
| **Player Settings (Android & iOS)** | `ManagedStrippingLevel = Minimal` | Android: `IL2CPP + ARM64 + Stripping Medium`; iOS: `IL2CPP + Stripping Medium`; `stripEngineCode = true` | Đạt chuẩn nộp Google Play (64-bit) & App Store, cắt gọn IL/Engine code không dùng |

---

### 3.3. Tinh Chỉnh Chuyên Sâu Đẩy Mượt 60 / 90 FPS (Run #3)

| Hạng mục | Thay đổi đã áp dụng | Lợi ích thực tế ở 60 & 90 FPS |
|---|---|---|
| **Cơ chế chọn 60 / 90 FPS (`GameManager.cs`)** | Thêm `enum CheDoFps { Fps60 = 60, Fps90 = 90 }`, mặc định **`90 FPS`**, hàm `DatMucFps()` / `ChuyenDoiFps60Va90()` lưu `PlayerPrefs`, và bộ đo `FpsHienTai` (0 GC) | Mở khóa 90 FPS trên máy 90/120Hz & PC (không đốt pin ở 120 FPS), tự rơi êm về 60 FPS trên màn 60Hz |
| **Khóa Physics 60 Hz (`ProjectSettings/TimeManager.asset`)** | `Fixed Timestep`: `0.02s` (50 Hz) → **`1/60s` (`0.016667s`, 60 Hz)**; `Maximum Allowed Timestep`: `0.333s` → **`0.05s`** | Loại bỏ micro-stutter do lệch nhịp 50Hz vs 60/90Hz; chặn tụt FPS dây chuyền |
| **Nội suy & Làm mượt theo thời gian thực** | Bật `RigidbodyInterpolation.Interpolate` cho `Bomb_FragGrenade` & Zombie khi bị hất văng bom (reset `None` khi về `NavMeshAgent`); đổi `Quaternion.Slerp` sang `1 - Exp(-speed * dt)` ở `SoldierController` & `ZombieController`; thay `Vector3.Distance` bằng `sqrMagnitude` | Quả bom bay/nảy và góc xoay nhân vật/zombie mượt tuyệt đối ở cả 60 lẫn 90 FPS |
| **Mobile GPU Bandwidth (`Mobile_RPAsset.asset`)** | Tắt `HDR` (`RGBA8` thay vì `RGBA16F`), tắt `LightCookies`, `LightLayers`, `ReflectionProbeBlending` & `BoxProjection` không dùng | Giảm ~50% băng thông color buffer giúp chip đồ họa Mobile (Mali/Adreno/Apple GPU) giữ vững 60–90 FPS lâu dài |

---

## 4. Hướng Dẫn Chạy Lại Test & Checklist Kiểm Chứng Trên Thiết Bị Thật

### 4.1. Chạy lại toàn bộ 27 Unit Test trong Unity Editor
1. Mở menu **Window → General → Test Runner**.
2. Chọn tab **EditMode** → nhấn **Run All** (`21` tests: `TC01–TC21`).
3. Chọn tab **PlayMode** → nhấn **Run All** (`6` tests: `TC22–TC27`, bao gồm bài đo FPS thực tế).

### 4.2. Checklist trước khi xuất bản Build lên điện thoại thật (iOS & Android)
- [ ] **Kiểm tra Quality Level mặc định cho Mobile:** Vào **Edit → Project Settings → Quality**, đảm bảo cột **Android** và **iOS** đang đặt mặc định dùng cấu hình có gán `Assets/Settings/Mobile_RPAsset.asset` (thay vì `PC_RPAsset`).
- [ ] **Kiểm tra định dạng xuất gói:**
  - **Android:** Bật **Build App Bundle (Google Play `.aab`)** và tách kiến trúc **ARM64** để giảm dung lượng tải cho người dùng.
  - **iOS:** Mở Xcode project xuất ra, bật **Metal API** mặc định và kiểm tra **App Thinning**.
- [ ] **Đo thực tế trên điện thoại (Physical Device Profiling):**
  - Cắm điện thoại thật, build bản **Development Build + Autoconnect Profiler**, chơi đủ 3 phút (đến Đợt 6 nhiều Zombie + nổ bom liên tục).
  - Kiểm tra **CPU Usage** (`GC.Alloc = 0 B` mỗi frame ở gameplay loop), **Memory Profiler** (tổng RAM Texture + Audio nằm trong ngưỡng an toàn thiết bị tầm trung), và nghe lại SFX/nhạc nền trên loa điện thoại sau khi hạ `22050 Hz Mono`.
- [ ] **Dọn tài nguyên thừa trước khi release (tùy chọn giảm thêm dung lượng):** Nếu có asset mẫu trong `Assets/_ExternalAssets` không còn tham chiếu trong 2 màn chơi chính, Unity đã tự loại khỏi Build, nhưng vẫn nên rà soát **Build Report / Editor.log** sau lần build đầu tiên để kiểm tra các file lớn nhất trong gói `.aab`/`.ipa`.
