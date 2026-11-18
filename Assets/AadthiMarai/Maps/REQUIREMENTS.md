# Jungle and temple map requirements

User request, 2026-11-14:

- Scan the existing JungleFreshStart jungle and the integrated temple, including their real layout, paths and landmarks. Build the map from that scan so the player can use it to navigate.
- Show a digital map in a box at the top of the game screen.
- Provide a paper-style field map associated with the character's backpack, with a physical stored map detail on the bag.
- Show the character's current position automatically and keep it updated as the character moves.
- Allow dragging/panning the map. The user clarified that dragging means exploring the map, not dragging the player to a destination.
- Keep the jungle/temple geometry, tree collision rules, F door control, E katana, running, jumping, sliding and camera behavior intact.
- Keep these requirements in project notes for future work.

Implementation choices: M unfolds/folds the paper map, B opens the backpack map pocket, Esc closes the open map/pocket, wheel zooms, and Locate recentres on the live player marker. North stays at the top. Panning does not move the character.

2026-11-16 refinement: smaller on-screen map and more navigation detail. Minimap scaled to 80%; paper atlas to 88%. Add surveyed waterfall pools, distinct gate/temple/approach keys, zoom-level landmark names, live heading, altitude and nearest-landmark distance.
