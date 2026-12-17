# Zombie Indiez — Top-Down Zombie Survival (Unity 6.7 URP)

Game hành động bắn súng sinh tồn góc nhìn từ trên xuống (**Top-Down Shooter**) xây dựng trên **Unity 6.7 (`6000.7.0f1`)**, tối ưu cho **iOS / Android (ARM64 IL2CPP)** và hỗ trợ chơi trên **PC**.

- **Render Pipeline:** Universal Render Pipeline (URP Mobile)
- **Input:** Unity New Input System (Touch Joystick/Buttons cho Mobile + WASD/Phím tắt cho PC)
- **Kiến trúc mã nguồn:** MVC phân tách thư mục (`Models / Views / Controllers / Services`), luồng dữ liệu trung tâm qua `Controller` (kiểu MVP)
- **Màn chơi chính:**
  - `Level1_MilitaryOutpost.unity` — Tiền Đồn Quân Sự
  - `Level2_HillFortress.unity` — Pháo Đài Đồi Cổ (địa hình dốc + Giant Boss)

---

## 1. Cấu trúc thư mục tổng thể

```text
Test_Game_Dev_Zombie/
├── .github/
│   └── workflows/
│       └── build-ios-sideloadly.yml      # GitHub Actions đóng gói Xcode Project -> .ipa (Sideloadly)
├── Docs/
│   └── TestCases_And_TestReport.xlsx     # Danh sách 44 Test Case & Báo cáo kết quả kiểm thử
├── README.md
└── Zombie_Indiez/                        # Thư mục dự án Unity chính
    ├── Assets/
    │   ├── _Game/                        # Toàn bộ mã nguồn, tài sản & test tự xây dựng
    │   │   ├── Animators/                # Animator Controller, BlendTree & AvatarMask
    │   │   ├── Audio/                    # SFX còi báo động 3s & 8 âm thanh va chạm chất liệu
    │   │   ├── Data/                     # Dữ liệu cấu hình dự án (phân theo loại)
    │   │   │   ├── Physics/              # PhysicsMaterial (PM_GrenadeBounce)
    │   │   │   ├── Terrains/             # TerrainData cho Màn 1 & Màn 2
    │   │   │   └── Weapons/              # 5 ScriptableObject WeaponConfig
    │   │   ├── Editor/                   # Công cụ Editor dựng Asset & Scene tự động
    │   │   ├── Materials/                # Materials, Textures & TerrainLayers URP
    │   │   ├── Prefabs/                  # Enemies, Pickups, Player, VFX, Weapons
    │   │   ├── Scenes/                   # 2 màn chơi chính (Level1 & Level2)
    │   │   ├── Scripts/                  # Mã nguồn gameplay theo kiến trúc MVC
    │   │   │   ├── Controllers/          # Điều khiển nhân vật, trận đấu, zombie, ngày/đêm, kho súng
    │   │   │   ├── Models/               # Dữ liệu & logic thuần (không phụ thuộc UI/Scene)
    │   │   │   ├── Services/             # Hệ thống dùng chung (Âm thanh, VFX Pool, Bảng màu, Vật liệu)
    │   │   │   ├── Views/                # Hiển thị nhân vật, HUD, nút cảm ứng & VFX thế giới
    │   │   │   └── ZombieWar.Runtime.asmdef
    │   │   ├── Settings/                 # URP Volume Profile
    │   │   ├── Shaders/                  # Custom URP Shaders (Zombie Dissolve...)
    │   │   ├── Tests/                    # Bộ 44 Unit Test & Integration Test (EditMode + PlayMode)
    │   │   │   ├── EditMode/
    │   │   │   └── PlayMode/
    │   │   └── UI/                       # Font tiếng Việt (có ký tự ∞) & ảnh 3D 5 khẩu súng
    │   ├── _ExternalAssets/              # Toàn bộ gói Asset Store bên thứ 3 (đã gom gọn)
    │   │   ├── Animations/               # Free_Shirtless_Zombie, Toon_Soldiers_WW2_Demo
    │   │   ├── Audio/                    # Dynamic Music, Free Game Music, LogLog Games, Gun & Zombie SFX
    │   │   ├── Fonts/                    # Grenze_Gotisch, Texturina
    │   │   ├── Models/                   # Survivalist, Zombie_1, Low Poly Guns, ithappy, VertexRageStudio, PolyOne, EmaceArt...
    │   │   ├── UI/                       # Alebardium (Bloodlines - Dark UI), Stone_UI, Stylized_Icons_50
    │   │   └── VFX/                      # War_FX
    │   ├── Settings/                     # URP Render Pipeline Assets & Build Profiles
    │   ├── Resources/                    # Tài nguyên runtime đặc biệt của Unity
    │   └── TextMesh Pro/                 # Tài nguyên mặc định của TextMeshPro
    ├── Packages/                         # Danh sách UPM packages (manifest.json)
    └── ProjectSettings/                  # Cấu hình Physics (-9.81), Layers, Input, Mobile PlayerSettings
```

