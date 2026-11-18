# Sacred Jungle Shiva Temple

Latest scene: Assets/Temple/Scenes/SacredJungleShivaTemple.unity.

This scene is a completely new temple, replacing the previous palace-like and stacked-gateway versions. The architecture spans approximately 440 metres across, with a large raised mandapam, side halls, connecting corridors, a broad 30-step staircase, a tall sanctuary tower, and a hollow walkable sanctum. Giant jungle trees, roots, lianas, ferns, mossy stone, pools and animated waterfalls surround the temple.

The sanctuary contains a rounded polished black-granite Shivalingam, elliptical yoni peetham, drainage channel, three vibhuti bands and a kumkum mark. Visible bronze oil lamps and standing kuthuvilakkus illuminate the route and shrine; their light flickers gently in Play mode. No placeholder capsule humanoids are used.

## Explore

Press Play, then click the Game view. WASD: walk. Mouse: look. Shift: run. Space: jump. F: torch. Escape: release mouse. R: return to the jungle entrance.

Runtime traversal was verified from the jungle approach through the staircase, open gateway, mandapam and sanctum doorway, ending near the Shivalingam. All seven route waypoints completed, covering 382.6 metres; the player remained grounded at the destination. The verification used the actual CharacterController, gravity, floor colliders and stairs; it did not teleport between waypoints.

## Files

- Assets/Editor/SacredJungleTemple.cs: new scene construction and final stone detailing.
- Assets/Temple/JungleTempleExplorer.cs: first-person controls.
- Assets/Temple/SacredTempleLife.cs: oil-lamp flicker.
- SacredTempleApproach.png and SacredTempleExterior.png in the project root: actual Unity exterior camera renders.
- SacredTempleShivalingam.png: actual Unity sanctuary render.

The reference images guide composition and atmosphere; no watermarked reference image is used as a game texture. This is editable procedural 3D architecture and vegetation, not a photogrammetric reconstruction.

Scanned material credits remain in ../Photographic/README.md. Additional moss scan: https://polyhaven.com/a/mossy_rock (Poly Haven CC0).

The previous temple scene files and superseded architecture prefabs were removed at the user's request. Shared textures, generated mesh resources and editor source files remain available.
