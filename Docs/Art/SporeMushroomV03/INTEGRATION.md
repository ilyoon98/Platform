# Approved mushroom animation integration

The approved `IdleOutlineReview/preview.gif` is the visual source. Its eight transparent 32x32 PNG frames are imported into `Assets/ForestCourierArt/SporeMushroomV03/Source` and converted to pixel quads using the GIF's exact shared palette. No image regeneration occurs at import. The fixed canvas anchor is x16 and the bottom edge of row30; the existing pixel/world scale and hitbox remain in use.

The current mushroom library's idle, walk and attack clips use the approved V03 art. WalkReview supplies six 32×32 frames at 90 ms each (540 ms loop). AttackReview supplies seven 32×32 frames: frames 0–2 prepare, frame 3 releases the separate projectile, and frames 4–6 recover to neutral. Preview holds are proportionally mapped onto the existing 500 ms windup and 300 ms recovery, preserving combat timing. The release muzzle is registered at canvas x22 / bottom-relative y10 and mirrors with facing. Jump, hit and death now use matching V03 art; see [reaction production and timing](REACTIONS.md).

HitBounceReview and DeathClatterReview replace the first reaction drafts with a six-frame backward hop / squeezed eyes and eight-frame jump / tuck / rocking cap death; see [current reaction timing and prompts](BOUNCE_REACTIONS.md).

The separately approved ProjectileReview art is imported as four 8×8 flight frames (360 ms loop) and four 16×16 impact frames (310 ms one-shot). Mist keeps its existing pixel animation and follows the hazard's configured footprint.

Playback durations (ms): 220,100,160,80,150,90,100,160. Total 1060ms. First and final artwork match. Entering idle resets its playback to the neutral first frame. The renderer retains the existing pause, hit and attack priority rules.

Unity menu: Forest Courier > Apply approved mushroom animations. The normal pixelcore preparation/build reapplies all six V03 clips so rebuilding does not restore earlier artwork. The importer retains each preview's shared palette and the same fixed canvas anchor.

Implementation: `PrototypeSporeIdleBuilder`, optional `Clip.frameDurations` with legacy fps fallback, and `PrototypeSporeVisual` playback selection.

Validation: Unity 6000.3.13f1 player build succeeded (0 errors, 20 warnings). Import checks passed for all six clips' timing midpoints, loop wrap, one-shot end holds and ground anchors. Spore runtime smoke suite passed 83 checks, including the V03 frame counts, release-frame projectile, final neutral recovery, death end pose and paused death lifetime. Actual game-camera captures include Logs/SporeMushroom/stage00-spore-jump.png, stage00-spore-hit.png and stage00-spore-death-final.png. Latest build and player logs: bounce-build.log and bounce-player.log in the same directory.

