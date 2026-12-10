using System.Collections.Generic;
using UnityEngine;

namespace ForestGunPrototype
{
    public sealed class PrototypeImportedEffects : MonoBehaviour
    {
        sealed class Instance
        {
            public SpriteRenderer Renderer;
            public Sprite[] Frames;
            public Color Tint;
            public float Age, Duration;
            public bool Unscaled;
        }

        readonly List<Instance> pool = new List<Instance>();
        readonly Dictionary<string, Sprite[]> animations = new Dictionary<string, Sprite[]>();
        float nextDust, nextHit;
        public int ActiveCount
        {
            get
            {
                int count = 0;
                foreach (var item in pool) if (item.Renderer.gameObject.activeSelf) count++;
                return count;
            }
        }

        public void Play(string id, Vector2 position, float scale = 1, float duration = 1.5f,
            Color? tint = null, bool unscaled = false, Quaternion? rotation = null)
        {
            if (id == "dust")
            {
                if (Time.time < nextDust) return;
                nextDust = Time.time + .13f;
            }
            if (id == "hit" || id == "critical")
            {
                if (Time.time < nextHit) return;
                nextHit = Time.time + .035f;
            }

            string group = id == "dust" ? "Dust" :
                id == "muzzle" || id == "hit" || id == "critical" || id == "impact" ? "Spark" : "Rune";
            if (!animations.TryGetValue(group, out var frames))
            {
                frames = new Sprite[3];
                for (int i = 0; i < frames.Length; i++) frames[i] = PrototypeWorldArt.Load(group + i);
                animations.Add(group, frames);
            }
            if (frames[0] == null) return;

            Instance instance = null;
            foreach (var item in pool)
            {
                if (item.Renderer.gameObject.activeSelf) continue;
                instance = item;
                break;
            }
            if (instance == null)
            {
                if (pool.Count >= (PrototypeSave.Settings.debris == 0 ? 24 : 48)) return;
                var root = new GameObject("Pixel effect");
                root.transform.SetParent(transform, false);
                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sortingOrder = 27;
                instance = new Instance { Renderer = renderer };
                pool.Add(instance);
            }

            var visual = instance.Renderer;
            visual.transform.SetPositionAndRotation(position, rotation ?? Quaternion.identity);
            visual.transform.localScale = Vector3.one * (scale * (id == "celebrate" ? 3.1f : id == "critical" || id == "boss" ? 2.7f : 1.8f));
            instance.Frames = frames;
            instance.Tint = tint ?? DefaultTint(id);
            instance.Age = 0;
            instance.Duration = Mathf.Max(.01f, duration);
            instance.Unscaled = unscaled;
            visual.sprite = frames[0];
            visual.color = instance.Tint;
            visual.gameObject.SetActive(true);
        }

        static Color DefaultTint(string id)
        {
            switch (id)
            {
                case "dust": return new Color(.65f, .69f, .58f, .75f);
                case "checkpoint":
                case "escape":
                case "cast": return new Color(.58f, .88f, .75f);
                default: return new Color(1, .84f, .53f);
            }
        }

        void Update()
        {
            var mode = PrototypeGame.Instance.Mode;
            if (mode == GameMode.Paused || mode == GameMode.Settings) return;
            foreach (var item in pool)
            {
                var visual = item.Renderer;
                if (!visual.gameObject.activeSelf) continue;
                item.Age += item.Unscaled ? Time.unscaledDeltaTime : Time.deltaTime;
                float part = item.Age / item.Duration;
                if (part >= 1)
                {
                    visual.gameObject.SetActive(false);
                    continue;
                }
                int index = Mathf.FloorToInt(part * item.Frames.Length);
                visual.sprite = item.Frames[index] ?? item.Frames[0];
                var color = item.Tint;
                color.a *= 1 - part * part;
                visual.color = color;
            }
        }

        public void Clear()
        {
            foreach (var item in pool) item.Renderer.gameObject.SetActive(false);
            nextHit = nextDust = 0;
        }
    }
}
