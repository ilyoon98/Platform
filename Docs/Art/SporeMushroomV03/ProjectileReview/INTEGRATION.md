# Projectile integration

Approved flight and impact PNGs are imported without redrawing into Assets/ForestCourierArt/SporeProjectileV01. ForestSporeProjectile holds two clips with the approved shared pixel palette. Flight is four8x8 frames at90ms each; impact is four16x16 frames lasting50/70/90/100ms (310ms total). Preview-only blank replay pause is not imported.

Only hostile SporeShooter projectiles use this presentation. The projectile root is anchored at the gold core and rotated with its existing velocity; tail animation does not move the collision origin. Existing speed, range, raycast collision and damage remain authoritative. Contact with player or solid terrain spawns the one-shot impact. Range expiry and owner cancellation do not spawn false impacts. Other projectiles keep their previous presentation.

Flight and impact clocks use scaled time and pause with the game. Detached impacts are removed on stage cleanup. Build spore mushroom preview also prepares these assets. Move/attack monster pose previews are separate from this projectile integration.

Files: PrototypeSporeProjectileVisual.cs, PrototypeSporeProjectileBuilder.cs; targeted hooks in PrototypeProjectile and stage cleanup. Runtime smoke checks cover flight animation, wall/player hit, pause, expiry, owner cancellation, unaffected friendly bullets and restart cleanup.

Validation: Unity 6000.3.13f1 build succeeded with0errors and20warnings. Full spore smoke suite75PASS/0FAIL, including11new projectile checks plus two game-camera capture checks. Runtime screenshots: Logs/SporeMushroom/stage00-spore-projectile.png and stage00-spore-impact.png. Initial renderer component conflict was corrected by putting pixel mesh rendering on a child object; the final run has no runtime test errors.
