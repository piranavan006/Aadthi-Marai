# Jungle Temple Explorer

Open Assets/Temple/Scenes/JungleTempleExplorer.unity and press Play.

Click the Game view to capture the mouse. WASD: walk. Mouse: look. Left Shift: run. Space: jump. F: torch. Escape: release mouse. R: return to the jungle approach.

This version enlarges the actual temple architecture to a roughly 350-metre-wide precinct, with a roughly 120-metre main gateway. It replaces the oversized open landscape with dense surrounding jungle, curved ancient trees, roots, lianas, fern undergrowth and cool fog. The centre approach, gateway, pillared hall and hollow sanctuary form a continuous first-person route.

The scene contains a CharacterController player, colliders on the terrain and temple architecture, continuous threshold steps, an open sanctuary door, interior floor/ceiling, offering altar, torch and warm interior lamps. The sacred interior intentionally has no placeholder capsule deity statues.

JungleTempleExplorer.cs implements movement using the installed Unity Input System. JungleTempleBuild.cs creates the scene and includes a runtime route-verification facility; this is disabled for normal play.

The vegetation remains procedural geometry, not scanned trees. Existing Poly Haven materials retain the credits documented in ../Photographic/README.md.
