# Mushroom V03 jump, hit and death

The hit and death actions below are historical. Their applied replacements are documented in [Expressive hit and clattering-cap death](BOUNCE_REACTIONS.md). Jump remains unchanged.

Applied game assets use the existing neutral mushroom as their visual reference. These are compact 4 / 2 / 6-frame actions, not 14-frame interpolated sequences.

| Action | Frames | Runtime |
|---|---:|---|
| Jump | 4 | Takeoff briefly, rise and fall held by velocity, landing held 140 ms. Physics supplies world movement. |
| Hit | 2 | Recoil 120 ms, exact neutral recovery 80 ms. Committed attacks keep presentation priority. |
| Death | 6 | 80, 100, 120, 140, 160, 300 ms; holds collapsed final pose, removed at 900 ms. No loop. |

All transparent frames are native 32×32 with a shared eight-color subject palette and bottom baseline y30. The existing x16 / bottom-row30 anchor and world scale are retained. The jump GIF illustrates poses only; its flight timing is controlled by physics in game. The hit preview adds a 600 ms neutral hold between demonstrations; this pause is not part of the in-game reaction.

Validation: Windows player build passed (0 errors, 20 warnings); all 81 spore runtime checks passed. Game-camera jump, hit and final-death screenshots were inspected. Timing, fixed foot anchors, last-frame holding and pause/removal behavior were checked.

## Production

Whole-character poses were generated using the built-in image_gen tool. Local processing only sampled equal cells with nearest-neighbor filtering, removed low-alpha background haze, quantized the shared palette, registered the feet at y30, and packed PNGs and GIFs. No scripted pose deformation, limb drawing or interpolation was used. Hit uses the first generated recoil pose followed by the existing neutral frame. Intermediate generation sheets remain outside these final directories.

The importer `PrototypeSporeIdleBuilder` imports JumpReview, HitReview and DeathReview along with idle/walk/attack. Rebuilding through the mushroom menu preserves all six V03 action clips. The shader/material and separate projectile/mist assets remain shared.

## Prompt set

Shared identity: exact reference SD mushroom; asymmetric purple cap, large pale-gold spot at screen-left and small spot at screen-right, dark-plum continuous one-logical-pixel outline, dark underside with two visible vertical yellow eyes toward screen-right, cream bean belly, tan left shade, two attached stub feet, no arms. Fixed screen-right three-quarter view, logical 32×32 equal cells enlarged with crisp edges, same apparent scale, center x16 and lowest foot at y30. Complete silhouettes, transparent gutters, flat reference colors, no text, borders, weapons, shadows or particles. Preserve back-of-cap and toe outlines.

Jump: four poses in a 2×2 grid: squat takeoff, taller/narrower rising body, near-neutral falling pose with feet ready, wider low landing squash. Keep each pose on the same baseline; do not draw trajectory or world translation.

Hit: four candidate poses in a 2×2 grid: small backward recoil, deeper recoil, recovery, neutral. Retain eye shapes; no scream, stars or painted damage flash. Final selection uses only first recoil and the exact existing neutral to avoid unnecessary motion chatter.

Death: six poses in a 3×2 grid: recoil, sag, body collapse, deep collapse, settling cap, final collapsed heap with small cream body and feet visible. Cap stays attached and keeps its markings; eyes close during collapse. Never return to standing. Correction pass requests no haze, bloom or ground lighting and a hard continuous outer outline.
