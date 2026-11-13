# Sun-Seal Treasure Hunt

Open the existing SacredJungleShivaTemple scene and press Play. Click the Game view to capture the mouse.

## Play
- WASD / mouse: walk and look; Shift: run; Space: jump.
- E: read an inscription, collect the sun key, inspect/unlock the chest.
- J: open/close the clue journal.
- F: toggle the existing player's torch.
- R: return to the jungle entrance (inventory and discoveries remain during the current run).
- Esc: release the mouse.

Start at the existing jungle approach. Enter by the oil-lit stairs, find the sun-marked inscription beside the central hall, and follow the three floor sun seals into the eastern pillar hall. A sun-shaped key rests on the last aisle's pedestal. Beyond the last pillars, a narrow stone passage leads to a hidden vault. Explore around the partition wall to discover the bronze-bound treasure chest. The chest stays locked without the key. Opening it animates the curved lid, reveals coins and jewels, plays a sound, and completes the objective.

The inscription provides clues and can be recorded in the journal. Reading it is optional; the chest requires the key. Interaction requires proximity, clear line of sight and an on-screen target prompt; it cannot be triggered from across a wall. The hunt resets when a fresh Play session begins.

## Additions
A separate root, TREASURE HUNT • sun seal trail and hidden vault, contains the new corridor, vault, clue objects, sun seals, guide lamps, chest, quest manager, audio and HUD. Existing buildings, trees, environment materials, player controller and cameras are preserved. The new passage connects to the raised eastern hall at the existing floor level. New static collision geometry is included.

Three runtime scripts: TempleTreasureHunt.cs, TreasureHuntPoint.cs, and the existing unmodified JungleTempleExplorer.cs. BuildTempleTreasureHunt.cs is an editor-only scene setup tool that refuses to duplicate an existing hunt.

The route uses original temple geometry for most of its length. The final vault is an added chamber at the eastern rear corner, separate from the Shivalingam shrine. There are no enemies or combat requirements.

All new props and sound effects are locally authored. Existing approved stone materials and Unity's bundled TextMeshPro font resources are reused. No paid assets or agreement-gated downloads were used. This is a playable exploration prototype; it does not add persistent save files, multiplayer, combat AI or an inventory menu.

Verification results and Unity renders are stored in the workspace TempleStoneEvidence directory. The scene backup is in Backups/TreasureHunt_20261026_135819/BeforeTreasureHunt.unity.

## Validation
The actual CharacterController completed the jungle approach, temple stairs, central hall, eastern bridge/aisle, hidden passage and vault. A no-key interaction correctly refused to open the chest. The player then physically returned to collect the key and came back to unlock it. This test covered approximately 900 metres including deliberate backtracking, with all three successful interactions, a 105-degree lid opening and the completion HUD verified. It did not teleport between route waypoints. Normal play follows a shorter route when the key is collected on the way in.

The chest was refined to suit the player's normal eye height, and coins/jewels remain visible after opening. The vault has carved wall pillars and a sun emblem. All new decorative vault details are non-blocking; the verified route collision remains intact.

Preservation audit at setup: 75,048 existing scene components checked, zero original component changes. Game state is saved fresh: key uncollected, chest closed. Quest progress is session-only.

## Discovery help and ruined appearance
Press H in Play mode to toggle direction/distance hints to the next clue or passage turn. A sun-marked tablet on the right of the central hall starts the trail. The closed chest has permanent local lamp illumination in its hidden eastern vault. In the Editor use Temple > Show Treasure Chest to select and frame the actual chest; outside overviews cannot see it through the vault roof.

The later ruin pass added chipped masonry, broken cornice sections, roof gaps and fallen stone props using separate mesh/material copies. After the damage pass, the actual CharacterController treasure test passed again over 899.1 metres including deliberate no-key chest refusal and key backtracking. Details are in TempleStoneEvidence/RuinDamage_GameplayVerification.txt.

## Rear treasury relocation — 2026-10-28
The chest now stands at (104, 6.3, 247), beyond the original vault. Walk around the broken partition, turn west through the opening in the quest vault wall, pass through the narrow lamp-lit passage, then turn toward the rear of the inner treasury. This adds roughly 50 metres of walking after the former chest position. The plinth, standing lamps, treasure glow and sun emblem moved with the chest; H guidance and the physical route check follow the new passage. Temple buildings, jungle, player and cameras outside the quest root were preserved (75,517 components checked, zero changes).

The actual CharacterController verification passed over 1,051.9 metres including deliberate no-key backtracking, key collection and unlocking the chest with a 105-degree lid animation. The saved scene starts fresh with a closed chest and an uncollected key. Evidence: TempleStoneEvidence/DeeperTreasureGameplayVerification.txt. Backup: Backups/DeeperTreasure_20261028/BeforeDeeperTreasure.unity. DeeperTreasureChamber.Apply is an idempotent editor tool for this scene extension.
