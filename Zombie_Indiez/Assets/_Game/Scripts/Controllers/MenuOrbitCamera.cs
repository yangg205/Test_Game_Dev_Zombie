using UnityEngine;
using Unity.Cinemachine;

namespace ZombieWar.Controllers
{
    /// <summary>
    /// [MVC - CONTROLLER CAMERA] Quay camera 3D mượt quanh tiền đồn khi đang ở màn hình Menu chính,
    /// sau đó chuyển cảnh mượt qua CinemachineBrain về góc nhìn Top-Down khi bắt đầu chiến đấu.
    /// </summary>
    public class MenuOrbitCamera : MonoBehaviour
    {
        [Header("Cấu hình Camera xoay Menu")]
        [Tooltip("CinemachineCamera dùng riêng cho màn hình Menu")]
        [SerializeField] private CinemachineCamera menuCinemachineCam;

        [Tooltip("Tâm xoay camera (thường là vị trí nhân vật hoặc trung tâm căn cứ)")]
        [SerializeField] private Transform tamQuay;

        [Tooltip("Khoảng cách từ tâm ra camera Menu (mét)")]
        [SerializeField] private float banKinhQuay = 14.5f;

        [Tooltip("Độ cao của camera Menu (mét)")]
        [SerializeField] private float chieuCaoQuay = 8.2f;

        [Tooltip("Tốc độ xoay vòng chậm tạo cảm giác điện ảnh (độ/giây)")]
        [SerializeField] private float tocDoQuay = 9.5f;

        private bool _dangCheDoMenu = true;
        private float _gocHienTai = -35f;

        public void CauHinh(CinemachineCamera camMenu, Transform tam, float banKinh = 14.5f, float chieuCao = 8.2f)
        {
            menuCinemachineCam = camMenu;
            tamQuay = tam;
            banKinhQuay = banKinh;
            chieuCaoQuay = chieuCao;
        }

        public void DatCheDoMenu(bool batMenu)
        {
            _dangCheDoMenu = batMenu;
            if (menuCinemachineCam != null)
                menuCinemachineCam.Priority.Value = batMenu ? 20 : 0;
        }

        private void LateUpdate()
        {
            if (!_dangCheDoMenu || menuCinemachineCam == null)
                return;

            _gocHienTai += tocDoQuay * Time.unscaledDeltaTime;
            float rad = _gocHienTai * Mathf.Deg2Rad;

            Vector3 tam = tamQuay != null ? tamQuay.position : Vector3.zero;
            Vector3 offset = new Vector3(Mathf.Sin(rad) * banKinhQuay, chieuCaoQuay, Mathf.Cos(rad) * banKinhQuay);

            menuCinemachineCam.transform.position = tam + offset;
            menuCinemachineCam.transform.LookAt(tam + Vector3.up * 1.1f);
        }
    }
}
