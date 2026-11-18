# Darker jungle mood — 2026-11-02

The current SacredJungleShivaTemple scene uses a separate subdued overcast sky material. Original sky asset preserved. Sky exposure changed from 0.9 to 0.38 with a cool grey-blue tint; directional light intensity changed from 1.05 to 0.72. Ambient sky/equator/ground lighting is reduced to (0.16,0.20,0.21), (0.078,0.108,0.10), (0.035,0.045,0.035), with ambient intensity 0.58. Fog is neutral blue-green-grey (0.105,0.145,0.15), exponential-squared density 0.00135.

The goal is a darker shaded jungle with readable temple silhouettes and warm existing route lamps. Lamp settings, materials on architecture/vegetation, geometry, wind, cameras, colliders and quest scripts are unchanged. These are scene lighting settings; they do not transfer with the jungle-only prefab automatically.

Backup: workspace `Backups/DarkerJungleMood_20261102/BeforeDarkerMood.unity`; original settings are in `LightingBefore.txt`. Actual Unity views were inspected at the user's current Scene View angle and the temple approach. Evidence: `TempleStoneEvidence/BeforeDarkerMood.png`, `DarkerJungle_CurrentAngle.png`, `DarkerJungle_Approach.png`. Updated sky material and scene were saved.
