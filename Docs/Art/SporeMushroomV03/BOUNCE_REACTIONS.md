# Expressive hit and clattering-cap death

These replace the earlier HitReview and DeathReview clips. Final sources live in HitBounceReview and DeathClatterReview; the earlier previews are retained for comparison.

Hit has six 32×32 frames: impact, backward launch, airborne apex, descent, landing squash, exact neutral recovery. The first five poses use squeezed yellow `><` eyes. Holds are 50, 70, 90, 70, 60, 80 ms (420 ms total). Preview adds 600 ms of neutral between demonstrations. This is presentation recoil; it does not move the authoritative collision capsule or interrupt committed attacks.

Death has eight 32×32 frames: coil, jump, body tucked completely into cap, rear-first descent, rear-edge impact, front-edge impact, small reverse wobble, flat cap rest. Holds are 70, 100, 120, 90, 60, 60, 70, 250 ms (820 ms). The final pose stays until the existing 900 ms removal. Body/feet/eyes are absent after tucking. The cap retains both markings and its rigid silhouette. No sound effect was added; the plate-like impression comes from alternating contact and diminishing motion.

Fixed canvas anchor remains x16 / ground y30, but airborne poses retain their elevation instead of being normalized onto the floor. Import checks distinguish airborne indices 1–3 from grounded poses. Baseline registration is common across each sheet row; poses are never independently scaled or rotated by scripts.

Validation: Unity Windows build passed with 0 errors and 20 warnings. All 83 spore runtime checks passed, including elevated hit frames, held death end pose, pause, cleanup and unchanged attack/projectile rules. Game-camera hop and rocking-cap screenshots were inspected. Logs: Logs/SporeMushroom/bounce-build.log and bounce-player.log.

## Prompts and production

Built-in image_gen generated whole-character poses from approved-neutral-16x.png. Local processing is limited to equal-cell nearest-neighbor sampling, alpha cleanup, palette quantization, row registration, and PNG/GIF packing. No local drawing, procedural pose warping, or cutout rotation was used. Hit's final frame is the original neutral source.

Shared prompt lock: exact purple SD mushroom, large palegold left cap spot and tiny right spot, cream belly, two stub feet, darkplum continuous outline, no arms, screen-right facing, logical 32×32 equal square cells, fixed apparent scale, flat palette, transparent gutters, no particles or shadows.

Hit prompt: six poses in 3×2 cells, backward means screen-left; coil → launch → apex → descend → land → recover. Both yellow eyes become inward chevrons `><` in poses 0–4. Correction explicitly enlarges each chevron to 3 logical columns × 5 rows with one dark column between eyes, keeping them readable at native resolution. Feet rise above the common ground line in the airborne poses; last pose returns to reference eyes.

Death prompt: eight poses in 4×2 cells; jump first, retract the entire body/feet inside the cap, then fall rear-first. Screen-left rear edge touches before screen-right front edge. Alternate rear-low → front-low → smaller rear-low → flat, like a dropped plate settling. Do not squash the cap into a puddle or leave the cream body underneath. Preserve both gold markings; no eyes or feet after tucking.
