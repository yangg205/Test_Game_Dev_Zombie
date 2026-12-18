using System.Collections;
using UnityEngine;
using UnityEngine.Pool;

namespace ZombieWar.Services
{
    /// <summary>
    /// Quản lý hiệu ứng hạt (VFX) & tia đạn theo cơ chế Object Pool giúp giảm rác bộ nhớ trên Mobile.
    /// </summary>
    public class PooledVFXManager : MonoBehaviour
    {
        public static PooledVFXManager Instance { get; private set; }

        [Header("Danh sách Prefab hiệu ứng")]
        [Tooltip("Hiệu ứng tia lửa đầu nòng súng")]
        [SerializeField] private ParticleSystem prefabTiaLuaSung;
        [Tooltip("Hiệu ứng tia lửa khi đạn găm vào tường/đất")]
        [SerializeField] private ParticleSystem prefabDanTrungVatCan;
        [Tooltip("Hiệu ứng tia máu phụt khi zombie trúng đạn")]
        [SerializeField] private ParticleSystem prefabMauZombie;
        [Tooltip("Hiệu ứng vụ nổ lớn của quả bom")]
        [SerializeField] private ParticleSystem prefabVuNoBom;
        [Tooltip("Hiệu ứng hồi máu khi nhặt hộp cấp cứu")]
        [SerializeField] private ParticleSystem prefabHoiMau;
        [Tooltip("Vật liệu dùng cho tia đường đạn bay (Bullet Tracer)")]
        [SerializeField] private Material vatLieuTiaDan;

        private ObjectPool<ParticleSystem> _poolTiaLua;
        private ObjectPool<ParticleSystem> _poolVaCham;
        private ObjectPool<ParticleSystem> _poolMau;
        private ObjectPool<ParticleSystem> _poolNoBom;
        private ObjectPool<ParticleSystem> _poolHoiMau;
        private ObjectPool<LineRenderer> _poolTiaDan;
        private Material _vatLieuTiaDanRuntime;

        public int TongSoHatTrongPool { get; private set; }

        private void Awake()
        {
            Instance = this;
            KhoiTaoCacPool();
        }

        public void DonDepTruocKhiChuyenScene()
        {
            StopAllCoroutines();
            _poolTiaLua?.Clear();
            _poolVaCham?.Clear();
            _poolMau?.Clear();
            _poolNoBom?.Clear();
            _poolHoiMau?.Clear();
            _poolTiaDan?.Clear();
        }

        private void OnDestroy()
        {
            DonDepTruocKhiChuyenScene();
            if (_vatLieuTiaDanRuntime != null)
            {
                Destroy(_vatLieuTiaDanRuntime);
                _vatLieuTiaDanRuntime = null;
            }
            if (Instance == this)
                Instance = null;
        }

        public void GanPrefabVFX(
            ParticleSystem tiaLua,
            ParticleSystem vaCham,
            ParticleSystem mau,
            ParticleSystem noBom,
            Material vatLieuTia,
            ParticleSystem hoiMau = null)
        {
            prefabTiaLuaSung = tiaLua;
            prefabDanTrungVatCan = vaCham;
            prefabMauZombie = mau;
            prefabVuNoBom = noBom;
            vatLieuTiaDan = vatLieuTia;
            prefabHoiMau = hoiMau;
        }

        private void KhoiTaoCacPool()
        {
            _poolTiaLua = TaoPoolHat(prefabTiaLuaSung, 8, 24);
            _poolVaCham = TaoPoolHat(prefabDanTrungVatCan, 12, 32);
            _poolMau    = TaoPoolHat(prefabMauZombie, 16, 40);
            _poolNoBom  = TaoPoolHat(prefabVuNoBom, 3, 8);
            _poolHoiMau = TaoPoolHat(prefabHoiMau, 4, 10);

            _poolTiaDan = new ObjectPool<LineRenderer>(
                createFunc: () =>
                {
                    var go = new GameObject("TiaDan_Pool");
                    go.transform.SetParent(transform, false);
                    var lr = go.AddComponent<LineRenderer>();
                    lr.positionCount = 2;
                    lr.startWidth = 0.055f;
                    lr.endWidth = 0.015f;
                    lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    lr.receiveShadows = false;
                    if (vatLieuTiaDan != null)
                    {
                        lr.sharedMaterial = vatLieuTiaDan;
                    }
                    else
                    {
                        if (_vatLieuTiaDanRuntime == null)
                        {
                            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                            if (sh != null)
                                _vatLieuTiaDanRuntime = new Material(sh);
                        }
                        if (_vatLieuTiaDanRuntime != null)
                            lr.sharedMaterial = _vatLieuTiaDanRuntime;
                    }
                    lr.startColor = ZombieWarPalette.TracerGoldHDR;
                    lr.endColor = new Color(1f, 0.55f, 0.1f, 0f);
                    go.SetActive(false);
                    return lr;
                },
                actionOnGet: lr => lr.gameObject.SetActive(true),
                actionOnRelease: lr => lr.gameObject.SetActive(false),
                actionOnDestroy: lr => { if (lr != null) Destroy(lr.gameObject); },
                collectionCheck: false,
                defaultCapacity: 12,
                maxSize: 32);
        }