---

## 2. Tổ chức mã nguồn (`Zombie_Indiez/Assets/_Game/Scripts/`)

Toàn bộ mã nguồn runtime nằm trong assembly **`ZombieWar.Runtime.asmdef`** và được chia làm 4 tầng rõ ràng:

```text
User (Mobile Touch) ──▶ View (HUD / Joystick / Buttons) ──┐
                                                          ├──▶ Controller ──▶ Model
User (PC Keyboard)  ──▶ Controller ───────────────────────┘        │            │
                                                                   ◀────────────┘ (Events)
                                                                   ▼
                                                                  View (Cập nhật UI / Animation / VFX)
```

### `Scripts/Models/` — Dữ liệu & Logic thuần (dễ Unit Test độc lập)
| File | Vai trò |
| :--- | :--- |
| `GameModel.cs` | Trạng thái trận đấu (`SanSang`, `ChuanBi`, `DangChoi`, `TamDung`, `ChienThang`, `ThatBai`), đồng hồ chuẩn bị 30s, sinh tồn 3 phút, tăng Đợt 1→6, Kill & Điểm. |
| `SoldierModel.cs` | HP, bất tử tạm thời `0.45s`, hồi máu Medkit, thể lực chạy nhanh (Sprint), băng đạn độc lập từng súng, nạp đạn, hồi chiêu bom & trọng lực `-9.81 m/s²`. |
| `ZombieModel.cs` | Chỉ số 3 chủng Zombie (`Thuong`, `ChayNhanh`, `BossKhongLo`), trừ máu chống chết lặp, tăng độ khó theo thời gian & khối lượng vật lý. |
| `WeaponConfig.cs` | `ScriptableObject` cấu hình từng vũ khí (sát thương, tốc độ bắn, độ tỏa, xuyên thấu, khối lượng kg hãm tốc chạy, chiều dài chuẩn, ảnh 3D & âm thanh riêng). |

### `Scripts/Controllers/` — Điều phối gameplay & Input
| File | Vai trò |
| :--- | :--- |
| `GameManager.cs` | Controller trung tâm kết nối MVC, quản lý vòng đời màn chơi, Pause (`TamDung()` / `TiepTuc()`, phím `Esc`/`P`, `OnApplicationPause`), chỉnh `30/45/60 FPS`, cảnh báo còi 3s và thoát game. |
| `SoldierController.cs` | Di chuyển `CharacterController`, áp dụng lực hãm khối lượng súng, **Tự Ngắm 360°** (có nút bật/tắt), bắn raycast chặn đạn tại layer `Obstacle`, ném bom 2 trạng thái parabol & cảnh báo vùng nổ. |
| `ZombieController.cs` | AI truy đuổi trên NavMesh, tấn công người chơi, hiệu ứng đẩy lùi theo khối lượng và danh sách tĩnh `ActiveZombies` (0 GC). |
| `ZombieSpawnerController.cs` | Sinh đàn zombie theo đợt, tăng tốc độ & giới hạn sinh vào ban đêm và sinh Giant Boss. |
| `ArmoryZoneController.cs` | Bàn Vũ Khí 5 khẩu súng và vùng xanh co giãn trong 30 giây chuẩn bị (tự ẩn khi vào chiến đấu). |
| `DayNightCycleController.cs` | Chu kỳ ánh sáng Ban Ngày → Hoàng Hôn → Ban Đêm đủ sáng quan sát và kích hoạt nhạc cao trào. |
| `BombController.cs` | Vật lý bay parabol, đếm ngược nổ, sát thương diện rộng (`OverlapSphereNonAlloc`) và kiểm tra người chơi trong vùng nguy hiểm. |
| `MedkitPickup.cs` / `MedkitSpawnerController.cs` | Sinh và nhặt Hộp Cấp Cứu hồi HP trên bản đồ. |
| `MenuOrbitCamera.cs` | Camera quay 3D quanh bản đồ khi ở Menu chính. |

