# Squash idle motion preview

32x32 PNG frames, 14-frame GIF, 1720 ms loop. Game not modified.

Identity source: ../Review/idle-32.png. Model-generated whole-character key poses and inbetween poses. Local operations only split equal cells, sample to native32 resolution, align baseline by one pixel for inbetween sheet, sequence generated poses, pack sheets and encode GIF. No procedural motion deformation.

Motion: neutral -> sink -> widest low belly -> upward rebound -> settle. All feet bottoms measured at y30. Cap top varies y1..7. Strong squash uses a broad, shortened cream belly. Timing holds the lowest and tallest poses. Reused suitable generated inbetween poses for coherent rise and recovery rather than following the generation's inconsistent chronological labeling.

Preview GIF uses one shared 8-color character palette (+white background) to reduce color shimmer. Original transparent PNGs retain source colors. First and last PNG are exact approved baseline copies. This is a revised visual draft; model-generated contours are not pixel-identical between poses.

Key prompt: four shared keyposes on transparent background. Preserve mushroom identity, asymmetric purple cap/two golden spots/two yellow eyes/cream belly/root feet. Sink by2pixels and broaden belly16; squash by5pixels with belly20wide6tall; rebound with narrow10wide14tall belly; settle. Fixed feet y30. No textures, gradients, shadows, effects, arms, blinking, or extra details. Inbetweens requested with progressively widening/narrowing belly and vertical cap motion using the original and keypose sheet as references.

Validation: 14 GIF frames decoded; 32x32 source canvases; stable baseline; exact loop endpoint copies. Preview enlarged12x nearest-neighbor.
