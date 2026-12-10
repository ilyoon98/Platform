# Capture study 01 — resistance pose

`resist-pose-v01.png` is a generated concept/key-pose preview, not an imported game sprite or animation. No runtime assets or code were changed for this study.

Maintains the current courier's ivory hair/ears/tail, amber eyes, red scarf, teal jacket, charcoal trousers, boots and messenger bag. The character kneels with one boot planted, covers the nose/mouth with one hand and pushes outward with the other. This demonstrates resistance with the existing high-resolution SD direction; a native-pixel remake is not necessary for this performance.

Generated with built-in image_gen using the approved concept and current idle body as references. No procedural pose drawing or runtime rig deformation was used. This first concept still needs approved hand/shoulder assignment, final 576x576 registration, clean alpha edges and in-game-scale review before animation/import. Soft low-alpha edge haze in the generated preview is not a desired in-game effect.

Prompt: one full-body active-resistance key pose of the exact adult 2.5-head SD cat courier, screen-right three-quarter view, one knee down and rear boot planted, torso leaning away from incoming spores, one open palm braced forward and the other hand covering nose/mouth without hiding eyes. Ears slightly back, strained brows, low tense tail, original clothing intact and both arms/legs/ears plus one tail present. No enemy, spores, ropes, weapon, gore, UI or background. Keep high-resolution pixel-styled cel shading and dark angular outline; not a 32x32 conversion. Full silhouette inside transparent margins.

## Skill search

The public skills.sh leaderboard and `npx skills find "sprite animation"` were consulted. Search reported `layerai/skills@layer-sprite-animation` at about 2.6K installs and `scenario-labs/skills@scenario-sprite-animation` at about 1.7K. Repository pages showed roughly 11 and 5K stars respectively when checked. Layer's low repository adoption makes search popularity alone insufficient to prefer it. Scenario's repository describes a Scenario MCP-based production pipeline; this task already has local reference-guided generation tools.

Sources: https://github.com/layerai/skills and https://github.com/scenario-labs/skills . No external skill was installed. Optional Scenario command: `npx skills add scenario-labs/skills@scenario-sprite-animation`.

For the current work, installed 2dimg2motion and art-consistency fit the identity-preserving raster-pose pipeline. pixelcore contributes silhouette/cluster/scale review, not its procedural WebGL renderer. See DECISIONS.md for style findings and the remaining paired-animation plan.
