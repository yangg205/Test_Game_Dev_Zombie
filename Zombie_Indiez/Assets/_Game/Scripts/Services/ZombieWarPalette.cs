using UnityEngine;

namespace ZombieWar.Services
{
    /// <summary>
    /// Bảng màu tập trung (Single Source of Truth) cho toàn bộ ánh sáng hoàng hôn, vật liệu, VFX HDR và UI Stone.
    /// </summary>
    public static class ZombieWarPalette
    {
        // Môi trường & Ánh sáng hoàng hôn (Hòa hợp với bộ Military_Free & phong cách 13+ ma mị ấm áp)
        public static readonly Color GroundAsphalt    = Hex("#685E52");
        public static readonly Color GroundConcrete   = Hex("#7D7466");
        public static readonly Color RampSteel        = Hex("#59636B");
        public static readonly Color FortOlive        = Hex("#485042");
        public static readonly Color PerimeterDark    = Hex("#313734");
        public static readonly Color DuskKeyLight     = Hex("#FFE2BA");
        public static readonly Color AmbientSky       = Hex("#6B86A6");
        public static readonly Color AmbientEquator   = Hex("#7D756A");
        public static readonly Color AmbientGround    = Hex("#4A4036");
        public static readonly Color DuskFog          = Hex("#353F4C");
        public static readonly Color SkyZenith        = Hex("#233044");
        public static readonly Color SkyHorizon       = Hex("#745F50");
        public static readonly Color CampLampWarm     = Hex("#FFC278");
        public static readonly Color SpookyLampTeal   = Hex("#5EEAD4");

        // Bảng màu địa hình tự nhiên (Terrain đa lớp đồng bộ hoàng hôn)
        public static readonly Color TerrainDirtBase    = Hex("#73614D");
        public static readonly Color TerrainDirtDark    = Hex("#524538");
        public static readonly Color TerrainRoadAsphalt = Hex("#4B4A48");
        public static readonly Color TerrainDryGrass    = Hex("#5A6241");
        public static readonly Color TerrainCanyonRock  = Hex("#5C544C");
        public static readonly Color TerrainAncientStone= Hex("#68645B");
        public static readonly Color FireFlameHDR       = new Color(3.0f, 1.15f, 0.20f, 1f);
        public static readonly Color FireEmberHDR       = new Color(2.4f, 0.45f, 0.08f, 1f);
        public static readonly Color BeaconAmberHDR     = new Color(3.2f, 1.55f, 0.25f, 1f);
        public static readonly Color LanternTealHDR     = new Color(0.35f, 2.35f, 2.05f, 1f);

        // Vũ khí & Hiệu ứng chiến đấu HDR
        public static readonly Color GunMetalDark     = Hex("#24292F");
        public static readonly Color GunPolymerOlive  = Hex("#444D3D");
        public static readonly Color GunAccentSteel   = Hex("#68737E");
        public static readonly Color MuzzleAmberHDR   = new Color(2.6f, 1.15f, 0.22f, 1f);
        public static readonly Color TracerGoldHDR    = new Color(2.5f, 1.55f, 0.35f, 1f);
        public static readonly Color ExplosionCoreHDR = new Color(2.3f, 0.55f, 0.08f, 1f);
        public static readonly Color SmokeDark        = Hex("#2A2C30");
        public static readonly Color BloodCrimson     = Hex("#B91C1C");
        public static readonly Color DissolveEdgeHDR  = new Color(3.6f, 0.92f, 0.18f, 1f);
        public static readonly Color HitFlashHDR      = new Color(2.6f, 0.55f, 0.30f, 1f);
        public static readonly Color GrenadeBody      = Hex("#3F5234");
        public static readonly Color GrenadeRingHDR   = new Color(2.8f, 0.35f, 0.20f, 1f);

        // Giao diện Bloodlines - Dark UI (Đen Obsidian #111111, Đỏ Máu #A90D01/#DA0000, Xám Tro #373737/#666666, Trắng Ngà #D2D2D2)
        public static readonly Color BloodMainRed     = Hex("#A90D01");
        public static readonly Color BloodHoverRed    = Hex("#DA0000");
        public static readonly Color BloodBlack       = Hex("#111111");
        public static readonly Color BloodGreyDark    = Hex("#373737");
        public static readonly Color BloodGreyLight   = Hex("#666666");
        public static readonly Color BloodWhite       = Hex("#D2D2D2");

        public static readonly Color PanelBg          = new Color(0.067f, 0.067f, 0.067f, 0.90f);
        public static readonly Color PanelBgLight     = new Color(0.145f, 0.145f, 0.145f, 0.92f);
        public static readonly Color PanelBorder      = new Color(0.663f, 0.051f, 0.004f, 0.72f);
        public static readonly Color ControlFill      = new Color(0.067f, 0.067f, 0.067f, 0.88f);
        public static readonly Color ControlActive    = new Color(0.855f, 0.000f, 0.000f, 0.35f);
        public static readonly Color ControlBorder    = new Color(0.824f, 0.824f, 0.824f, 0.55f);
        public static readonly Color FireAccentBg     = new Color(0.95f, 0.95f, 0.95f, 0.96f);
        public static readonly Color FireAccentRing   = Hex("#DA0000");
        public static readonly Color StaminaFill      = Hex("#B8B2AC");
        public static readonly Color StaminaActive    = Hex("#E5B85B");
        public static readonly Color MedkitWhite      = Hex("#E6E1DC");
        public static readonly Color MedkitCrossRed   = Hex("#DA0000");
        public static readonly Color HealVignette     = new Color(0.16f, 0.78f, 0.42f, 0.32f);
        public static readonly Color StoneTintDark    = new Color(0.76f, 0.78f, 0.80f, 0.96f);
        public static readonly Color StoneTintMoss    = new Color(0.86f, 0.94f, 0.84f, 0.98f);
        public static readonly Color StoneTintAmber   = new Color(1.00f, 0.86f, 0.62f, 1.00f);
        public static readonly Color TextPrimary      = Hex("#EAE5E0");
        public static readonly Color TextSecondary    = Hex("#9E9893");
        public static readonly Color AccentAmber      = Hex("#D9A441");
        public static readonly Color AccentCyan       = Hex("#8C8782");
        public static readonly Color HealthGreen      = Hex("#22C55E");
        public static readonly Color HealthWarn       = Hex("#E59A3C");
        public static readonly Color DangerRed        = Hex("#DA0000");
        public static readonly Color DamageVignette   = new Color(0.78f, 0.05f, 0.03f, 0.54f);
        public static readonly Color JoystickRing     = new Color(0.92f, 0.92f, 0.92f, 0.86f);
        public static readonly Color JoystickKnob     = new Color(0.96f, 0.96f, 0.96f, 0.95f);

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
        }
    }
}
