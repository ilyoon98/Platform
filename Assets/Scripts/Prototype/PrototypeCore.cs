using System;
using System.Collections.Generic;
using UnityEngine;

namespace ForestGunPrototype
{
    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(float amount, Vector2 hitDirection);
    }

    [Serializable]
    public struct PlayerSnapshot
    {
        public bool valid;
        public Vector2 checkpointPosition;
        public bool[] unlockedWeapons;
        public int[] ammunition;
        public int activeWeapon;
    }

    public static class PrototypeSession
    {
        public static PlayerSnapshot Snapshot;

        public static void Clear()
        {
            Snapshot = default(PlayerSnapshot);
        }
    }

    public static class PrototypeArt
    {
        private static Sprite squareSprite;
        private static readonly Dictionary<string, Sprite> CircleSprites = new Dictionary<string, Sprite>();

        public static Sprite Square
        {
            get
            {
                if (squareSprite == null)
                {
                    Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    texture.name = "Prototype Square";
                    texture.filterMode = FilterMode.Point;
                    texture.SetPixel(0, 0, Color.white);
                    texture.Apply(false, true);
                    squareSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
                    squareSprite.name = "Prototype Square";
                }

                return squareSprite;
            }
        }

        public static Sprite Circle(int resolution = 16)
        {
            string key = resolution.ToString();
            Sprite cached;
            if (CircleSprites.TryGetValue(key, out cached))
            {
                return cached;
            }

            Texture2D texture = new Texture2D(resolution, resolution, TextureFormat.RGBA32, false);
            texture.name = "Prototype Circle " + resolution;
            texture.filterMode = FilterMode.Point;
            float radius = (resolution - 1) * 0.5f;
            for (int y = 0; y < resolution; y++)
            {
                for (int x = 0; x < resolution; x++)
                {
                    float dx = x - radius;
                    float dy = y - radius;
                    texture.SetPixel(x, y, dx * dx + dy * dy <= radius * radius ? Color.white : Color.clear);
                }
            }

            texture.Apply(false, true);
            cached = Sprite.Create(texture, new Rect(0, 0, resolution, resolution), new Vector2(0.5f, 0.5f), resolution);
            cached.name = texture.name;
            CircleSprites[key] = cached;
            return cached;
        }

        public static GameObject Block(
            string name,
            Transform parent,
            Vector2 position,
            Vector2 size,
            Color color,
            int sortingOrder = 0,
            bool collider = false)
        {
            GameObject block = new GameObject(name);
            if (parent != null)
            {
                block.transform.SetParent(parent, false);
                block.transform.localPosition = position;
            }
            else
            {
                block.transform.position = position;
            }
            block.transform.localScale = new Vector3(size.x, size.y, 1f);
            SpriteRenderer renderer = block.AddComponent<SpriteRenderer>();
            renderer.sprite = Square;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            if (collider)
            {
                block.AddComponent<BoxCollider2D>();
            }

            return block;
        }

        public static GameObject Dot(
            string name,
            Transform parent,
            Vector2 position,
            Vector2 size,
            Color color,
            int sortingOrder = 0)
        {
            GameObject dot = new GameObject(name);
            if (parent != null)
            {
                dot.transform.SetParent(parent, false);
                dot.transform.localPosition = position;
            }
            else
            {
                dot.transform.position = position;
            }
            dot.transform.localScale = new Vector3(size.x, size.y, 1f);
            SpriteRenderer renderer = dot.AddComponent<SpriteRenderer>();
            renderer.sprite = Circle();
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return dot;
        }
    }
}
