using System.Collections.Generic;
using UnityEngine;

namespace ForestGunPrototype
{
    internal sealed class LanternMothVisual : MonoBehaviour
    {
        static readonly Dictionary<string, Texture2D> textures = new();
        static readonly Dictionary<string, Sprite[]> sprites = new();
        SpriteRenderer display;
        float hurtUntil, releasedAt = -10f;

        static Texture2D Texture(string clip)
        {
            if (!textures.TryGetValue(clip, out var texture))
                textures[clip] = texture = Resources.Load<Texture2D>("ForestMoth/" + clip);
            return texture;
        }

        static Sprite Frame(string clip, int index)
        {
            if (!sprites.TryGetValue(clip, out var frames))
            {
                var texture = Texture(clip);
                frames = new Sprite[8];
                for (int i = 0; i < frames.Length; i++)
                    frames[i] = Sprite.Create(texture, new Rect(i * 32, 0, 32, 32), Vector2.one * .5f, 24, 0, SpriteMeshType.FullRect);
                sprites[clip] = frames;
            }
            return frames[index];
        }

        internal void Attach(SpriteRenderer renderer)
        {
            display = renderer;
            display.transform.localScale = Vector3.one;
            display.transform.localPosition = Vector3.zero;
            display.color = Color.white;
            display.sprite = Frame("idle", 0);
        }
        internal void Hurt() => hurtUntil = Time.time + .52f;
        internal void Release() => releasedAt = Time.time;
        internal void Tick(Vector2 velocity, float direction, float windup)
        {
            string clip;
            int frame;
            float afterRelease = Time.time - releasedAt;
            if (windup >= 0) { clip = "attack"; frame = Mathf.Clamp((int)((.5f-windup)*8),0,3); }
            else if (afterRelease < .44f) { clip = "attack"; frame = 4 + Mathf.Clamp((int)(afterRelease/.11f),0,3); }
            else if (hurtUntil > Time.time) { clip = "hurt"; frame = Mathf.Clamp((int)((Time.time-hurtUntil+.52f)/.065f),0,7); }
            else { clip = velocity.sqrMagnitude > .05f ? "move" : "idle"; frame = (int)(Time.time/.095f)%8; }
            display.sprite = Frame(clip,frame);
            display.color = Color.white;
            if (Mathf.Abs(direction)>.01f) display.flipX = direction > 0;
        }

        internal static void Impact(Vector2 point)
        {
            var go = new GameObject("Lantern moth impact");
            go.transform.position = point;
            var effect = go.AddComponent<LanternMothVisual>();
            effect.StartCoroutine(effect.PlayImpact());
        }
        System.Collections.IEnumerator PlayImpact()
        {
            var renderer = gameObject.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 32;
            for (int i=0; i<8; i++)
            {
                renderer.sprite = Frame("hit", i);
                yield return new WaitForSeconds(.065f);
            }
            Destroy(gameObject);
        }

        internal static void DrawScene(Rect area, float time, bool struggle)
        {
            const float catchDuration = 16*.095f;
            bool capture = struggle && time < catchDuration;
            string clip = capture ? "capture" : struggle ? "resist" : "defeat";
            float elapsed = struggle && !capture ? time-catchDuration : time;
            int frame = (int)(elapsed/(struggle?.095f:.12f))%16;
            float scale = Mathf.Min(area.width/144, area.height/82);
            var size = new Vector2(144,82)*scale;
            var rect = new Rect(area.center-size*.5f,size);
            GUI.DrawTextureWithTexCoords(rect, Texture(clip), new Rect(frame/16f,0,1/16f,1),true);
        }
    }
}
