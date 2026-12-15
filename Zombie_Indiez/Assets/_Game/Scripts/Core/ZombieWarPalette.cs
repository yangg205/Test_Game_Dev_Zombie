using UnityEngine;

namespace ZombieWar
{
    /// <summary>
    /// Single source of truth for Zombie War's dusk-lit tactical military art bible.
    /// Every material, light, particle, and UI element reads from this palette.
    /// </summary>
    public static class ZombieWarPalette
    {
        // Environment & Lighting (warm dusty military concrete harmonizing with Military_Free sandbags/Hummer)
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

        // Weapons & Combat Accents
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

        // Tactical UI Palette
        public static readonly Color PanelBg          = new Color(0.067f, 0.086f, 0.118f, 0.86f); // #11161E
        public static readonly Color PanelBgLight     = new Color(0.118f, 0.153f, 0.204f, 0.92f); // #1E2734
        public static readonly Color PanelBorder      = new Color(0.290f, 0.365f, 0.451f, 0.75f); // #4A5D73
        public static readonly Color TextPrimary      = Hex("#F1F5F9");
        public static readonly Color TextSecondary    = Hex("#94A3B8");
        public static readonly Color AccentAmber      = Hex("#F59E0B");
        public static readonly Color AccentCyan       = Hex("#38BDF8");
        public static readonly Color HealthGreen      = Hex("#22C55E");
        public static readonly Color HealthWarn       = Hex("#F59E0B");
        public static readonly Color DangerRed        = Hex("#EF4444");
        public static readonly Color DamageVignette   = new Color(0.86f, 0.12f, 0.12f, 0.55f);
        public static readonly Color JoystickRing     = new Color(0.94f, 0.96f, 0.98f, 0.30f);
        public static readonly Color JoystickKnob     = new Color(0.96f, 0.62f, 0.04f, 0.88f);

        public static Color Hex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;
        }
    }
}