### `Scripts/Views/` — Hiển thị, UI cảm ứng & VFX
| File | Vai trò |
| :--- | :--- |
| `GameHUDView.cs` | Toàn bộ giao diện HUD, Menu chính, Popup Hướng dẫn, Màn hình Tạm dừng, Màn hình Kết thúc (phong cách Bloodlines - Dark UI). |
| `WeaponInventoryUIView.cs` | Bảng chọn 5 vũ khí có ảnh 3D thật, thông số khối lượng và trang bị nóng vào 2 ô súng. |
| `SoldierView.cs` | Điều khiển BlendTree 4 trạng thái (`Đứng yên → Đi bộ → Chạy → Chạy bắn`), rút/cất súng mượt giữa xương lưng `spine_03` và tay phải `hand_r`, tự động scale súng khớp bàn tay. |
| `ZombieView.cs` | Animation di chuyển/tấn công và shader Dissolve khi zombie tử vong. |
| `VirtualJoystick.cs` / `HoldButton.cs` | Điều khiển cảm ứng đa chạm (Joystick di chuyển, nút giữ Bắn & Chạy). |
| `BombThrowButton.cs` / `BombTrajectoryPreview.cs` | Nút Bom 2 trạng thái (bấm nhanh `1.5m` / giữ kéo ngắm 360°) và đường parabol `LineRenderer` + `ParticleSystem` + `Physics.Linecast`. |
| `ArenaBoundaryNeonVFX.cs` | Viền ranh giới khu vực chiến đấu màu Đen–Đỏ. |
| `SafeAreaFitter.cs` / `EnvironmentPropEffects.cs` | Căn lề tai thỏ/Dynamic Island cho iPhone & hiệu ứng môi trường (lửa trại, đèn). |

### `Scripts/Services/` — Dịch vụ dùng chung
| File | Vai trò |
| :--- | :--- |
| `SoundManager.cs` | Quản lý nhạc nền theo ngữ cảnh (Menu / Chiến đấu / Ban đêm cao trào / Boss), SFX từng súng, âm thanh va chạm bề mặt và còi báo động 3 giây. |
| `SurfaceImpactTag.cs` | Bộ phân loại chất liệu bề mặt (`KimLoai`, `Go`, `BeTongDa`, `DatCat`) để phát đúng âm thanh khi đạn trúng vật thể. |
| `PooledVFXManager.cs` | Object Pool cho tia đạn, tia lửa súng, máu phụt zombie, vụ nổ bom (tránh cấp phát GC trên Mobile). |
| `ZombieWarPalette.cs` / `Ease.cs` | Bảng màu chuẩn toàn dự án & hàm nội suy mượt. |

### `Assets/_Game/Editor/` — Công cụ Editor (`ZombieWar.Editor.asmdef`)
| File | Vai trò |
| :--- | :--- |
| `ZombieWarAssetBuilder.cs` | Tạo & tối ưu tài sản lõi (Shader, Material, Prefab, Audio/Texture Mobile). |
| `ZombieWarSceneBuilder.cs` | Tự động dựng & đồng bộ cấu trúc cảnh, NavMesh, Bàn Vũ Khí và UI cho cả 2 màn chơi. |

---

## 3. Vị trí các file Test & Báo cáo kiểm thử

Toàn bộ **44 Test Case tự động** nằm trong thư mục **`Zombie_Indiez/Assets/_Game/Tests/`**, kết hợp với bảng tổng hợp chi tiết ở **`Docs/`**:

