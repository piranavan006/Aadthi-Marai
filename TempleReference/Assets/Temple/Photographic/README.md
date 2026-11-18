# Grand Temple Realism

Open Assets/Temple/Scenes/GrandTempleRealism.unity. This is the latest expanded temple scene.

Changes: three additional carved mandapam wings; a 310 x 160 metre outer forecourt; 1,807 softened stone meshes; world-space scanned albedo, normal and roughness/AO textures; photographed overcast sky; uneven surrounding terrain; improved shadow cascades and contact shading; ACES camera response and SMAA. The previous ruins scene remains available.

Ground camera render: GrandTempleRealism.png in the project root. Full layout render: GrandTempleLayout.png.

Rendering: global Volume on Natural photographic response, profile Natural camera response.asset. Main Camera has post-processing enabled and volume mask Default. Effects: ACES tone mapping, exposure +0.55 EV, contrast 8, saturation -8, vignette 0.12. View through Game view for the intended camera response.

This is still procedurally modelled architecture. Detailed deity sculptures, organically carved yali pillars and scanned tree models are not included; the result should not be described as a photogrammetric reconstruction or fully photorealistic.

## External assets

Scanned texture and HDR environment files downloaded from Poly Haven's public API. Asset pages and creator credits:

- https://polyhaven.com/a/old_stone_wall
- https://polyhaven.com/a/monastery_stone_floor
- https://polyhaven.com/a/rock_surface
- https://polyhaven.com/a/forest_ground_04
- https://polyhaven.com/a/overcast_soil

License: https://polyhaven.com/license (CC0). No image-generation render is used in the scene or in its verified screenshots.

The editable construction and rendering script is Assets/Editor/TemplePhotographic.cs; the world-space PBR shader is ScannedStone.shader. The script operates on the active ruins scene. It should not be run twice on the finished scene.
