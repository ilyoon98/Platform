# First capture/resistance pose study (preview only)

Deliverable: one whole-character resistance key pose, no runtime integration.
Anchor: existing approved SD courier concept and current in-game SD body.

## Style assessment

Current courier body PNGs are 576x576. The assembled rig is rendered into a 1024x1024 point-filtered render texture. This is high-resolution pixel-styled SD artwork, not a native 32x32 sprite like the mushroom. Point filtering does not turn the source into a shared low-resolution pixel grid.

Retain character identity and current resolution for the first performance study. A full low-resolution remake is an art-direction choice, not a prerequisite for capture, struggle, execution or defeat animation. Replacing all movement and weapon articulation would be a separate scope.

## Identity lock

Adult anthropomorphic cat courier, approved 2.5-head SD proportions; ivory spiky hair/fur, triangular ivory ears with peach interiors, amber eyes, rust-red scarf, muted dark teal cropped jacket, cream undershirt, charcoal trousers, plain brown boots, diagonal brown messenger strap and pouch at rear hip, ivory tail. Two arms, two legs, two ears, one tail. Fully clothed. No weapon in this performance pose. No new accessories or costume changes.

## First pose

Screen-right three-quarter side view matching the game. The courier has dropped to one knee, back foot planted to push upward, torso leaning back against pressure coming from screen-right. Near arm braces forward at chest height with open palm, far hand shields nose/mouth from spores. Both arms remain visibly attached to the correct shoulders, hands separated. Ears pinned slightly back, narrowed amber eyes, strained brow, tail low and tense. Reads as active resistance rather than sleep or passive collapse. Empty space in front accommodates later enemy/effect layers. No monster, bonds, particles, background, text or violence in the first isolated pose.

## Production roles

- pixelcore: silhouette, pixel-cluster and readable-pose assessment only; its procedural WebGL pipeline is not used to claim a native pixel conversion.
- 2dimg2motion + art-consistency: reference-guided whole-character redraw and identity checks.
- Built-in image_gen: actual raster pose creation.

## Planned order

1. Courier capture onset and resistance key pose approval.
2. Courier resistance loop and escape pose.
3. Mushroom approach/capture pose and separate spore effect layer; shared contact markers.
4. Paired finishing choreography after failed resistance.
5. Defeat composition and optional illustration.

Game root/ground, facing, relative size, contact markers, event timings, and release/escape variants must be fixed before importing paired animation. Keep ordinary combat weapon IK disabled while a full-body performance clip is active.
