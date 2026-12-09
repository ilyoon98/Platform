using UnityEngine;

namespace ForestGunPrototype
{
    // The enemy owns attack timing. The atlas frames and the visible weak point follow it.
    sealed class PrototypeBrambleVisual
    {
        const int CellWidth = 256;
        const int CellHeight = 176;
        const float PixelsPerUnit = 120f;
        const float WeakRadius = .115f;
        static readonly Vector2[] CorePixels =
        {
            new Vector2(53, 92.5f), new Vector2(49, 100.5f), new Vector2(52.5f, 87.5f),
            new Vector2(57, 83.5f), new Vector2(57, 66.5f), new Vector2(63, 57),
            new Vector2(75, 75.5f), new Vector2(59, 53.5f), new Vector2(56.5f, 63.5f)
        };
        static readonly int[] IdleFrames = { 0, 1, 0, 2 };
        static readonly Color32 Ink = new Color32(20, 21, 17, 255);
        static readonly Color32 Gold = new Color32(255, 196, 94, 255);
        static readonly Color32 Coral = new Color32(255, 111, 82, 255);
        static Sprite[] frames;
        static Sprite coreRing;

        readonly SpriteRenderer body;
        readonly Transform core;
        readonly Transform warning;
        readonly float footY;
        int frame = -1;
        float facing = -1;
        public CircleCollider2D WeakCollider { get; }

        public static PrototypeBrambleVisual Create(Transform owner, float bodyHeight)
        {
            if (frames == null)
            {
                var atlas = Resources.Load<Texture2D>("ForestCourierBrambleRunner");
                if (atlas == null || atlas.width != 3 * CellWidth || atlas.height != 3 * CellHeight) return null;
                frames = new Sprite[CorePixels.Length];
                for (int i = 0; i < frames.Length; i++)
                {
                    var rect = new Rect(i % 3 * CellWidth, (2 - i / 3) * CellHeight, CellWidth, CellHeight);
                    frames[i] = Sprite.Create(atlas, rect, new Vector2(132f / CellWidth, 24f / CellHeight),
                        PixelsPerUnit, 0, SpriteMeshType.FullRect, Vector4.zero, false);
                }
                coreRing = CreateCoreRing();
            }
            return new PrototypeBrambleVisual(owner, bodyHeight);
        }

        PrototypeBrambleVisual(Transform owner, float bodyHeight)
        {
            footY = -bodyHeight * .5f;
            var art = new GameObject("Bramble Runner art");
            art.transform.SetParent(owner, false);
            art.transform.localPosition = new Vector3(0, footY, 0);
            body = art.AddComponent<SpriteRenderer>();
            body.sortingOrder = 15;

            var ring = new GameObject("Bramble Runner weak point ring");
            core = ring.transform;
            core.SetParent(owner, false);
            core.localScale = Vector3.one * (2 * WeakRadius);
            var ringRenderer = ring.AddComponent<SpriteRenderer>();
            ringRenderer.sprite = coreRing;
            // Keep the target readable over hit sparks and tracers.
            ringRenderer.sortingOrder = 34;
            WeakCollider = owner.gameObject.AddComponent<CircleCollider2D>();
            WeakCollider.radius = WeakRadius;
            WeakCollider.isTrigger = true;

            warning = new GameObject("Bramble Runner attack warning").transform;
            warning.SetParent(owner, false);
            AddChevron(.07f, 1);
            AddChevron(-.09f, .72f);
            SetPose(0, facing);
            warning.gameObject.SetActive(false);
        }

        void AddChevron(float x, float size)
        {
            AddWarningStroke(new Vector2(x, .049f * size), -46, size);
            AddWarningStroke(new Vector2(x, -.049f * size), 46, size);
        }

        void AddWarningStroke(Vector2 center, float angle, float size)
        {
            var shadow = PrototypeArt.Block("Warning outline", warning, center, new Vector2(.174f, .072f) * size, Ink, 32);
            var stroke = PrototypeArt.Block("Warning stroke", warning, center, new Vector2(.152f, .044f) * size, Coral, 33);
            shadow.transform.localRotation = stroke.transform.localRotation = Quaternion.Euler(0, 0, angle);
        }

        static Sprite CreateCoreRing()
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color32[size * size];
            var center = new Vector2((size - 1) * .5f, (size - 1) * .5f);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                Vector2 offset = new Vector2(x, y) - center;
                // Leave the horizontal and vertical axes open for the player's reticle.
                if (Mathf.Abs(offset.x) < 3 || Mathf.Abs(offset.y) < 3) continue;
                float radius = offset.magnitude;
                if (radius >= 9.5f && radius <= 16) pixels[y * size + x] = radius >= 11.5f && radius <= 14.5f ? Gold : Ink;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * .5f, size);
        }

        public void Idle(float direction, float time)
        {
            SetPose(IdleFrames[(int)(time * 5) % IdleFrames.Length], direction);
            warning.gameObject.SetActive(false);
        }

        public void Windup(float direction, float progress)
        {
            SetPose(progress < .26f ? 3 : progress < .60f ? 4 : 5, direction);
            warning.localPosition = new Vector3(-.13f * facing, core.localPosition.y + .44f, 0);
            float scale = Mathf.Lerp(1, 1.12f, progress);
            warning.localScale = new Vector3(scale * facing, scale, 1);
            warning.gameObject.SetActive(true);
        }

        public void Strike(float progress)
        {
            SetPose(progress < .30f ? 6 : progress < .64f ? 7 : 8, facing);
            warning.gameObject.SetActive(false);
        }

        public void Tint(float hitFlash) => body.color = Color.Lerp(Color.white, new Color(1, .61f, .47f), hitFlash);

        void SetPose(int index, float direction)
        {
            float nextFacing = Mathf.Abs(direction) < .02f ? facing : Mathf.Sign(direction);
            if (index == frame && nextFacing == facing) return;
            frame = index;
            facing = nextFacing;
            body.sprite = frames[index];
            body.flipX = facing < 0;
            Vector2 offset = CorePixels[index] / PixelsPerUnit;
            offset.x *= facing;
            offset.y += footY;
            core.localPosition = offset;
            WeakCollider.offset = offset;
        }
    }
}
