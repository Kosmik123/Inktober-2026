# Relic (day 2): game memory

Specific to the Relic game. Shared knowledge is in `memory.md`.

## Branches and pages

- Branch prefix `2-relic/`, integration branch `2-relic/main`.
- itch.io page: https://kosmik123.itch.io/inktober-2026-relic (butler target `kosmik123/inktober-2026-relic`, channel `web`). The apple test page is not for this game. Build and push only when the user says so (as of 2026-11-21 the user said "not a deploy yet").

## Deployed builds

- 2026-11-21: `relic/test-ui` (commit 4883e4e) pushed to `kosmik123/inktober-2026-relic:web` (first build on that page, 12.7 MiB). Stone blocks, animations, size fields, new game button, canvas 1000x1000.
- 2026-11-21: `relic/orbit-mmb` (commit 0de0246) pushed to `kosmik123/inktober-2026-relic:web` (12.95 MiB). Middle mouse button orbits the camera too.
- 2026-11-22: `relic/snake-motion` (commit 742fa59) pushed to `kosmik123/inktober-2026-relic:web` (12.64 MiB patch). Camera framing to the grid size, selectable blocked-piece motion (HUD toggle), pieces fly 20 cells away.
- 2026-11-30: `relic/levels` (commit 41b7e9c) pushed to `kosmik123/inktober-2026-relic:web` (12.64 MiB patch). Nine levels with relics and saved progress, left-mouse orbit in WebGL, ball joints, procedural meshes, shifted body stones, stone sound assets.
- 2026-11-30: `relic/guardians` (commit a875d0d) pushed to `kosmik123/inktober-2026-relic:web` (12.60 MiB patch), to test phone performance: pulsing relic emission, background puzzle generation, two U-shaped relic guardians, size fixes.
- 2026-12-02: `relic/lighting` (commit dba0c1b) pushed to `kosmik123/inktober-2026-relic:web` (13.35 MiB patch): fill light from below, no snake shadows, snakes never point at themselves.
- 2026-12-27: `relic/victory-lighting-hud-cleanup` (commit 3eafa8e) pushed to `kosmik123/inktober-2026-relic:web` (13.16 MiB patch; 13 MB, 0 errors, 120/120 EditMode tests passed): victory camera & spinning relic, warm 1500 K fill light, snakes cast shadows without receiving, no self-pointing snakes, BumpMode removed, Reset Button hidden.

## Design decisions

