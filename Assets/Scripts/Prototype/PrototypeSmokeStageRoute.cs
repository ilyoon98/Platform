using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestGunPrototype
{
    public sealed partial class PrototypeSmoke
    {
        struct JumpSample
        {
            public float StartX, StartY, PeakY, EndX;
            public bool Landed;
            public float Reach => EndX - StartX;
            public float Rise => PeakY - StartY;
        }

        JumpSample routeJump;

        IEnumerator StageRouteChecks()
        {
            PrototypeSave.Data = new ProgressData();
            PrototypeSave.Settings = new PrototypeSettings();
            G.StartGame(true);
            Place(-8.5f);
            yield return new WaitForSeconds(.2f);
            yield return JumpRight(-7.25f);
            Check(routeJump.Landed && routeJump.Rise > 2.45f && routeJump.Reach > 4.3f &&
                PrototypeGame.GapEastEdge - PrototypeGame.GapWestEdge <= routeJump.Reach * .7f,
                "LEVEL-01", $"Measured sprint jump rises {routeJump.Rise:F2} and travels {routeJump.Reach:F2} units over flat ground");

            PrototypeSave.Data = new ProgressData();
            G.StartGame(true);
            yield return new WaitForSeconds(.25f);
            yield return WestRoute();
            yield return EastRoute();
            yield return AutomaticLiftRoute();
        }

        IEnumerator WestRoute()
        {
            Check(G.StageTutorial() == "move", "LEVEL-02", "Starting tutorial asks for movement");
            yield return AdvanceToX(-2.15f);
            yield return Press(Key.E);
            Check(G.Player.ActiveWeapon == 0 && G.StageTutorial() == "shoot" && !G.Player.UnlockedWeapons[1],
                "LEVEL-03", "Walking to the first pickup equips only the pistol and prompts actual shooting");
            yield return Capture("level-start-pistol");

            var bramble = Array.Find(FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None), e => e.Kind == EnemyKind.BrambleRunner);
            yield return AdvanceToX(2.6f);
            yield return ShootUntilDown(bramble);
            Check((bramble == null || !bramble.IsAlive) && G.Kills == 1 && G.Player.Health == 100,
                "LEVEL-04", "A fresh pistol clears the first Bramble without another firearm or damage");

            yield return AdvanceToX(7.6f);
            Check(G.StageTutorial() == "crouch", "LEVEL-05", "Crouch help appears approaching the actual low ceiling");
            yield return AdvanceToX(11.85f, crouch: true);
            Check(G.Player.transform.position.x > 11.8f && PrototypeSave.Data.tutorials.Contains("crouch"),
                "LEVEL-06", "The courier can move through the low passage by crouching");

            yield return AdvanceToX(12.6f);
            yield return Press(Key.E);
            Check(G.Player.ActiveWeapon == 1 && G.StageTutorial() == "wheel" && !G.Player.UnlockedWeapons[2],
                "LEVEL-07", "The shotgun introduces the weapon wheel before the SMG is available");
            Pointer(new Vector2(Screen.width * .5f, Screen.height * .5f));
            Keys(Key.Q);
            yield return null;
            yield return null;
            Check(G.Mode == GameMode.WeaponWheel && PrototypeSave.Data.tutorials.Contains("wheel"),
                "LEVEL-08", "Actually opening the wheel completes the context hint");
            Keys();
            yield return null;

            yield return AdvanceToX(16.75f);
            yield return JumpRight(17.55f, 19.45f, sprint: false);
            yield return Press(Key.E);
            Check(routeJump.Landed && PrototypeSave.Data.acquiredModels.Contains(PrototypeCatalog.ModelId(0, 2)),
                "LEVEL-09", "An optional ledge yields the pistol upgrade with a walking jump");
            yield return Capture("level-optional-west-ledge");

            Pointer(new Vector2(Screen.width * .5f + 160, Screen.height * .5f + 52));
            Keys(Key.Q);
            yield return null;
            yield return null;
            Keys();
            yield return null;
            Check(G.Player.ActiveWeapon == 1, "LEVEL-WHEEL", "Returning to the shotgun uses the actual wheel after the optional pistol pickup");
            yield return AdvanceToX(23.5f);
            var spore = Array.Find(FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None), e => e.Kind == EnemyKind.SporeShooter);
            bool encounteredLiveSpore = spore != null && spore.IsAlive;
            int killsBeforeSpore = G.Kills;
            if (encounteredLiveSpore)
            {
                float deadline = Time.time + 5f;
                while (Time.time < deadline && (spore.PreparingAttack || !G.Player.Grounded))
                    yield return null;
                while (Time.time < deadline && !spore.PreparingAttack)
                    yield return null;
                bool sawWarning = spore.PreparingAttack;
                int previousAttack = spore.AttackId;
                while (Time.time < deadline && spore.PreparingAttack)
                    yield return null;
                float healthAtRelease = G.Player.Health;
                yield return Press(Key.Space);
                yield return new WaitForSeconds(.65f);
                Check(sawWarning && spore.AttackId > previousAttack && G.Player.Health == healthAtRelease,
                    "LEVEL-SPORE-DODGE", "Jumping on release clears a telegraphed shot at the first mushroom encounter");
            }
            yield return ShootUntilDown(spore);
            Check(encounteredLiveSpore && (spore == null || !spore.IsAlive) && G.Kills > killsBeforeSpore && G.Mode == GameMode.Playing,
                "LEVEL-10", "The ranged encounter is playable before the SMG pickup");
            yield return AdvanceToX(28.1f);
            yield return Press(Key.E);
            Check(G.Player.ActiveWeapon == 2 && !G.Player.UnlockedWeapons[3],
                "LEVEL-11", "The SMG is a reward before the first checkpoint and sniper remains ahead");
            yield return AdvanceToX(30.7f);
            yield return Press(Key.E);

            yield return AdvanceToX(33.0f);
            yield return Press(Key.E);
            yield return new WaitForSecondsRealtime(.85f);
            Check(G.AreaId == "safe.1", "LEVEL-12", "The first lantern side room is reachable through its actual portal");
            if (G.AreaId != "safe.1") yield break;
            yield return AdvanceToX(6.2f, sprint: true);
            yield return Press(Key.E);
            Check(PrototypeSave.Data.checkpoint.ordinal == 1 && G.Player.Health == 100,
                "LEVEL-13", "The first lantern restores health and commits a real checkpoint");
            yield return AdvanceToX(-4.2f, sprint: true);
            yield return Press(Key.E);
            yield return new WaitForSecondsRealtime(.85f);
            Check(G.AreaId == "field.west", "LEVEL-14", "The first checkpoint returns to the route before the supply approach");
            if (G.AreaId != "field.west") yield break;
            yield return AdvanceToX(43.4f);
            Check(G.RoomLocked && G.ArenaEnemiesRemaining == 3,
                "LEVEL-15", "The normal walking entrance triggers the combined arena encounter");
            yield return Capture("level-arena-entry");
            int killsBeforeArena = G.Kills;
            yield return FightArena();
            Check(!G.RoomLocked && G.ArenaEnemiesRemaining == 0 && G.Kills == killsBeforeArena + 3 && G.Mode == GameMode.Playing,
                "LEVEL-ARENA-CLEAR", $"Live arena combat clears the gate (kills {G.Kills - killsBeforeArena}, remaining {G.ArenaEnemiesRemaining}, HP {G.Player.Health:F0})");
            if (G.RoomLocked || G.Mode != GameMode.Playing)
            {
                yield return Capture("level-arena-stalled");
                yield break;
            }

            yield return AdvanceToX(65.8f, sprint: true);
            yield return Press(Key.E);
            Check(G.Player.ActiveWeapon == 3, "LEVEL-ARENA-REWARD", "The opened gate leads to the sniper pickup");
            yield return AdvanceToX(69.35f);
            yield return Press(Key.E);
            yield return new WaitForSecondsRealtime(.85f);
            Check(G.AreaId == "field.east", "LEVEL-EAST-ENTRY", "The actual west exit leads to the lift field");
        }

        IEnumerator EastRoute()
        {
            // Start at this chapter to keep the platforming check independent of combat performance.
            if (G.AreaId != "field.east")
            {
                G.SetMode(GameMode.Playing);
                yield return Transfer("field.east", new Vector2(78.2f, .8f));
            }
            StillEnemies();
            G.Player.DebugSetHealth(100);
            yield return AdvanceToX(80.65f);
            var lift = Array.Find(FindObjectsByType<PrototypeLift>(FindObjectsSortMode.None), candidate => !candidate.Automatic);
            yield return Press(Key.E);
            yield return new WaitForSeconds(2.15f);
            Check(lift.CurrentFloor == 1 && Mathf.Abs(G.Player.transform.position.x - lift.Top.x) < 1.6f &&
                G.Player.transform.position.y > lift.Top.y, "LEVEL-16", "Using the manual lift control carries a real passenger to the upper stop");
            yield return AdvanceToX(87.15f);
            yield return Press(Key.E);
            Check(PrototypeSave.Data.acquiredModels.Contains(PrototypeCatalog.ModelId(3, 2)),
                "LEVEL-17", "The first lift can be walked off to a reachable optional upgrade");
            yield return Capture("level-manual-lift-reward");

            yield return AdvanceToX(PrototypeGame.EastCheckpointEntranceX - .6f, sprint: true);
            yield return Press(Key.E);
            yield return new WaitForSecondsRealtime(.85f);
            Check(G.AreaId == "safe.2", "LEVEL-18", "The lower route reaches the second lantern without the automatic lift reward");
            if (G.AreaId != "safe.2") yield break;
            yield return AdvanceToX(6.3f, sprint: true);
            yield return Press(Key.E);
            Check(PrototypeSave.Data.checkpoint.ordinal == 2, "LEVEL-19", "The second lantern can be saved before risking traps");
            yield return AdvanceToX(-4.3f, sprint: true);
            yield return Press(Key.E);
            yield return new WaitForSecondsRealtime(.85f);
            Check(G.AreaId == "field.east" && Mathf.Abs(G.Player.transform.position.x - PrototypeGame.EastCheckpointReturnX) < .2f,
                "LEVEL-20", "The second lantern returns to clear ground just before the saw");
            if (G.AreaId != "field.east") yield break;
            StillEnemies();
            yield return Capture("level-second-lantern-exit");

            float healthBefore = G.Player.Health;
            yield return JumpRight(104.65f, 109.12f);
            Check(routeJump.Landed && G.Player.transform.position.x > 108.8f && G.Player.transform.position.x < 110.4f && G.Player.Health == healthBefore,
                "LEVEL-21", $"The saw jump fits before the arrow plate (takeoff {routeJump.StartX:F2}, landing {routeJump.EndX:F2}, HP {healthBefore:F0} → {G.Player.Health:F0})");
            healthBefore = G.Player.Health;
            yield return AdvanceToX(114.5f, sprint: true);
            var arrow = Array.Find(FindObjectsByType<PrototypeStageHazard>(FindObjectsSortMode.None), hazard => hazard.Kind == StageHazardKind.Arrow);
            Check(arrow.ShotsFired >= 1 && G.Player.Health == healthBefore,
                "LEVEL-22", $"Running escapes the arrow lane after its real plate fires (HP {healthBefore:F0} → {G.Player.Health:F0})");
            healthBefore = G.Player.Health;
            yield return AdvanceToX(121.33f);
            var log = Array.Find(FindObjectsByType<PrototypeStageHazard>(FindObjectsSortMode.None), hazard => hazard.Kind == StageHazardKind.Log);
            var crusher = Array.Find(FindObjectsByType<PrototypeStageHazard>(FindObjectsSortMode.None), hazard => hazard.Kind == StageHazardKind.Crusher);
            Check(log.Consumed && crusher.Triggered && G.Mode == GameMode.Playing && G.Player.Health == healthBefore,
                "LEVEL-23", $"A steady crossing clears both falling mechanisms (HP {healthBefore:F0} → {G.Player.Health:F0})");

            healthBefore = G.Player.Health;
            yield return JumpRight(121.75f, 124.82f);
            Check(routeJump.Landed && G.Player.transform.position.x > 124.75f && G.Player.Health == healthBefore,
                "LEVEL-24", $"The mist has a clean launch and landing (takeoff {routeJump.StartX:F2}, landing {routeJump.EndX:F2}, HP {healthBefore:F0} → {G.Player.Health:F0})");
            Check(G.StageTutorial() == "gap", "LEVEL-25", "The running-jump hint appears on the runway before the gap");
            yield return JumpRight(125.8f, 130.0f);
            Check(routeJump.Landed && G.Player.transform.position.x >= PrototypeGame.GapEastEdge && G.Player.transform.position.x < 131.5f &&
                PrototypeSave.Data.tutorials.Contains("gap"), "LEVEL-26", "The mandatory gap lands before the thorns and clears its contextual hint");
            Check(G.StageTutorial()=="thorns", "LEVEL-LANDING-CUE", "Landing shows the second jump cue before the thorns");
            yield return Capture("level-gap-landing");

            healthBefore = G.Player.Health;
            yield return JumpRight(131.1f, 135.0f);
            Check(routeJump.Landed && G.Mode == GameMode.Playing && G.Player.transform.position.x > 134.6f && G.Player.Health == healthBefore &&
                PrototypeSave.Data.tutorials.Contains("thorns"),
                "LEVEL-27", "The second jump clears the thorns into the boss supply area");
            yield return AdvanceToX(139.5f);
            Check(G.Mode == GameMode.BossIntro, "LEVEL-28", "Walking from the supply area starts the boss encounter");
            yield return Capture("level-boss-approach");
        }

        IEnumerator AutomaticLiftRoute()
        {
            G.SetMode(GameMode.Playing);
            yield return Transfer("field.east", new Vector2(96, .8f));
            G.Player.DebugSetHealth(100);
            yield return AdvanceToX(98.8f);
            var lift = Array.Find(FindObjectsByType<PrototypeLift>(FindObjectsSortMode.None), candidate => candidate.Automatic);
            float deadline = Time.realtimeSinceStartup + 5;
            while ((lift.CurrentFloor != 1 || lift.Moving) && Time.realtimeSinceStartup < deadline) yield return null;
            bool boarded = lift.CurrentFloor == 1 && !lift.Moving &&
                Mathf.Abs(G.Player.transform.position.x - lift.Top.x) < 1.6f && G.Player.transform.position.y > lift.Top.y;
            Check(boarded, "LEVEL-AUTO-LIFT", "The automatic lift can be boarded on foot and carries the passenger to its upper stop");
            if (!boarded) yield break;
            yield return JumpRight(99.8f, 103.9f, sprint: false);
            yield return AdvanceToX(104.2f);
            yield return Press(Key.E);
            Check(routeJump.Landed && PrototypeSave.Data.acquiredModels.Contains(PrototypeCatalog.ModelId(1, 4)),
                "LEVEL-AUTO-REWARD", "The upper landing is reachable before the cage closes and the shotgun reward can be picked up");
            yield return Capture("level-automatic-lift-reward");
        }

        IEnumerator AdvanceToX(float destination, bool sprint = false, bool crouch = false)
        {
            bool right = destination >= G.Player.transform.position.x;
            float sign = right ? 1 : -1;
            Key direction = right ? Key.D : Key.A;
            if (crouch) Keys(direction, Key.S);
            else if (sprint) Keys(direction, Key.LeftShift);
            else Keys(direction);
            float deadline = Time.realtimeSinceStartup + 9;
            while (G.Mode == GameMode.Playing && sign * (destination - G.Player.transform.position.x) > 0 && Time.realtimeSinceStartup < deadline)
                yield return null;
            Keys();
            yield return new WaitForSecondsRealtime(.24f);
        }

        IEnumerator ShootUntilDown(PrototypeEnemy enemy)
        {
            float deadline = Time.realtimeSinceStartup + 2;
            while (enemy != null && enemy.IsAlive && G.Mode == GameMode.Playing && Time.realtimeSinceStartup < deadline)
            {
                var aim = enemy.transform.position + Vector3.up * .1f;
                Pointer(Camera.main.WorldToScreenPoint(aim), held: true);
                yield return null;
            }
            Pointer(Mouse.current.position.ReadValue());
            yield return null;
        }

        IEnumerator FightArena()
        {
            var enemies = Array.FindAll(FindObjectsByType<PrototypeEnemy>(FindObjectsSortMode.None), e => e.Room == 1);
            float deadline = Time.realtimeSinceStartup + 20;
            while (G.RoomLocked && G.Mode == GameMode.Playing && Time.realtimeSinceStartup < deadline)
            {
                Vector2 player = G.Player.transform.position;
                PrototypeEnemy target = null;
                float nearest = float.PositiveInfinity;
                foreach (var enemy in enemies)
                {
                    if (enemy == null || !enemy.IsAlive) continue;
                    Vector2 aim = (Vector2)enemy.transform.position + Vector2.up * .1f;
                    float distance = Vector2.SqrMagnitude(aim - player);
                    if (distance >= nearest || PrototypeCombat.Blocked(player + Vector2.up * .18f, aim)) continue;
                    nearest = distance;
                    target = enemy;
                }
                if (target != null)
                {
                    Vector2 aim = (Vector2)target.transform.position + Vector2.up * .1f;
                    Pointer(Camera.main.WorldToScreenPoint(aim), held: true);
                    if (G.Player.Melee || Mathf.Abs(aim.x - player.x) > 4f) Keys(aim.x > player.x ? Key.D : Key.A);
                    else Keys();
                }
                else
                {
                    Pointer(Mouse.current.position.ReadValue());
                    Keys(player.x < 63 ? Key.D : Key.A);
                }
                yield return null;
            }
            Keys();
            Pointer(Mouse.current.position.ReadValue());
            yield return null;
        }

        IEnumerator JumpRight(float takeoffX, float stopX = float.PositiveInfinity, bool sprint = true)
        {
            if (sprint) Keys(Key.D, Key.LeftShift); else Keys(Key.D);
            float deadline = Time.realtimeSinceStartup + 4;
            while (G.Mode == GameMode.Playing && G.Player.transform.position.x < takeoffX && Time.realtimeSinceStartup < deadline)
                yield return null;

            Vector2 start = G.Player.transform.position;
            routeJump = new JumpSample { StartX = start.x, StartY = start.y, PeakY = start.y };
            if (sprint) Keys(Key.D, Key.LeftShift, Key.Space); else Keys(Key.D, Key.Space);
            yield return null;
            yield return null;
            if (sprint) Keys(Key.D, Key.LeftShift); else Keys(Key.D);

            deadline = Time.realtimeSinceStartup + 2;
            while (G.Mode == GameMode.Playing && Time.realtimeSinceStartup < deadline)
            {
                var p = G.Player;
                Vector2 position = p.transform.position;
                if (position.x >= stopX) Keys();
                routeJump.PeakY = Mathf.Max(routeJump.PeakY, position.y);
                if (p.Grounded && routeJump.Rise > .25f)
                {
                    routeJump.Landed = true;
                    routeJump.EndX = position.x;
                    break;
                }
                yield return null;
            }
            Keys();
            yield return new WaitForSecondsRealtime(.23f);
        }
    }
}
