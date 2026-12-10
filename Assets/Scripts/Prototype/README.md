# Forest Courier · Stage 00

Open `Assets/Scenes/SampleScene.unity` in Unity and press Play. To build a Windows player, choose `Forest Courier > Build character preview`. The menu builds `Builds/ForestCourier/ForestCourier.exe`.

The SD character rig loads by default. Launch the Windows player with `--courier-v9`, `--courier-v8` or `--courier-v6` to compare earlier character art. The mushroom uses matching V03 32×32 idle, walk, attack, jump, hit and death animations with separate pixel projectile/impact assets. Attack frames are synchronized to the existing windup and recovery; jump follows physics, and death holds its final collapsed pose before removal.

- `A` / `D`: move
- `Shift`: run
- `Space`: jump
- `S`: crouch, or slide while running
- Mouse: aim
- Hold the left mouse button: attack
- `E`: pick up an item or use a nearby device
- `R`: reload
- Hold `Q`: slow time and choose a weapon with the mouse
- `Esc`: pause and access checkpoint restart

## 조작

See the [system design](../../../Docs/GAME_SYSTEM_DESIGN_WORKING.md) and [prototype acceptance checklist](../../../Docs/PROTOTYPE_ACCEPTANCE_CHECKLIST.md) for the game's rules.
