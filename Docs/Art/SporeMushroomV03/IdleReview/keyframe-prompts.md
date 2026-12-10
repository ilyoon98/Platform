# Idle preview

Approved baseline: ../Review/idle-32.png. Exact baseline copies at 00 and 13.

Identity: asymmetric purple cap; two golden spots; two narrow yellow eyes; cream bean body; small attached feet; no arms, props, or detached effects.

Model-generated key poses 02 settle, 05 rise, 08 settle, 11 neutral recovery. Inbetweens generated as a shared sheet in order 01,03,04,06,07,09,10,12. Prompt constraints: preserve baseline identity, 32x32 logical grid, transparent equal cells, fixed feet, subtle one-pixel breathing, no redesign, no shadows or effects. One intermediate generation with a white background was rejected.

Local processing only: fixed-cell nearest-neighbor sampling to 32x32; shared +1 pixel vertical alignment for generated frames; sheet packing; GIF encoding with a shared source-derived palette. PNG endpoints preserve the original file exactly. No scripted pose deformation.

14 frames at 140 ms each, 1.96 second loop. Preview is enlarged 12x with nearest-neighbor pixels on white. All source PNGs remain transparent. This is a model-redrawn motion draft for visual review, not a claim of pixel-identical intermediate contours. Foot baseline y30 verified in every frame; GIF's 14 frames decode successfully; first/last PNG hashes match. Game assets and code were not changed.