- 3D "arrows" puzzle in a 5x5x5 voxel volume (the size is set in the test UI). Bent snake-like pieces fill the volume, a golden relic cube sits in cell `size/2`. Clearing every piece reveals the relic.
- **Removal is all-or-nothing**: a piece can be removed only when the whole line from its head to the edge of the grid is clear (its own body does not block, the relic does). A blocked piece does not move, it only bumps. Partial sliding (several clicks per piece) was discussed and put off as a possible later variant, because it needs a state-graph solver or a reverse generator. Ask before changing the rule.
- Pieces never aim through the relic.
- The pieces are rigid stone blocks (chamfered cubes, a pyramid-shaped head), grey with washed-out tints (terracotta, turquoise, ochre, patina), not organic bending meshes. The relic is the only saturated gold. The user polishes the look themselves.
- Removal animation: the stones slide along the path of the piece and straight out of the grid, one behind another, without turning. A blocked piece bumps toward what blocks it and back. The logic removes the piece at once; the animation is only the view.
- Removed pieces keep flying straight out for `flyAwayDistance` (20) cells past the grid edge before they disappear (user's wish: they fly far away).
- A blocked piece moves through all free cells up to what blocks it and back (a touching piece nudges `nudgeDistance`, 0.1). The `BumpMode` enum, the `Nudge` mode, and the test button were removed (user's decision, 2026-12-27).
- Camera framing fits the grid size only (no zoom input, by the user's decision).
- Joints (user's choice, 2026-11-28): a faceted ball halfway between neighboring stones of a piece, in the piece tint, so the pieces read as snakes. It rides the path at index `i + 0.5`. `PuzzleView.jointSize` (0 hides the joints) and `jointMesh` (`SphereProceduralMesh`, 1 cell across) are the settings; the look is not approved yet.
- Body stones lie at a random point inside a ball of radius `PuzzleView.positionJitter` (0.05 cell) around their cell center; heads stay centered and every joint stays halfway between its two stones (user's idea, 2026-11-30). Only the visuals shift: the grid, picking and paths do not.
- The relics glow with a pulsing emission (user's wish, 2026-11-30): `RelicEmissionPulse` on the base `Relic` prefab multiplies each material's own emission color through a `MaterialPropertyBlock`; no custom shader.
- The procedural stone meshes have box-mapped UVs and tangents (`FlatMeshBuilder`): one mesh unit is one UV unit, the middle of a side is the middle of the texture. Every block shows the same part of the texture; a random `_BaseMap_ST` offset per stone was mentioned as an option, not done.
- Removed pieces dissolve by dithering over the last `fadeDistance` (12) cells of their flight (user's wish, 2026-11-30). Only the dissolving stones switch to a material of `Shaders/DitherFadeLit.shader`, which copies the stone material (base map and color, normal map, metallic, smoothness, fog) and stays opaque. If the stone material gets other features (emission, occlusion, a custom shader), the fade shader has to learn them too.
- Winning (user's design, 2026-11-30): the player has to tap the relic once no piece is left in the grid; earlier the relic only shakes (`RelicRotation`, Y angle curve). A won round: `VictoryCamera` switches off `PuzzleInput` and the camera fit, moves FOV and local Z (minus the distance to the relic) from their current values to end values along two curves, while the relic spins; the won panel appears when the camera arrives.
- Snakes cast shadows (on the walls and the floor) but receive none, no shadow map on the stones (user, 2026-12-02, reversing the first version). `Arrow Lit` has Receive Shadows off. The dissolving stones switch their casting off, because the fade shader has no shadow pass. A second directional light, `Fill Light` (no shadows, white color with color temperature 1500 K, intensity 0.7), shines from the opposite side of the main light, from below, like a torch fire in temple ruins.
- A snake never points at itself (user, 2026-12-02): players read a head whose line runs through its own body as a deadlock. `ArrowPiece.PointsAtItself`; the generator skips such orientations. The rule of the grid is unchanged (own cells never block), the generator just never makes such pieces.
- No Bloom, no hint highlighting for now.

## Levels (user's decisions, 2026-11-30)

- 9 levels, sides in any order: 5x5x5, 5x5x7, 5x5x9, 7x7x5, 7x7x7, 9x9x5, 7x7x9, 9x9x7, 9x9x9. Relics in order: Frog, Fish, Turtle, Bird, Lizard, Snake, Monkey, Head, Sun.
- The screen aspect turns the grid when a round starts: landscape gets the two longest sides as X and Z, portrait the longest as Y (`GridOrientation`).
- Every round is a new random puzzle. Solving a level unlocks the next; the number of solved levels is in `PlayerPrefs` (`Relic.CompletedLevels`, reset with the context menu of `LevelProgression`).
- Data: `Level` assets and `Level Set` in `Assets/_Project/Levels`. Scene: `Level Progression` and `Relic View` (shows the relic of the current level at the origin).
- Level selection (`LevelSelectPanel`) opens at startup (`openOnStart = true`, cannot be closed until a level is clicked; `GameFlow.startRoundOnStart = false`) and shows a 3x3 grid of levels: a relic thumbnail (spinning on hover) when completed, a `?` mark when unlocked but unsolved, and a lock icon when locked. The first round starts when the player clicks a level; `LevelProgression` pre-generates the current level in the background while waiting. The relic showcase (gallery) comes later.
- The size fields stay in the HUD as a hidden testing tool (`Size Fields` object switched off).
- Generation speed is not a concern (user's decision).

## Controls

- One global input component, not a handler per piece. Left click or a quick tap (under 0.5 s, little movement) removes a piece. Dragging orbits the camera around the relic: in the WebGL build with the **left** mouse button (or a finger), in standalone builds with the **right or middle** mouse button (or a finger) — user's decision, 2026-11-30 (`PuzzleInput`, `simulateWebInEditor` to try the web way in the editor). While orbiting, the rotation equals the pointer movement (no joystick). A press that starts on the interface is ignored by the puzzle.

## Architecture

- `ArrowGrid` is plain C# (with events); `PuzzleBoard` wraps it and raises `OnGridCreated`, `OnPieceRemoved`, `OnRemovalBlocked`; `PuzzleView` builds stones and runs the animations; `GameFlow` keeps Ready, Playing, Won (a generic reusable GameFlow is a future idea).
- Generator: cuts the volume (minus the relic) into random self-avoiding paths, then simulates the solution ("peels" pieces that have a clear ray) so every puzzle is solvable; holes only when filling fails after the attempts. The alternative the user suggested (place pieces from the last removed to the first, each with a clear ray) is valid; it was not chosen because pockets cut off from the edge could not be filled. Could be tried as a second mode.

- Background generation (2026-11-30): WebGL has no C# threads, so `ArrowPuzzleGenerator.GenerateInSteps` is cut into short steps and `PuzzleBoard` spends `backgroundBudget` (4 ms) of every frame on `PreparedPuzzles`. While a round is played, `LevelProgression` asks for the next level, then a new puzzle of the current one. A prepared puzzle with the sides in another order is turned (`GridTurner`); an unfinished one is finished at once. The first level at start is still generated at once.
- Relic guardians (user's idea, 2026-11-30; burying chosen over a cocoon): two 5-cell U pieces (`RelicGuardians`) cover the six sides of the relic and never block each other. The generator takes them last in the simulated solution, with the end that is buried deepest, and keeps the full grid with the largest share of pieces that must go before the first guardian (`BurialDepth`), up to `burialGoal` 0.5 or all 40 attempts. A grid needed at once is searched for `immediateSearchTime` (200 ms), then until it has no holes.
  Measured in the editor, 10 seeds, mean share / mean time at 40 attempts: 5x5x5 31% / 0.12 s, 7x7x7 40% / 0.5 s, 9x9x9 49% / 2.1 s (at 1 attempt: 7-18%, and some grids have holes).

## Measured: generation time (editor, 30 seeds)

3x3x3 0.6 ms; 5x5x5 22 ms (one 369 ms spike); 7x7x7 59 ms; 8x8x8 199 ms (max 638 ms), all filled without holes. 10x10x10 mean 2.1 s (max 13 s); 12x12x12 25 s with holes in most seeds. Generation blocks the main thread. `PuzzleBoard.SetSize` clamps every axis to 1..12.

The user sees much shorter times than the table above (2026-11-30): 9x9x9 a fraction of a second, 11x11x11 under 2 s. This is the user's rough impression, **not an accurate measurement** (they did not time it precisely). Do not raise generation speed as a risk without a new measurement.

## HUD

The level number (hidden until a level is loaded) and a Levels button at the top, an FPS counter in the bottom left corner, a "Relic found!" panel on win. The `Restart Button` (New game), `Reset Button`, and `Size Fields` are hidden in the HUD prefab.

## Open items

- Camera framing (`GridCameraFit`) fits the whole grid at any size and aspect; the look of it was not seen in Play Mode.
- On a phone the TMP input fields may not open the on-screen keyboard in WebGL; the fallback is +/- buttons.
- Nothing about the look, the touch controls or the UI was seen in Play Mode or on a phone by the agent.