        private ObjectPool<ParticleSystem> TaoPoolHat(ParticleSystem prefab, int sucChuaMacDinh, int toiDa)
        {
            if (prefab == null) return null;
            return new ObjectPool<ParticleSystem>(
                createFunc: () =>
                {
                    var ps = Instantiate(prefab, transform);
                    ps.gameObject.SetActive(false);
                    TongSoHatTrongPool++;
                    return ps;
                },
                actionOnGet: ps =>
                {
                    ps.gameObject.SetActive(true);
                    ps.Clear(true);
                },
                actionOnRelease: ps =>
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.gameObject.SetActive(false);
                },
                actionOnDestroy: ps => { if (ps != null) Destroy(ps.gameObject); },
                collectionCheck: false,
                defaultCapacity: sucChuaMacDinh,
                maxSize: toiDa);
        }

        public void HienThiTiaLuaSung(Vector3 viTri, Quaternion huong, float tiLe = 1f)
        {
            LayTuPool(_poolTiaLua, viTri, huong, tiLe, 0.35f);
        }

        public void HienThiDanTrungVatCan(Vector3 viTri, Vector3 phapTuyen)
        {
            Quaternion rot = phapTuyen.sqrMagnitude > 0.001f ? Quaternion.LookRotation(phapTuyen) : Quaternion.identity;
            LayTuPool(_poolVaCham, viTri, rot, 1f, 0.55f);
        }

        public void HienThiMauZombie(Vector3 viTri, Vector3 huongPhut, float tiLe = 1f)
        {
            Quaternion rot = huongPhut.sqrMagnitude > 0.001f ? Quaternion.LookRotation(huongPhut.normalized) : Quaternion.identity;
            LayTuPool(_poolMau, viTri, rot, Mathf.Max(0.4f, tiLe), 0.75f);
        }

        public void HienThiHoiMau(Vector3 viTri)
        {
            LayTuPool(_poolHoiMau, viTri, Quaternion.identity, 1f, 0.95f);
        }

        public void HienThiVuNoBom(Vector3 viTri, float tiLe = 1f)
        {
            LayTuPool(_poolNoBom, viTri, Quaternion.identity, tiLe, 1.8f);
        }

        public void HienThiTiaDan(Vector3 diemDau, Vector3 diemCuoi, float doRong = 0.055f)
        {
            if (_poolTiaDan == null) return;
            var lr = _poolTiaDan.Get();
            lr.startWidth = doRong;
            lr.endWidth = doRong * 0.25f;
            lr.SetPosition(0, diemDau);
            lr.SetPosition(1, diemCuoi);
            StartCoroutine(TraTiaDanSau(lr, 0.055f));
        }

        private void LayTuPool(ObjectPool<ParticleSystem> pool, Vector3 viTri, Quaternion huong, float tiLe, float thoiGian)
        {
            if (pool == null) return;
            var ps = pool.Get();
            ps.transform.SetPositionAndRotation(viTri, huong);
            ps.transform.localScale = Vector3.one * tiLe;
            ps.Play(true);
            StartCoroutine(TraHatSau(pool, ps, thoiGian));
        }

        private IEnumerator TraHatSau(ObjectPool<ParticleSystem> pool, ParticleSystem ps, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (ps != null && pool != null)
                pool.Release(ps);
        }

        private IEnumerator TraTiaDanSau(LineRenderer lr, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (lr != null && _poolTiaDan != null)
                _poolTiaDan.Release(lr);
        }
    }
}
