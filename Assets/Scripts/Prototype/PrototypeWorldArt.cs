using UnityEngine;

namespace ForestGunPrototype
{
    internal static class PrototypeWorldArt
    {
        public static Sprite Load(string asset) => Resources.Load<Sprite>("ForestWorld/" + asset);

        public static GameObject Place(string asset, Transform parent, Vector2 position, int order,
            Vector2? size = null, Color? tint = null)
        {
            var sprite = Load(asset);
            if (sprite == null) return null;
            return PrototypeScenery.SpriteObject(asset, parent, sprite, position, size ?? (Vector2)sprite.bounds.size,
                tint ?? Color.white, order);
        }

        public static SpriteRenderer Fit(GameObject block, string asset, Color? tint = null) =>
            Fit(block.GetComponent<SpriteRenderer>(), asset, tint);

        public static SpriteRenderer Fit(SpriteRenderer renderer, string asset, Color? tint = null)
        {
            var sprite = Load(asset);
            if (sprite == null) return renderer;
            // Fit a one-unit child to the existing block so animation and physics keep the same root dimensions.
            var visual = PrototypeScenery.SpriteObject(asset, renderer.transform, sprite, Vector2.zero,
                Vector2.one, tint ?? Color.white, renderer.sortingOrder).GetComponent<SpriteRenderer>();
            visual.sortingLayerID = renderer.sortingLayerID;
            renderer.enabled = false;
            return visual;
        }
    }
}
