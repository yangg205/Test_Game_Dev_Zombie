using UnityEngine;

namespace ZombieWar.Views
{
    /// <summary>
    /// [MVC - VIEW] Tự động co giãn khung HUD theo vùng an toàn (Screen.safeArea) tránh tai thỏ/đục lỗ trên Mobile.
    /// Có lớp bảo vệ biên chống lỗi lệch HiDPI trong Unity Editor.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _khungRect;
        private Rect _vungAnToanCuoi;
        private Vector2Int _kichThuocManHinhCuoi;

        private void Awake()
        {
            _khungRect = GetComponent<RectTransform>();
            ApDungVungAnToan();
        }

        private void Update()
        {
            if (_vungAnToanCuoi != Screen.safeArea || _kichThuocManHinhCuoi.x != Screen.width || _kichThuocManHinhCuoi.y != Screen.height)
                ApDungVungAnToan();
        }

        public void ApDungVungAnToan()
        {
            if (_khungRect == null)
                _khungRect = GetComponent<RectTransform>();

            Rect vungAnToan = Screen.safeArea;
            int rong = Screen.width;
            int cao = Screen.height;
            _vungAnToanCuoi = vungAnToan;
            _kichThuocManHinhCuoi = new Vector2Int(rong, cao);

            if (rong <= 0 || cao <= 0)
                return;

            bool bienKhongHopLe = vungAnToan.width <= 0f || vungAnToan.height <= 0f
                               || vungAnToan.x < -1f || vungAnToan.y < -1f
                               || vungAnToan.xMax > rong + 2f || vungAnToan.yMax > cao + 2f;

            Vector2 anchorMin;
            Vector2 anchorMax;

            if (bienKhongHopLe)
            {
                anchorMin = Vector2.zero;
                anchorMax = Vector2.one;
            }
            else
            {
                anchorMin = new Vector2(Mathf.Clamp01(vungAnToan.xMin / rong), Mathf.Clamp01(vungAnToan.yMin / cao));
                anchorMax = new Vector2(Mathf.Clamp01(vungAnToan.xMax / rong), Mathf.Clamp01(vungAnToan.yMax / cao));
                if (anchorMax.x - anchorMin.x < 0.6f || anchorMax.y - anchorMin.y < 0.6f)
                {
                    anchorMin = Vector2.zero;
                    anchorMax = Vector2.one;
                }
            }

            _khungRect.anchorMin = anchorMin;
            _khungRect.anchorMax = anchorMax;
            _khungRect.offsetMin = Vector2.zero;
            _khungRect.offsetMax = Vector2.zero;
        }
    }
}
