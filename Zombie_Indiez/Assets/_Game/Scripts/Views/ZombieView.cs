using UnityEngine;

namespace ZombieWar.Views
{
    /// <summary>
    /// [MVC - VIEW] Chịu trách nhiệm hiển thị của Zombie:
    /// Animator (1D Blend Tree chạy + Layer 1 vươn tay/vồ), nháy sáng trúng đạn và Shader Dissolve qua MaterialPropertyBlock.
    /// </summary>
    public class ZombieView : MonoBehaviour
    {
        private Animator _animator;
        private Renderer[] _danhSachRenderer;
        private MaterialPropertyBlock _mpb;
        private float _giaTriNhayTrungDan;

        private static readonly int SpeedHash = Animator.StringToHash("Speed");
        private static readonly int AttackHash = Animator.StringToHash("Attack");
        private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");
        private static readonly int DissolveId = Shader.PropertyToID("_DissolveAmount");

        private void Awake()
        {
            _animator = GetComponentInChildren<Animator>();
            _danhSachRenderer = GetComponentsInChildren<Renderer>(true);
            _mpb = new MaterialPropertyBlock();
            ApDungThuocTinhShader(0f, 0f);
        }

        public void CapNhatNhayTrungDan(bool isDead)
        {
            if (_giaTriNhayTrungDan <= 0f) return;

            _giaTriNhayTrungDan = Mathf.Max(0f, _giaTriNhayTrungDan - Time.deltaTime * 7.5f);
            if (!isDead)
                ApDungThuocTinhShader(_giaTriNhayTrungDan, 0f);
        }

        public void CapNhatTocDoChay(float tiLeTocDo)
        {
            if (_animator == null) return;
            _animator.SetFloat(SpeedHash, tiLeTocDo, 0.12f, Time.deltaTime);
        }

        public void KichHoatTanCong()
        {
            if (_animator != null)
                _animator.SetTrigger(AttackHash);
        }

        public void KichHoatNhayTrungDan()
        {
            _giaTriNhayTrungDan = 1f;
            ApDungThuocTinhShader(1f, 0f);
        }

        public void DatTocDoAnimator(float tocDo)
        {
            if (_animator != null)
                _animator.speed = tocDo;
        }

        public void ApDungThuocTinhShader(float mucNhay, float mucTanBien)
        {
            if (_danhSachRenderer == null || _mpb == null) return;
            for (int i = 0; i < _danhSachRenderer.Length; i++)
            {
                var r = _danhSachRenderer[i];
                if (r == null) continue;
                r.GetPropertyBlock(_mpb);
                _mpb.SetFloat(HitFlashId, mucNhay);
                _mpb.SetFloat(DissolveId, mucTanBien);
                r.SetPropertyBlock(_mpb);
            }
        }
    }
}
