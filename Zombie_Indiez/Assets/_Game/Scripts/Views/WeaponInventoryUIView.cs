using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ZombieWar.Models;
using ZombieWar.Services;

namespace ZombieWar.Views
{
    /// <summary>
    /// Quản lý giao diện Kho Vũ Khí (Inventory) & 2 ô trang bị nhanh.
    /// 1) Bảng Chọn Vũ Khí (PanelKhoVuKhi): tự hiện khi người chơi đi vào vùng xanh quanh Bàn Vũ Khí,
    ///    cho chọn Ô Súng 1 hoặc Ô Súng 2 và trang bị bất kỳ khẩu súng nào trong kho (5 loại súng).
    /// 2) Thanh Inventory Nhanh (KhungInventoryNhanh): luôn hiển thị 2 ô súng đang mang trên HUD để đổi nhanh bằng 1 chạm.
    /// </summary>
    public class WeaponInventoryUIView : MonoBehaviour
    {
        [Header("Popup Chọn Vũ Khí khi vào vùng xanh")]
        [SerializeField] private GameObject panelKhoVuKhi;
        [SerializeField] private CanvasGroup canvasGroupKhoVuKhi;
        [SerializeField] private UnityEngine.UI.Button nutDongKhoVuKhi;
        [SerializeField] private UnityEngine.UI.Button[] nutChonOSung;      // 2 nút: Ô 1 & Ô 2
        [SerializeField] private TextMeshProUGUI[] textOSungPopup;
        [SerializeField] private UnityEngine.UI.Image[] nenOSungPopup;

        [Header("Danh sách thẻ vũ khí trong Kho (5 khẩu súng)")]
        [SerializeField] private UnityEngine.UI.Button[] nutTheVuKhi;
        [SerializeField] private UnityEngine.UI.Image[] nenTheVuKhi;
        [SerializeField] private UnityEngine.UI.Image[] anhTheVuKhi;
        [SerializeField] private TextMeshProUGUI[] tenTheVuKhi;
        [SerializeField] private TextMeshProUGUI[] thongSoTheVuKhi;
        [SerializeField] private TextMeshProUGUI[] nhanTrangThaiThe;

        [Header("Thanh Inventory Nhanh 2 Ô trên HUD chiến đấu")]
        [SerializeField] private UnityEngine.UI.Button[] nutSlotNhanhHud;
        [SerializeField] private UnityEngine.UI.Image[] nenSlotNhanhHud;
        [SerializeField] private TextMeshProUGUI[] tenSlotNhanhHud;

        public event Action<int, WeaponConfig> OnChonTrangBiVuKhi;
        public event Action<int> OnChonSlotNhanhHud;
        public event Action OnBamDongKhoVuKhi;

        private WeaponConfig[] _tatCaVuKhi;
        private WeaponConfig[] _dangTrangBi;
        private int _oDangChonDeThay;
        private int _oDangCamHienTai;
        private bool _dangMoPopup;
        private bool _canCapNhatHienThi = true;

        public bool DangMoPopup => _dangMoPopup && panelKhoVuKhi != null && panelKhoVuKhi.activeInHierarchy;

        public void GanThamChieuPopup(
            GameObject panel,
            UnityEngine.UI.Button closeBtn,
            UnityEngine.UI.Button[] slotBtns,
            TextMeshProUGUI[] slotTxts,
            UnityEngine.UI.Image[] slotBgs,
            UnityEngine.UI.Button[] cardBtns,
            UnityEngine.UI.Image[] cardBgs,
            UnityEngine.UI.Image[] cardIcons,
            TextMeshProUGUI[] cardNames,
            TextMeshProUGUI[] cardStats,
            TextMeshProUGUI[] cardBadges)
        {
            panelKhoVuKhi = panel;
            nutDongKhoVuKhi = closeBtn;
            nutChonOSung = slotBtns;
            textOSungPopup = slotTxts;
            nenOSungPopup = slotBgs;
            nutTheVuKhi = cardBtns;
            nenTheVuKhi = cardBgs;
            anhTheVuKhi = cardIcons;
            tenTheVuKhi = cardNames;
            thongSoTheVuKhi = cardStats;
            nhanTrangThaiThe = cardBadges;
        }

        public void GanThamChieuInventoryHud(
            UnityEngine.UI.Button[] quickSlotBtns,
            UnityEngine.UI.Image[] quickSlotBgs,
            TextMeshProUGUI[] quickSlotNames)
        {
            nutSlotNhanhHud = quickSlotBtns;
            nenSlotNhanhHud = quickSlotBgs;
            tenSlotNhanhHud = quickSlotNames;
        }

