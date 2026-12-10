using System.Collections.Generic;
using UnityEngine;

namespace ForestGunPrototype
{
    public static class PrototypePlatformVisual
    {
        const string ArtPath = "ForestTerrain/";
        const float ControlFacePixels = 17;
        static readonly Dictionary<int, Sprite> GroundCuts = new Dictionary<int, Sprite>();

        public static void Ground(GameObject ground, float start, float end, float? signX = null)
        {
            var sprite = Resources.Load<Sprite>(ArtPath + "Ground");
            var parent = ground.transform.parent;
            if (sprite != null)
            {
                var group = new GameObject("Pixel ground").transform;
                group.SetParent(parent, false);
                float width = sprite.bounds.size.x;
                float bottom = ground.transform.localPosition.y - ground.transform.localScale.y * .5f;
                float y = bottom + sprite.bounds.size.y * .5f;
                for (float x = start; x < end; x += width)
                {
                    float span = Mathf.Min(width, end - x);
                    var strip = span < width ? CutGround(sprite, span) : sprite;
                    PrototypeScenery.SpriteObject("Moss and soil", group, strip, new Vector2(x + span * .5f, y),
                        new Vector2(span, sprite.bounds.size.y), Color.white, 0);
                }
                ground.GetComponent<SpriteRenderer>().enabled = false;
            }

            AddRouteSign(parent, signX ?? (start < 0 ? 6.2f : start + 4.5f));
        }

        static Sprite CutGround(Sprite source, float width)
        {
            int pixels = Mathf.Max(1, Mathf.RoundToInt(width * source.pixelsPerUnit));
            if (GroundCuts.TryGetValue(pixels, out var strip) && strip != null) return strip;
            var sourceRect = source.rect;
            var rect = new Rect(sourceRect.x, sourceRect.y, pixels, sourceRect.height);
            strip = Sprite.Create(source.texture, rect, Vector2.one * .5f, source.pixelsPerUnit, 0,
                SpriteMeshType.FullRect, Vector4.zero, false);
            GroundCuts[pixels] = strip;
            return strip;
        }

        public static void Ledge(GameObject block)
        {
            float width = block.transform.localScale.x;
            string asset = width <= 3.5f ? "Timber3" : width <= 4.5f ? "Timber4" : "Timber5";
            FitDeck(block, asset);
        }

        public static void LowBeam(GameObject block) => FitDeck(block, "LowBeam");
        public static void LiftDeck(GameObject block) => FitDeck(block, "LiftDeck");

        public static void LiftPost(GameObject block, bool mirrored)
        {
            var renderer = FitProp(block, "LiftPost");
            if (renderer != null) renderer.flipX = mirrored;
        }

        public static void LiftRoof(GameObject block) => FitProp(block, "LiftRoof");

        public static SpriteRenderer LiftControl(GameObject block, int floor)
        {
            var renderer = FitProp(block, floor < 0 ? "LiftControlCar" : floor == 0 ? "LiftControlDown" : "LiftControlUp");
            if (renderer != null)
            {
                // The extra pixels below the center of the panel form the mounting post.
                var sprite = renderer.sprite;
                float mount = (sprite.rect.height - ControlFacePixels) / sprite.pixelsPerUnit;
                renderer.transform.localPosition = Vector3.down * (mount * .5f / block.transform.localScale.y);
            }
            return renderer;
        }

        public static void LiftRail(Vector2 center, float height)
        {
            var sprite = Resources.Load<Sprite>(ArtPath + "LiftRail");
            if (sprite == null)
            {
                PrototypeArt.Block("Lift rail", null, center, new Vector2(.045f, height), new Color(.4f, .47f, .4f, .7f), 1);
                return;
            }
            PrototypeScenery.SpriteObject("Pixel lift rail", null, sprite, center,
                new Vector2(sprite.bounds.size.x, height), Color.white, 1);
        }

        static SpriteRenderer FitProp(GameObject block, string asset)
        {
            var sprite = Resources.Load<Sprite>(ArtPath + asset);
            if (sprite == null) return null;

            var original = block.GetComponent<SpriteRenderer>();
            Vector2 size = sprite.bounds.size;
            Vector3 scale = block.transform.localScale;
            var visual = PrototypeScenery.SpriteObject("Pixel " + asset, block.transform, sprite, Vector2.zero,
                new Vector2(size.x / scale.x, size.y / scale.y), Color.white, original.sortingOrder);
            original.enabled = false;
            return visual.GetComponent<SpriteRenderer>();
        }

        static void FitDeck(GameObject block, string asset)
        {
            var sprite = Resources.Load<Sprite>(ArtPath + asset);
            if (sprite == null) return;

            var original = block.GetComponent<SpriteRenderer>();
            var collider = block.GetComponent<BoxCollider2D>();
            PrototypeScenery.SpriteObject("Pixel " + asset, block.transform, sprite, collider.offset, collider.size,
                Color.white, original.sortingOrder);
            original.enabled = false;
        }

        static void AddRouteSign(Transform parent, float x)
        {
            var sprite = Resources.Load<Sprite>(ArtPath + "RouteSign");
            if (sprite == null) return;
            Vector2 size = sprite.bounds.size;
            PrototypeScenery.SpriteObject("Forest route sign", parent, sprite,
                new Vector2(x + size.x * .5f, size.y * .5f - .04f), size, Color.white, -1);
        }
    }
}
