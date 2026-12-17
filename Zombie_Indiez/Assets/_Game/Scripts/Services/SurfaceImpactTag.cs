using System.Collections.Generic;
using UnityEngine;

namespace ZombieWar.Services
{
    /// <summary>
    /// Phân loại vật liệu bề mặt vật cản để phát âm thanh va chạm đạn chính xác theo từng đồ vật.
    /// </summary>
    public enum LoaiBeMatVaCham
    {
        KhongXacDinh = 0,
        KimLoai = 1,
        Go = 2,
        BeTongDa = 3,
        DatCat = 4
    }

    /// <summary>
    /// Gắn lên các vật thể (xe tăng, thùng gỗ, hàng rào bê tông, bao cát...) để xác định âm thanh khi trúng đạn.
    /// </summary>
    public class SurfaceImpactTag : MonoBehaviour
    {
        public LoaiBeMatVaCham loaiBeMat = LoaiBeMatVaCham.BeTongDa;
    }

    /// <summary>
    /// Bộ phân loại vật liệu bề mặt O(1) (có bộ nhớ đệm theo InstanceID, 0 GC khi bắn đạn).
    /// Tự động nhận diện nếu vật thể có SurfaceImpactTag, TerrainCollider, hoặc theo tên vật thể / chất liệu.
    /// </summary>
    public static class SurfaceImpactClassifier
    {
        private static readonly Dictionary<EntityId, LoaiBeMatVaCham> Cache = new Dictionary<EntityId, LoaiBeMatVaCham>(256);

        public static void XoaCache()
        {
            Cache.Clear();
        }

        public static LoaiBeMatVaCham XacDinhBeMat(Collider col)
        {
            if (col == null) return LoaiBeMatVaCham.KhongXacDinh;

            EntityId id = col.GetEntityId();
            if (Cache.TryGetValue(id, out LoaiBeMatVaCham cached))
                return cached;

            LoaiBeMatVaCham ketQua = PhanTichCollider(col);
            Cache[id] = ketQua;
            return ketQua;
        }

        private static LoaiBeMatVaCham PhanTichCollider(Collider col)
        {
            // 1. Ưu tiên thẻ SurfaceImpactTag gắn trực tiếp trên object hoặc cha
            var tag = col.GetComponentInParent<SurfaceImpactTag>();
            if (tag != null && tag.loaiBeMat != LoaiBeMatVaCham.KhongXacDinh)
                return tag.loaiBeMat;

            // 2. Địa hình Terrain -> Đất / Cát
            if (col is TerrainCollider)
                return LoaiBeMatVaCham.DatCat;

            // 3. Phân tích theo tên GameObject & tên cha (hỗ trợ tất cả prefab quân sự / thiên nhiên trong dự án)
            string ten = col.gameObject.name.ToLowerInvariant();
            Transform p = col.transform.parent;
            if (p != null) ten += " " + p.name.ToLowerInvariant();
            if (p != null && p.parent != null) ten += " " + p.parent.name.ToLowerInvariant();

            LoaiBeMatVaCham theoTen = PhanLoaiTheoTuKhoa(ten);
            if (theoTen != LoaiBeMatVaCham.KhongXacDinh)
                return theoTen;

            // 4. Fallback kiểm tra tên Material của Renderer
            var rend = col.GetComponentInChildren<Renderer>();
            if (rend != null && rend.sharedMaterial != null)
            {
                LoaiBeMatVaCham theoMat = PhanLoaiTheoTuKhoa(rend.sharedMaterial.name.ToLowerInvariant());
                if (theoMat != LoaiBeMatVaCham.KhongXacDinh)
                    return theoMat;
            }

            return LoaiBeMatVaCham.KhongXacDinh;
        }

        public static LoaiBeMatVaCham PhanLoaiTheoTuKhoa(string text)
        {
            if (string.IsNullOrEmpty(text)) return LoaiBeMatVaCham.KhongXacDinh;

            // Kim loại: xe tăng, trực thăng, xe quân sự, thùng phuy, máy phát, súng máy, container, hàng rào thép, chông chống tăng
            if (text.Contains("tank") || text.Contains("helicopter") || text.Contains("heli") ||
                text.Contains("hummer") || text.Contains("barrel") || text.Contains("generator") ||
                text.Contains("machine_gun") || text.Contains("hedgehog") || text.Contains("mortar") ||
                text.Contains("blade") || text.Contains("door") || text.Contains("spotlight") ||
                text.Contains("lantern") || text.Contains("container") || text.Contains("metal") ||
                text.Contains("steel") || text.Contains("iron") || text.Contains("conditioner") ||
                text.Contains("protection") || text.Contains("radiostation") || text.Contains("shield") ||
                text.Contains("ramp") || text.Contains("thep") || text.Contains("sat"))
                return LoaiBeMatVaCham.KimLoai;

            // Gỗ: hòm đạn, bàn vũ khí, chòi canh gỗ, thông/cây, củi lửa
            if (text.Contains("box") || text.Contains("crate") || text.Contains("table") ||
                text.Contains("tower") || text.Contains("pine") || text.Contains("tree") ||
                text.Contains("firewood") || text.Contains("wood") || text.Contains("banvukhi") ||
                text.Contains("go"))
                return LoaiBeMatVaCham.Go;

            // Bê tông / Đá: rào bê tông, barrier đường, tảng đá, vách núi, tàn tích, sân đáp trực thăng, cầu đá
            if (text.Contains("concrete") || text.Contains("barrier") || text.Contains("rock") ||
                text.Contains("cliff") || text.Contains("ruin") || text.Contains("wall") ||
                text.Contains("arch") || text.Contains("road") || text.Contains("cobble") ||
                text.Contains("stone") || text.Contains("helipad") || text.Contains("sandap") ||
                text.Contains("betong") || text.Contains("tuong"))
                return LoaiBeMatVaCham.BeTongDa;

            // Đất / Cát / Bao cát / Lều vải / Lốp / Bụi cây
            if (text.Contains("terrain") || text.Contains("diahinh") || text.Contains("dirt") ||
                text.Contains("sand") || text.Contains("tent") || text.Contains("tire") ||
                text.Contains("grass") || text.Contains("bush") || text.Contains("cactus") ||
                text.Contains("dat"))
                return LoaiBeMatVaCham.DatCat;

            return LoaiBeMatVaCham.KhongXacDinh;
        }
    }
}
