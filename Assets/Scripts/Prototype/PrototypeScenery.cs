using System.Collections.Generic;
using UnityEngine;

namespace ForestGunPrototype
{
    // Decorative sprites never carry colliders; terrain and combat keep their original dimensions.
    [DefaultExecutionOrder(50)]
    public sealed class PrototypeScenery : MonoBehaviour
    {
        const float PixelsPerUnit = 24f;
        const float BackgroundBottom = -3.5f;
        const float UndergrowthBottom = -2.15f;

        sealed class Layer
        {
            public Transform Root;
            public Transform[] Tiles;
            public Vector2 Follow;
            public float Width;
            public float Drift;
            public int CenterTile = int.MinValue;
        }

        struct LightMote { public Transform root; public SpriteRenderer renderer; public Vector3 origin; public float phase; }
        readonly List<Layer> layers = new List<Layer>();
        readonly List<LightMote> motes = new List<LightMote>();
        static Sprite motePixel;
        Camera sceneCamera;

        static Color Hex(string value) { ColorUtility.TryParseHtmlString(value, out var c); return c; }
        public static GameObject SpriteObject(string name,Transform parent,Sprite sprite,Vector2 position,Vector2 size,Color color,int order)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=position;
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=sprite;sr.color=color;sr.sortingOrder=order;
            go.transform.localScale=new Vector3(size.x/sprite.bounds.size.x,size.y/sprite.bounds.size.y,1);
            return go;
        }
        public static void Build()
        {
            var root = new GameObject("Moonlit forest scenery");
            var scenery = root.AddComponent<PrototypeScenery>();
            scenery.sceneCamera = Camera.main;
            scenery.Populate();
        }

        void AddLayer(string asset, int order, Vector2 follow, float bottom = BackgroundBottom, float drift = 0)
        {
            var sprite = Resources.Load<Sprite>("MoonlitForest/" + asset);
            if (sprite == null)
            {
                Debug.LogError("Missing moonlit forest sprite: " + asset, this);
                return;
            }

            var root = new GameObject(asset).transform;
            root.SetParent(transform, false);
            Vector2 size = sprite.bounds.size;
            var layer = new Layer { Root = root, Tiles = new Transform[3], Follow = follow, Width = size.x, Drift = drift };
            for (int i = 0; i < layer.Tiles.Length; i++)
                layer.Tiles[i] = SpriteObject(asset, root, sprite, new Vector2(0, bottom + size.y * .5f), size, Color.white, order).transform;
            layers.Add(layer);
        }

        void Populate()
        {
            AddLayer("Sky", -90, new Vector2(.88f, .82f));
            AddLayer("Clouds", -89, new Vector2(.80f, .75f), drift: .09f);
            AddLayer("Ridge", -83, new Vector2(.65f, .55f));
            AddLayer("DistantTrees", -75, new Vector2(.38f, .31f));
            AddLayer("NearTrees", -65, new Vector2(.12f, .13f));
            AddLayer("Undergrowth", -4, Vector2.zero, UndergrowthBottom);

            if (motePixel == null)
                motePixel = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * .5f, PixelsPerUnit);
            var random = new System.Random(417);
            for (int i = 0; i < 65; i++)
            {
                var origin = new Vector2(-8 + i * 2.7f, .5f + (float)random.NextDouble() * 5);
                var mote = SpriteObject("Firefly", transform, motePixel, origin, Vector2.one / PixelsPerUnit, Hex("#C9D287"), -2);
                motes.Add(new LightMote
                {
                    root = mote.transform,
                    renderer = mote.GetComponent<SpriteRenderer>(),
                    origin = origin,
                    phase = i * 2.17f
                });
            }
            LateUpdate();
        }
        static float Snap(float position) => Mathf.Round(position * PixelsPerUnit) / PixelsPerUnit;

        void LateUpdate()
        {
            if (sceneCamera == null) return;
            Vector3 camera = sceneCamera.transform.position;
            float time = Time.time;
            foreach (var layer in layers)
            {
                float x = Snap(camera.x * (layer.Follow.x - 1) + time * layer.Drift);
                float y = Snap(camera.y * (layer.Follow.y - 1));
                layer.Root.localPosition = new Vector3(camera.x + x, camera.y + y);

                // The neighboring strips cover both sides of a crossing without moving the art itself.
                int center = Mathf.FloorToInt(-x / layer.Width);
                if (center == layer.CenterTile) continue;
                layer.CenterTile = center;
                for (int i = 0; i < layer.Tiles.Length; i++)
                {
                    Transform tile = layer.Tiles[i];
                    tile.localPosition = new Vector3((center + i - .5f) * layer.Width, tile.localPosition.y);
                }
            }

            foreach (var mote in motes)
            {
                float x = Snap(mote.origin.x - camera.x + Mathf.Sin(time * .35f + mote.phase) * .35f);
                float y = Snap(mote.origin.y - camera.y + Mathf.Sin(time * .6f + mote.phase) * .2f);
                mote.root.localPosition = new Vector3(camera.x + x, camera.y + y);
                var color = mote.renderer.color;
                color.a = .36f + .31f * Mathf.Sin(time * 1.1f + mote.phase);
                mote.renderer.color = color;
            }
        }
    }
}
