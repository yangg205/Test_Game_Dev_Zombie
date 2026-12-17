using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ZombieWar.Views
{
    /// <summary>
    /// [MVC - VIEW/INPUT] Nút ném Bom 2 trạng thái trên Mobile:
    /// - Trạng thái 1 (Bấm nhanh / Tap): Ném ngay tới vị trí mặc định cách nhân vật 1.5m.
    /// - Trạng thái 2 (Giữ & Kéo / Drag): Hiện đường quỹ đạo parabol (Raycast + Particle) theo hướng kéo 360°, thả tay để ném đúng điểm ngắm.
    /// </summary>
    public class BombThrowButton : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        [Header("Cấu hình kéo ngắm bom")]
        [Tooltip("Ngưỡng kéo tối thiểu (pixel) để chuyển từ Bấm nhanh (1.5m) sang Kéo ngắm quỹ đạo")]
        [SerializeField] private float nguongBatDauKeoPx = 18f;

        [Tooltip("Bán kính kéo tối đa (pixel) tương ứng tầm ném bom xa nhất")]
        [SerializeField] private float banKinhKeoToiDaPx = 115f;

        [SerializeField] private UnityEngine.UI.Image anhNen;
        [SerializeField] private TextMeshProUGUI textTrangThai;

        // Sự kiện phát về Controller (GameManager -> SoldierController)
        public event Action OnBamNemNhanh;
        public event Action<Vector2, float> OnDangKeoNgam;
        public event Action<Vector2, float> OnThaNemTheoNgam;
        public event Action OnHuyKeoNgam;

        private int _pointerId = int.MinValue;
        private Vector2 _viTriNhanBanDau;
        private Vector2 _huongKeoCuoi = Vector2.up;
        private float _tiLeLucCuoi;
        private bool _dangKeoNgam;
        private bool _coTheNem = true;
        private Vector3 _scaleGoc = Vector3.one;
        private Color _mauNenGoc = Color.white;

        public bool DangKeoNgam => _dangKeoNgam;
        public bool CoTheNem => _coTheNem;

        private void Awake()
        {
            _scaleGoc = transform.localScale;
            if (anhNen == null)
                anhNen = GetComponent<UnityEngine.UI.Image>();
            if (anhNen != null)
                _mauNenGoc = anhNen.color;
        }

        public void CauHinh(UnityEngine.UI.Image nen, TextMeshProUGUI nhanTrangThai)
        {
            anhNen = nen;
            textTrangThai = nhanTrangThai;
            if (anhNen != null)
                _mauNenGoc = anhNen.color;
        }

        public void DatTrangThaiSanSang(bool sanSang)
        {
            _coTheNem = sanSang;
            if (!sanSang && _pointerId != int.MinValue)
                HuyThaoTac();
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!_coTheNem || _pointerId != int.MinValue)
                return;

            _pointerId = eventData.pointerId;
            _viTriNhanBanDau = eventData.position;
            _dangKeoNgam = false;
            _tiLeLucCuoi = 0f;
            _huongKeoCuoi = Vector2.up;

            transform.localScale = _scaleGoc * 0.94f;
            if (anhNen != null)
                anhNen.color = new Color(1f, 0.82f, 0.72f, 1f);
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId || !_coTheNem)
                return;

            Vector2 delta = eventData.position - _viTriNhanBanDau;
            float dist = delta.magnitude;

            if (!_dangKeoNgam && dist >= nguongBatDauKeoPx)
            {
                _dangKeoNgam = true;
                if (anhNen != null)
                    anhNen.color = new Color(0.65f, 0.95f, 1f, 1f);
                if (textTrangThai != null)
                    textTrangThai.text = "THẢ";
            }

            if (_dangKeoNgam)
            {
                if (dist > 1f)
                    _huongKeoCuoi = delta / dist;
                _tiLeLucCuoi = Mathf.Clamp01((dist - nguongBatDauKeoPx) / Mathf.Max(10f, banKinhKeoToiDaPx - nguongBatDauKeoPx));
                OnDangKeoNgam?.Invoke(_huongKeoCuoi, _tiLeLucCuoi);
            }
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != _pointerId)
                return;

            bool daKeo = _dangKeoNgam;
            Vector2 huong = _huongKeoCuoi;
            float luc = _tiLeLucCuoi;
            bool hopLe = _coTheNem;

            DatLaiHienThiNut();

            if (!hopLe)
                return;

            if (daKeo)
                OnThaNemTheoNgam?.Invoke(huong, luc);
            else
                OnBamNemNhanh?.Invoke();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && _pointerId != int.MinValue)
                HuyThaoTac();
        }

        private void OnDisable()
        {
            HuyThaoTac();
        }

        public void HuyThaoTac()
        {
            bool canBaoHuy = _dangKeoNgam;
            DatLaiHienThiNut();
            if (canBaoHuy)
                OnHuyKeoNgam?.Invoke();
        }

        private void DatLaiHienThiNut()
        {
            _pointerId = int.MinValue;
            _dangKeoNgam = false;
            _tiLeLucCuoi = 0f;
            transform.localScale = _scaleGoc;
            if (anhNen != null)
                anhNen.color = _mauNenGoc;
            if (textTrangThai != null && _coTheNem)
                textTrangThai.text = "BOM";
        }
    }
}