| Loại | Đường dẫn file | Số lượng | Nội dung kiểm thử |
| :--- | :--- | :---: | :--- |
| **EditMode Unit Test** | `Zombie_Indiez/Assets/_Game/Tests/EditMode/ModelUnitTests.cs` | **14 test** (`TC01–TC10`, `TC35–TC38`) | Kiểm thử logic thuần tầng Model (HP, i-frame, hồi máu, thể lực, nạp đạn, hồi chiêu bom, đếm ngược 3 phút & 30s chuẩn bị, vật lý khối lượng súng, thay súng nóng, phân loại 4 chất liệu). |
| **EditMode Audit Test** | `Zombie_Indiez/Assets/_Game/Tests/EditMode/MobileReadinessAuditTests.cs` | **11 test** (`TC11–TC21`) | Kiểm toán cấu hình trước khi build Mobile: trọng lực `-9.81`, socket xương, đủ 5 `WeaponConfig`, Prefab cốt lõi, Build Scenes, Animator Culling, nén Texture ASTC, BGM Streaming Vorbis, URP Mobile, IL2CPP ARM64 và quét tĩnh 0 GC Hot-Path. |
| **PlayMode Integration Test** | `Zombie_Indiez/Assets/_Game/Tests/PlayMode/GameplayIntegrationTests.cs` | **19 test** (`TC22–TC34`, `TC39–TC44`) | Chạy thực tế trên cả 2 màn chơi (`Level1` & `Level2`): Input System & HUD, rút súng qua vai, bắn/hồi máu, bom 2 trạng thái parabol, đo benchmark 90 frame 60 FPS, auto-scale 5 súng, Vùng xanh + Inventory + đạn `{số / ∞}`, Ngày/Đêm, chặn đạn `Obstacle`, Pause/Tiếp tục + FPS, Thoát game, **Tự Ngắm 360° bắn zombie sau lưng 180°**, còi báo động 3s, chống đè chữ HUD và sinh Giant Boss Màn 2. |
| **Báo cáo Excel** | `Docs/TestCases_And_TestReport.xlsx` | **44 TC** | Bảng tổng quan + chi tiết từng TC kèm cột **Vấn Đề Kiểm Tra & Rủi Ro Nếu Lỗi**, các bước thực hiện và kết quả đo thực tế. |

### 11 nhóm `[Category]` để lọc nhanh trong Unity Test Runner
Mở **`Window → General → Test Runner`** trong Unity Editor (chọn tab **EditMode** hoặc **PlayMode**), sau đó nhập tên nhóm vào ô tìm kiếm:

- `01_NguoiLinh_Model` — Logic máu, i-frame, hồi máu, thể lực, băng đạn & hồi chiêu bom
- `02_TranDau_Model` — Đồng hồ sinh tồn 3 phút, chuyển đợt & chống cộng điểm sai
- `03_Zombie_Model` — Chống cộng đúp Kill & tăng độ khó cuối trận
- `04_ChuanBi_VuKhi_VatLieu` — Đồng hồ chuẩn bị 30s, khối lượng súng, thay súng nóng & chất liệu va chạm
- `05_KiemToan_Asset_VatLy` — Trọng lực `-9.81`, socket xương, 5 `WeaponConfig`, Prefab & Build Scenes
- `06_ToiUu_Mobile` — Culling, ASTC, Vorbis, URP Mobile, IL2CPP ARM64, 0 GC & Benchmark 60 FPS
- `07_UI_Va_DieuKhien` — HUD cảm ứng, Hướng dẫn, Pause/Tiếp tục, FPS, Thoát Game, Tự Ngắm 360° & chống đè chữ
- `08_ChienDau_Va_VatLy` — Rút súng đồng bộ tay, bắn/hồi máu, bom 2 trạng thái & chặn đạn `Obstacle`
- `09_KhoVuKhi_Inventory` — Auto-scale khớp tay, tỷ lệ 5 súng, Vùng xanh mở Kho & đạn `{số / ∞}`
- `10_NgayDem_Va_AmThanh` — Ánh sáng Ngày→Đêm, nhạc dồn dập, còi báo động 3s & tắt/bật âm thanh độc lập
- `11_Man2_PhaoDai_Boss` — Kiểm thử đồng bộ Màn 2 Pháo Đài Đồi Cổ & sinh Giant Boss trên NavMesh

---

## 4. Hướng dẫn mở dự án & Build

1. Mở thư mục `Zombie_Indiez/` bằng **Unity Hub (phiên bản `6000.7.0f1`)**.
2. Mở scene `Assets/_Game/Scenes/Level1_MilitaryOutpost.unity` và nhấn **Play** để chơi thử (PC dùng `WASD` di chuyển, `Shift` chạy nhanh, `Space` bắn, `Q`/`1`/`2` đổi súng, `R` nạp đạn, `E`/`G` ném bom, `Esc`/`P` tạm dừng/tiếp tục).
3. **Build Android (`.apk`):** Chọn nền tảng **Android** (`IL2CPP`, `ARM64`, tắt `Build App Bundle`) → xuất ra `Builds/Android/Zombie_Indiez.apk`.
4. **Build iOS (`.ipa` miễn phí không cần Mac qua Sideloadly):** Chọn nền tảng **iOS** → Build xuất thư mục Xcode Project (`Builds/iOS`), nén thành `Build_iOS.zip`, tải lên **GitHub Release** và chạy workflow `.github/workflows/build-ios-sideloadly.yml` để nhận file `.ipa` cài bằng Sideloadly.