        private void Awake()
        {
            if (panelKhoVuKhi != null)
            {
                if (canvasGroupKhoVuKhi == null)
                    canvasGroupKhoVuKhi = panelKhoVuKhi.GetComponent<CanvasGroup>();
                if (canvasGroupKhoVuKhi == null)
                    canvasGroupKhoVuKhi = panelKhoVuKhi.AddComponent<CanvasGroup>();

                // Giữ panelKhoVuKhi active và ẩn bằng CanvasGroup để pre-warm toàn bộ lưới UI/TMP ngay lúc tải màn,
                // triệt tiêu hoàn toàn giật khung hình / đứng máy khi bước vào vùng xanh trên Android & iOS.
                if (!panelKhoVuKhi.activeSelf)
                    panelKhoVuKhi.SetActive(true);
                ApDungTrangThaiHienThiPopup(false);
            }

            if (nutDongKhoVuKhi != null)
            {
                nutDongKhoVuKhi.onClick.AddListener(() =>
                {
                    SoundManager.Instance?.PhatClickUI();
                    HienThiKhoVuKhi(false);
                    OnBamDongKhoVuKhi?.Invoke();
                });
            }

            if (nutChonOSung != null)
            {
                for (int i = 0; i < nutChonOSung.Length; i++)
                {
                    int idx = i;
                    if (nutChonOSung[i] != null)
                    {
                        nutChonOSung[i].onClick.AddListener(() =>
                        {
                            SoundManager.Instance?.PhatClickUI();
                            _oDangChonDeThay = idx;
                            CapNhatHienThiTatCa();
                        });
                    }
                }
            }

            if (nutTheVuKhi != null)
            {
                for (int i = 0; i < nutTheVuKhi.Length; i++)
                {
                    int idx = i;
                    if (nutTheVuKhi[i] != null)
                    {
                        nutTheVuKhi[i].onClick.AddListener(() =>
                        {
                            if (_tatCaVuKhi != null && idx < _tatCaVuKhi.Length && _tatCaVuKhi[idx] != null)
                            {
                                SoundManager.Instance?.PhatClickUI();
                                OnChonTrangBiVuKhi?.Invoke(_oDangChonDeThay, _tatCaVuKhi[idx]);
                            }
                        });
                    }
                }
            }

            if (nutSlotNhanhHud != null)
            {
                for (int i = 0; i < nutSlotNhanhHud.Length; i++)
                {
                    int idx = i;
                    if (nutSlotNhanhHud[i] != null)
                    {
                        nutSlotNhanhHud[i].onClick.AddListener(() =>
                        {
                            OnChonSlotNhanhHud?.Invoke(idx);
                        });
                    }
                }
            }
        }

        public void KhoiTaoDuLieu(WeaponConfig[] tatCaVuKhi, WeaponConfig[] dangTrangBi, int oDangCam)
        {
            _tatCaVuKhi = tatCaVuKhi;
            _dangTrangBi = dangTrangBi;
            _oDangCamHienTai = oDangCam;
            _oDangChonDeThay = oDangCam;
            _canCapNhatHienThi = true;
            CapNhatHienThiTatCa();
        }

        public void CapNhatTrangBi(int oDangCam, WeaponConfig[] dangTrangBi)
        {
            _oDangCamHienTai = oDangCam;
            if (dangTrangBi != null) _dangTrangBi = dangTrangBi;
            _canCapNhatHienThi = true;
            CapNhatHienThiTatCa();
        }

        public void HienThiKhoVuKhi(bool hien)
        {
            if (_dangMoPopup == hien && (!_canCapNhatHienThi || !hien))
                return;

            if (hien && _canCapNhatHienThi)
                CapNhatHienThiTatCa();

            ApDungTrangThaiHienThiPopup(hien);
        }

        private void ApDungTrangThaiHienThiPopup(bool hien)
        {
            _dangMoPopup = hien;
            if (panelKhoVuKhi == null) return;

            if (canvasGroupKhoVuKhi == null)
                canvasGroupKhoVuKhi = panelKhoVuKhi.GetComponent<CanvasGroup>() ?? panelKhoVuKhi.AddComponent<CanvasGroup>();

            if (!panelKhoVuKhi.activeSelf)
                panelKhoVuKhi.SetActive(true);

            canvasGroupKhoVuKhi.alpha = hien ? 1f : 0f;
            canvasGroupKhoVuKhi.interactable = hien;
            canvasGroupKhoVuKhi.blocksRaycasts = hien;
            if (hien && panelKhoVuKhi.transform.parent != null &&
                panelKhoVuKhi.transform.GetSiblingIndex() != panelKhoVuKhi.transform.parent.childCount - 1)
            {
                panelKhoVuKhi.transform.SetAsLastSibling();
            }
        }

