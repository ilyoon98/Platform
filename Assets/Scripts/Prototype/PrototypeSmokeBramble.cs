using System.Collections;
using UnityEngine;

namespace ForestGunPrototype
{
    public sealed partial class PrototypeSmoke
    {
        IEnumerator BrambleEncounterChecks()
        {
            G.StartGame(true);
            yield return new WaitForSecondsRealtime(.5f);
            for (int attempt = 0; attempt < 2; attempt++)
            {
                yield return Transfer("field.west", new Vector2(-5, .8f));
                var enemy = System.Array.Find(FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None),
                    actor => actor.Kind == EnemyKind.BrambleRunner && Mathf.Abs(actor.transform.position.x - PrototypeGame.FirstBrambleX) < .5f);
                Check(enemy != null, "ENCOUNTER-SPAWN", "First field encounter exists");
                if (enemy == null) yield break;
                Place(enemy.transform.position.x - 1.16f);
                G.Player.DebugSetHealth(1);
                Keys();
                enemy.enabled = true;
                float deadline = Time.realtimeSinceStartup + 10;
                while (G.Mode != GameMode.Struggle && Time.realtimeSinceStartup < deadline) yield return null;
                bool caught = G.Mode == GameMode.Struggle && G.Captor == enemy && enemy.AttackId != 0;
                Check(caught, "ENCOUNTER-CATCH", "Live enemy attack starts struggle at gauge " + G.Gauge.Value);
                if (!caught) yield break;
                if (attempt == 0)
                {
                    yield return Capture("bramble-pin-live");
                    yield return new WaitForSecondsRealtime(.8f);
                    yield return Press(UnityEngine.InputSystem.Key.Space);
                    yield return Capture("bramble-resist-live");
                    int presses = 1;
                    while (G.Mode == GameMode.Struggle && presses < 20)
                    {
                        yield return Press(UnityEngine.InputSystem.Key.Space);
                        presses++;
                    }
                    Check(G.Mode == GameMode.Playing && G.Player.Health == 5, "ENCOUNTER-ESCAPE",
                        "Space presses=" + presses + ", HP=" + G.Player.Health + ", mode=" + G.Mode);
                    yield return Capture("bramble-escaped-live");
                    G.RestartStage();
                    yield return new WaitForSecondsRealtime(.4f);
                }
                else
                {
                    deadline = Time.realtimeSinceStartup + 12;
                    while (G.Mode == GameMode.Struggle && Time.realtimeSinceStartup < deadline) yield return null;
                    Check(G.Mode == GameMode.Defeat && G.DefeatId == enemy.GalleryId && G.Gauge.Failed &&
                        G.GetComponent<PrototypeSequenceArt>().HasBrambleScene, "ENCOUNTER-DEFEAT",
                        "No input; gauge=" + G.Gauge.Value + ", mode=" + G.Mode + ", id=" + G.DefeatId);
                    yield return Capture("bramble-defeat-live");
                }
            }
        }

        IEnumerator BrambleChecks()
        {
            yield return Transfer("field.west", new Vector2(-5, .8f));
            var enemy = System.Array.Find(FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None),
                candidate => candidate.Kind == EnemyKind.BrambleRunner && Mathf.Abs(candidate.transform.position.x - PrototypeGame.FirstBrambleX) < .3f);
            Check(enemy != null, "BRAMBLE-FIELD", "Stage 00 spawns Bramble Runner in the first encounter");
            if (enemy == null) yield break;

            Place(enemy.transform.position.x - 1.16f);
            var player = G.Player;
            player.enabled = false;
            player.DebugSetHealth(100);
            enemy.enabled = false;
            G.MessageUntil = 0;
            var weak = enemy.BrambleWeakPoint;
            Check(weak != null && weak.isTrigger, "BRAMBLE-01", "Atlas loads and the core is a separate shot target");
            if (weak == null)
            {
                Destroy(enemy.gameObject);
                player.enabled = true;
                yield break;
            }

            var core = enemy.transform.Find("Bramble Runner weak point ring");
            var art = enemy.transform.Find("Bramble Runner art").GetComponent<SpriteRenderer>();
            var warning = enemy.transform.Find("Bramble Runner attack warning").gameObject;
            Physics2D.SyncTransforms();
            Vector2 center = enemy.transform.TransformPoint(weak.offset);
            for (int i = 0; i < 3; i++)
            {
                Pointer(Camera.main.WorldToScreenPoint(center));
                yield return null;
            }
            yield return Capture("bramble-idle");
            PrototypeCombat.Hitscan(center + Vector2.right * 2, center + Vector2.right * 1.5f,
                Vector2.left, 4, 10, 2, Color.white);
            Check(Mathf.Approximately(enemy.HealthNormalized, .75f), "BRAMBLE-02",
                "One penetrating round through body and core gives one 1.5x hit");
            yield return Capture("bramble-weak-hit");
            Vector2 bodyAim = (Vector2)enemy.transform.position + Vector2.down * .23f;
            PrototypeCombat.Hitscan(bodyAim + Vector2.right * 2, bodyAim + Vector2.right * 1.5f,
                Vector2.left, 4, 10, 0, Color.white);
            Check(Mathf.Approximately(enemy.HealthNormalized, 35f / 60f), "BRAMBLE-03", "A body hit gives ordinary damage");
            enemy.enabled = true;
            float deadline = Time.realtimeSinceStartup + 2;
            while (!warning.activeSelf && Time.realtimeSinceStartup < deadline) yield return null;
            Check(warning.activeSelf && art.flipX && enemy.AttackId == 0, "BRAMBLE-04", "The direction cue shows before the left-facing attack");
            Pointer(Camera.main.WorldToScreenPoint(core.position));
            yield return Capture("bramble-windup");
            var readyPose = art.sprite;
            yield return new WaitForSeconds(.22f);
            Check(warning.activeSelf && art.sprite != readyPose && player.Health == 100 &&
                Vector2.Distance(core.position, enemy.transform.TransformPoint(weak.offset)) < .01f,
                "BRAMBLE-05", "The crouching pose moves its core during anticipation without dealing damage");
            Pointer(Camera.main.WorldToScreenPoint(core.position));
            yield return Capture("bramble-windup-low");

            deadline = Time.realtimeSinceStartup + 1;
            while (enemy.AttackId == 0 && Time.realtimeSinceStartup < deadline) yield return new WaitForEndOfFrame();
            Check(enemy.AttackId != 0 && !warning.activeSelf && player.Health == 76,
                "BRAMBLE-06", "The warning ends on the strike and the player takes one 24-point hit");
            yield return Capture("bramble-lunge");
            yield return new WaitForSeconds(.25f);
            Check(player.Health == 76, "BRAMBLE-07", "The remaining lunge frames deal no extra damage");
            Destroy(enemy.gameObject);
            player.enabled = true;
        }
    }
}
