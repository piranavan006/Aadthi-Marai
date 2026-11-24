# Moderate ancient ruin damage and treasure discovery fixes

The approved temple layout and scale are preserved. This pass replaces selected architectural mesh references with new chipped/broken mesh assets; original mesh assets and original material assets are retained. New aged stone material copies add irregular grime and roughness using existing stone scans and restrained procedural weathering. This is artistic aging, not a scanned reconstruction of the reference temple.

Applied changes: 5,983 chipped masonry objects; 234 broken cornices; 86 damaged roof slabs; 41 eroded pillars; 301 missing decorative or high masonry pieces; 30 batched outer buildings refreshed from the damaged source modules. Added 130 fallen masonry pieces, two fallen pillar fragments and narrow surface fractures. Missing high stones and roof edges are visual damage; existing collision geometry is retained to preserve gameplay. Walkable floors and stairs remain intact. New rubble is decorative and kept clear of the treasure route.

Protection audit: 15,082 camera, player, environment and low route-collider components compared; zero changes. No existing trees, global lighting, treasure state, player/camera transforms or temple scale were changed.

The treasure chest was confirmed present and active at world position (147,6.3,239). It is indoors in the hidden vault behind the eastern hall and cannot be seen in an outside overview through the roof/walls. Its closed state is now illuminated by two standing lamps and local reflected lamp light.

Editor shortcut: Temple > Show Treasure Chest selects the real chest and frames its location in Scene View. In Play mode press H to toggle optional direction/distance hints to the next clue/route landmark; use E near the key or chest to interact. Hint directions follow the actual bridge and vault turns rather than pointing directly through walls. The chest remains locked until the sun key is collected.

Backup: workspace Backups/RuinDamage_20261027_134749/BeforeRuinDamage.unity
Audit and actual Unity renders: workspace TempleStoneEvidence/RuinDamageAudit.txt, DamagedTempleExterior.png and TreasureChest_Location.png.