        private void CapNhatHienThiTatCa()
        {
            _canCapNhatHienThi = false;

            // 1. Cập nhật 2 nút chọn Ô Súng trong Popup
            if (textOSungPopup != null && _dangTrangBi != null)
            {
                for (int i = 0; i < textOSungPopup.Length; i++)
                {
                    string ten = (i < _dangTrangBi.Length && _dangTrangBi[i] != null) ? _dangTrangBi[i].tenVuKhi : "TRỐNG";
                    bool dangChon = (i == _oDangChonDeThay);
                    if (textOSungPopup[i] != null)
                    {
                        textOSungPopup[i].text = dangChon ? $"> Ô SÚNG {i + 1}: {ten}" : $"Ô SÚNG {i + 1}: {ten}";
                        textOSungPopup[i].color = dangChon ? ZombieWarPalette.TextPrimary : ZombieWarPalette.TextSecondary;
                    }
                    if (nenOSungPopup != null && i < nenOSungPopup.Length && nenOSungPopup[i] != null)
                        nenOSungPopup[i].color = dangChon ? new Color(1.0f, 0.45f, 0.45f, 0.96f) : new Color(0.85f, 0.85f, 0.85f, 0.88f);
                }
            }

            // 2. Cập nhật 5 thẻ vũ khí trong Kho
            if (nutTheVuKhi != null && _tatCaVuKhi != null)
            {
                for (int i = 0; i < nutTheVuKhi.Length; i++)
                {
                    bool hopLe = i < _tatCaVuKhi.Length && _tatCaVuKhi[i] != null;
                    if (nutTheVuKhi[i] != null)
                        nutTheVuKhi[i].gameObject.SetActive(hopLe);
                    if (!hopLe) continue;

                    WeaponConfig cfg = _tatCaVuKhi[i];
                    int dangOO = TimOChuaSung(cfg);

                    if (anhTheVuKhi != null && i < anhTheVuKhi.Length && anhTheVuKhi[i] != null)
                    {
                        anhTheVuKhi[i].sprite = cfg.iconVuKhi;
                        anhTheVuKhi[i].enabled = cfg.iconVuKhi != null;
                        anhTheVuKhi[i].preserveAspect = true;
                        anhTheVuKhi[i].color = Color.white;
                    }

                    if (tenTheVuKhi != null && i < tenTheVuKhi.Length && tenTheVuKhi[i] != null)
                        tenTheVuKhi[i].text = $"{cfg.tenVuKhi}  <size=13><color=#B5AFA8>({cfg.loaiSung})</color></size>";

                    if (thongSoTheVuKhi != null && i < thongSoTheVuKhi.Length && thongSoTheVuKhi[i] != null)
                    {
                        int tongDmg = Mathf.RoundToInt(cfg.damage * Mathf.Max(1, cfg.soVienDanToa));
                        string xuyen = cfg.soXuyenThau > 1 ? $" • Xuyên {cfg.soXuyenThau}" : (cfg.coDanNoLan ? " • Nổ lan" : "");
                        thongSoTheVuKhi[i].text = $"ST: {tongDmg} • Tốc: {cfg.tocDoBan:F1}/s • Băng: {cfg.dungLuongBangDan}{xuyen} • {cfg.NhanKhoiLuong}";
                    }

                    if (nhanTrangThaiThe != null && i < nhanTrangThaiThe.Length && nhanTrangThaiThe[i] != null)
                    {
                        if (dangOO >= 0)
                        {
                            nhanTrangThaiThe[i].text = $"ĐANG CẦM Ô {dangOO + 1}";
                            nhanTrangThaiThe[i].color = new Color(0.28f, 0.96f, 0.56f, 1f);
                        }
                        else
                        {
                            nhanTrangThaiThe[i].text = $"TRANG BỊ -> Ô {_oDangChonDeThay + 1}";
                            nhanTrangThaiThe[i].color = ZombieWarPalette.AccentAmber;
                        }
                    }

                    if (nenTheVuKhi != null && i < nenTheVuKhi.Length && nenTheVuKhi[i] != null)
                    {
                        nenTheVuKhi[i].color = dangOO >= 0
                            ? new Color(1.0f, 0.70f, 0.70f, 0.96f)
                            : new Color(0.95f, 0.95f, 0.95f, 0.92f);
                    }
                }
            }

            // 3. Cập nhật Thanh Inventory Nhanh 2 Ô trên HUD chiến đấu
            if (tenSlotNhanhHud != null && _dangTrangBi != null)
            {
                for (int i = 0; i < tenSlotNhanhHud.Length; i++)
                {
                    bool active = i == _oDangCamHienTai;
                    string ten = (i < _dangTrangBi.Length && _dangTrangBi[i] != null) ? _dangTrangBi[i].tenVuKhi : "---";
                    if (tenSlotNhanhHud[i] != null)
                    {
                        tenSlotNhanhHud[i].text = $"[{i + 1}] {ten}";
                        tenSlotNhanhHud[i].color = active ? ZombieWarPalette.TextPrimary : ZombieWarPalette.TextSecondary;
                    }
                    if (nenSlotNhanhHud != null && i < nenSlotNhanhHud.Length && nenSlotNhanhHud[i] != null)
                    {
                        nenSlotNhanhHud[i].color = active
                            ? new Color(1.0f, 0.42f, 0.42f, 0.96f)
                            : new Color(0.75f, 0.75f, 0.75f, 0.84f);
                    }
                }
            }
        }

        private int TimOChuaSung(WeaponConfig cfg)
        {
            if (_dangTrangBi == null || cfg == null) return -1;
            for (int i = 0; i < _dangTrangBi.Length; i++)
            {
                if (_dangTrangBi[i] == cfg) return i;
            }
            return -1;
        }
    }
}
