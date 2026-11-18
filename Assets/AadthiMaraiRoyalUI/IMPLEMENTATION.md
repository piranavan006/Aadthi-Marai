# AADTHI MARAI — Current Unity UI

Open Assets/AadthiMaraiRoyalUI/Scenes/RoyalManuscriptUI.unity in D:/game unicom/newwww/ui.

Current flow:

**Account → Name → DOB/Age → Main Menu → PLAY → CONTINUE / NEW GAME**

Returning completed Guests go directly to the Main Menu.

- [PLAY_MENU_REPORT.md](PLAY_MENU_REPORT.md): new choices, preserved visuals, changed files, backup, verification and checkpoint integration.
- [ONBOARDING_REPORT.md](ONBOARDING_REPORT.md): Guest setup, profile/localization and social-login status; its older direct-PLAY behavior is superseded.
- [SOCIAL_LOGIN_SETUP.md](SOCIAL_LOGIN_SETUP.md): remaining Google/Facebook app/SDK/provider setup.
- [REFERENCE_UI_REPORT.md](REFERENCE_UI_REPORT.md): reused reference artwork.

Guest/profile UI works. A real adventure scene still needs to be added and assigned. The gameplay bootstrap must consume the provided Continue checkpoint payload. These scene/save handoffs were verified with an isolated QA target.

