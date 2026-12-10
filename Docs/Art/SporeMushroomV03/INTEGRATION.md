# Approved mushroom idle integration

The approved `IdleOutlineReview/preview.gif` is the visual source. Its eight transparent 32x32 PNG frames are imported into `Assets/ForestCourierArt/SporeMushroomV03/Source` and converted to pixel quads using the GIF's exact shared palette. No image regeneration occurs at import. The fixed canvas anchor is x16 and the bottom edge of row30; the existing pixel/world scale and hitbox remain in use.

The current mushroom library's `idle` clip is replaced. Walk, attack, jump, hit and death retain their earlier clips; the WalkReview and AttackReview drafts are not applied. The separately approved ProjectileReview art is imported as four 8×8 flight frames (360 ms loop) and four 16×16 impact frames (310 ms one-shot). Mist keeps its existing pixel animation and follows the hazard's configured footprint.

Playback durations (ms): 220,100,160,80,150,90,100,160. Total 1060ms. First and final artwork match. Entering idle resets its playback to the neutral first frame. The renderer retains the existing pause, hit and attack priority rules.

Unity menu: Forest Courier > Apply approved mushroom idle. The normal pixelcore preparation/build also reapplies this approved idle so rebuilding does not restore the older idle.

Implementation: `PrototypeSporeIdleBuilder`, optional `Clip.frameDurations` with legacy fps fallback, and `PrototypeSporeVisual` playback selection.

Validation: Unity 6000.3.13f1 player build succeeded (0 errors, 20 warnings). Import checks passed for all eight frame timing midpoints, loop wrap and ground anchors. Spore runtime smoke suite completed with zero failures; actual game-camera idle screenshot: Logs/SporeMushroom/stage00-spore-idle.png.
