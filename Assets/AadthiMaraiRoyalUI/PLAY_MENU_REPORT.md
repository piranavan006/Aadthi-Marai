# AADTHI MARAI — Continue / New Game menu

Updated 18 November 2026 in the connected Unity project:
D:/game unicom/newwww/ui

Open scene: Assets/AadthiMaraiRoyalUI/Scenes/RoyalManuscriptUI.unity

## Implemented

After completed account/profile setup:

Main Menu → PLAY → CONTINUE / NEW GAME / BACK.

- CONTINUE resumes from checkpoint data saved for the current Player ID. With no valid save it remains visible but inactive, with a localized explanation.
- NEW GAME starts the configured adventure scene.
- An existing saved adventure triggers a royal confirmation panel before replacement.
- Cancel keeps the saved adventure and returns to the choices.
- A missing destination never deletes the saved adventure.
- Confirmed New Game clears the old adventure checkpoint only after the destination loads successfully. Profile, nickname, DOB, Player ID, language and audio settings remain intact.
- BACK returns to the original Main Menu.
- English, Tamil and Sinhala labels, confirmation text and messages update immediately.

The current scene's account-first startup is unchanged. No account is pre-completed for testing.

## Visual preservation

The choices reuse the existing Home background, golden title, subtitle, frame, exact button sprites, 650×112 button size, 36 pt labels and RoyalHover behavior. The shared logo retains the Home position and dimensions on the new Play Options screen. The confirmation reuses the existing royal parchment confirmation layout.

SHA-256 comparison against the pre-change backup confirmed identical bytes for:
- Art/Reference/Background.png
- Art/Reference/Logo.png
- Art/Reference/Panel.png
- Art/Reference/Button.png

No replacement artwork was generated or imported. Existing reference artwork remains provisional artwork, as documented previously.

## Save / gameplay contract

RoyalAdventureSaveStore stores an actual checkpoint payload supplied by gameplay, scoped to Player ID. Menu visits, profile completion and clicking PLAY do not fabricate progress.

The connected UI project still has no actual adventure scene/controller or existing gameplay save system. RoyalUI.gameplayScene is still empty. NEW GAME therefore displays the existing missing-level message until the real gameplay scene is added to the build scene list and assigned.

A local checkpoint transport and launch request are now available. The real gameplay bootstrap must restore the payload; it is not automatically applied to hero controllers.

In the gameplay bootstrap's Start method:
1. Call RoyalAdventureSession.TakePendingLaunch().
2. For Continue, restore the actual game state from request.CheckpointJson.
3. For NewGame, create the normal initial state.
4. When the gameplay system reaches an actual checkpoint, call RoyalAdventureSaveStore.SaveCheckpoint(playerId, activeScenePath, serializedGameState).

Example integration points:

```csharp
var launch = RoyalAdventureSession.TakePendingLaunch();
if (launch != null && launch.Mode == RoyalAdventureLaunchMode.Continue)
{
    // Restore your real gameplay state from launch.CheckpointJson.
}

// At a real checkpoint, after the gameplay scene has started:
RoyalAdventureSaveStore.SaveCheckpoint(
    playerId,
    UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
    UnityEngine.JsonUtility.ToJson(actualGameState));
```

The adapter/controller that applies actualGameState belongs to the gameplay project and has not been invented or attached here. Hero animations/controllers were not modified.

## Verification

96/96 frame-paced Play Mode checks passed, covering the previous onboarding/navigation/settings behavior and the new menu.

New coverage:
- PLAY opens the choices before loading a level.
- No save disables Continue.
- Matching Home branding and identical button sprite.
- New Game missing-level handling.
- Player-scoped checkpoint data and valid-save Continue availability.
- Saved-level-unavailable handling without data loss.
- New Game confirmation and Cancel.
- Missing destination cannot erase a checkpoint.
- Malformed save does not enable Continue.
- English/Tamil/Sinhala labels and font coverage.
- Play Options and confirmation controls stay inside 1920×1080 and 1280×720.
- Actual QA-scene New Game loading.
- Actual QA-scene Continue loading with the exact saved checkpoint payload passed to gameplay.
- Confirmed New Game clears only the adventure checkpoint after successful loading.
- Profile is preserved.
- Repeated New Game / Continue loads leave one active EventSystem.

QA used the explicitly labeled RoyalOnboardingLoadTarget_QA scene. It is not a real adventure level. The original build scene list and user preferences were restored, and temporary checkpoint data was removed.

The cloned buttons' hover script references were normalized to the existing RoyalHover.cs asset so the scene reloads without missing/runtime-script references.

Evidence under Verification/Onboarding/:
- OnboardingChecks.txt (96 current checks)
- PlayOptions1920.png
- PlayOptions1280.png
- PlayOptionsTamil1920.png
- PlayOptionsSinhala1920.png
- NewGameConfirm1920.png
- NewGameConfirm1280.png
- UnchangedArtworkHashes.txt
- PreferenceSnapshot.json
- ConsolePlayMenuFinal.json

## Changed files

Relative to D:/game unicom/newwww/ui/:

Created:
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalAdventureSave.cs
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalPlayMenu.cs
- Assets/AadthiMaraiRoyalUI/Scripts/Editor/RoyalPlayMenuBuilder.cs
- Assets/AadthiMaraiRoyalUI/PLAY_MENU_REPORT.md

Modified:
- Assets/AadthiMaraiRoyalUI/Scenes/RoyalManuscriptUI.unity
- Assets/AadthiMaraiRoyalUI/Prefabs/RoyalUIRoot.prefab
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalUI.cs
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalAccountFlow.cs
- Assets/AadthiMaraiRoyalUI/Scripts/ReferenceUIStyle.cs
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalIndicText.cs (null-text initialization guard)
- Assets/AadthiMaraiRoyalUI/Scripts/RoyalOnboardingPlayChecks.cs
- Assets/AadthiMaraiRoyalUI/IMPLEMENTATION.md
- Assets/AadthiMaraiRoyalUI/ONBOARDING_REPORT.md (superseded PLAY behavior note)
- Assets/AadthiMaraiRoyalUI/Verification/Onboarding/ (current test evidence)

Unity-generated .meta files are included. Artwork, original scenes and gameplay assets/controllers/animations were not changed. The final build list retains only the UI scene and the original SampleScene; the QA scene is excluded.

## Backup

D:/game unicom/newwww/ui/RoyalUIBackups/BeforePlayChoices_20261117_232815.zip

Filename uses the host UTC clock. This is the complete dedicated UI folder before these changes.


Final reload verification: 96/96 checks passed after reopening the saved scene; Console returned zero errors and zero warnings. Play Mode stopped.
