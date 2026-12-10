using System.Collections.Generic;
using UnityEngine;

namespace ForestGunPrototype
{
    // References the imported packs directly, so the player build includes only the selected art.
    public sealed class PrototypeTheme : ScriptableObject
    {
        public Texture2D crest, medallion, slot, parchment;
        public Font displayFont;
        static PrototypeTheme current;
        public static PrototypeTheme Current => current != null ? current : current = Resources.Load<PrototypeTheme>("ForestCourierTheme");

        // Approved UI V01 palette, shared by IMGUI HUD and the Canvas weapon wheel.
        public static readonly Color Ink = new Color32(9, 27, 34, 255);
        public static readonly Color Surface = new Color32(16, 43, 50, 255);
        public static readonly Color Paper = new Color32(229, 238, 231, 255);
        public static readonly Color Gold = new Color32(227, 186, 115, 255);
        public static readonly Color Muted = new Color32(171, 193, 191, 255);
        public static readonly Color Line = new Color32(65, 97, 105, 255);
        public static readonly Color Recovery = new Color32(134, 197, 174, 255);
        public static readonly Color Danger = new Color32(239, 148, 127, 255);
        public static readonly Color Selected = new Color32(41, 67, 71, 255);
        static readonly Dictionary<int, Texture2D> icons = new Dictionary<int, Texture2D>();

        public static Font BodyFont() => Font.CreateDynamicFontFromOSFont(new[] { "Malgun Gothic", "맑은 고딕", "Arial" }, 18);
        public static Font HeadingFont() => Font.CreateDynamicFontFromOSFont(new[] { "Batang", "바탕", "Malgun Gothic", "Arial" }, 36);
        public static Font NumberFont() => Font.CreateDynamicFontFromOSFont(new[] { "Consolas", "Courier New", "Arial" }, 42);

        public static Texture2D WeaponIcon(int index)
        {
            if (icons.TryGetValue(index, out var icon)) return icon;
            var definitions = PrototypeCatalog.CreateDefinitions();
            if (index < 0 || index >= definitions.Count) return null;
            if(PrototypeCourierRigVisual.UsesSD&&index<4)
            {icon=PrototypeCourierRigArt.SD.Find(PrototypeCourierRigArt.WeaponId(index)).sprite.texture;icons[index]=icon;return icon;}
            var source = Resources.Load<Texture2D>("ForestCourierUI/" + definitions[index].id);
            if (source != null && source.isReadable)
            {
                // Preserve alpha and detail, raising dark weapon artwork for small HUD use.
                var pixels = source.GetPixels();
                for (int i = 0; i < pixels.Length; i++)
                {
                    float value = Mathf.Clamp01(.28f + pixels[i].grayscale * 1.05f);
                    pixels[i] = new Color(value, value, value, pixels[i].a);
                }
                icon = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                icon.SetPixels(pixels); icon.Apply(false, true);
            }
            else if (source != null) icon = source;
            else if (index == PrototypeCatalog.Melee)
            {
                icon = new Texture2D(80, 32, TextureFormat.RGBA32, false);
                var pixels = new Color[80 * 32];
                for (int y = 12; y < 20; y++) for (int x = 9; x < 29; x++) pixels[y * 80 + x] = Gold;
                for (int y = 9; y < 23; y++) for (int x = 27; x < 31; x++) pixels[y * 80 + x] = Paper;
                for (int y = 12; y < 21; y++) for (int x = 31; x < 73 - (20 - y); x++) pixels[y * 80 + x] = Paper;
                icon.SetPixels(pixels); icon.Apply(false, true);
            }
            if (icon != null && icon != source) { icon.name = "UI weapon " + definitions[index].id; icon.hideFlags = HideFlags.HideAndDontSave; icon.wrapMode = TextureWrapMode.Clamp; }
            icons[index] = icon;
            return icon;
        }
    }
}
