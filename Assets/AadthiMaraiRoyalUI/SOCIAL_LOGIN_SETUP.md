# Google / Facebook login integration

The current saved scene fully supports offline Guest setup. Google/Facebook buttons are visible but report unavailable until real token-source adapters and provider configuration are present.

## Current components

On RoyalUIRoot:
- RoyalAccountFlow: account choice, local profile setup and navigation.
- RoyalSocialAuth: official Unity Authentication bridge.
- RoyalSocialTokenSource slots: currently unassigned.

Official package installed: com.unity.services.authentication 3.9.0.

| Provider | Required SDK output | Bridge method |
|---|---|---|
| Google (including Gmail accounts) | Google ID token | SignInWithGoogleAsync |
| Facebook | Facebook access token | SignInWithFacebookAsync |

## Remaining setup

1. Decide the shipping platform. Use a supported official Google/Facebook platform SDK or an appropriate Unity integration to acquire the token above.
2. Configure the Google OAuth client/app and Facebook app for the correct package/bundle identifier, signing configuration and platform redirect requirements.
3. Configure the corresponding providers for this Unity project in Unity Dashboard → Authentication. Supply any server-side provider secrets only through the provider/Unity Dashboard configuration.
4. Implement one concrete RoyalSocialTokenSource subclass per provider. IsConfigured must only return true when that SDK/app setup is valid. AcquireTokenAsync should open the provider's genuine sign-in UI, return the appropriate token on success, return null or throw OperationCanceledException on cancellation, and honor the CancellationToken.
5. Optionally implement RestoreTokenAsync using the provider SDK's supported session-restoration mechanism. The default returns null and therefore requires explicit sign-in.
6. Implement SignOut to clear the provider's local session as appropriate. Attach the concrete components to RoyalUIRoot and assign them to RoyalSocialAuth.googleTokenSource / facebookTokenSource. Apply the same references to the saved scene and prefab.
7. Test on the actual target platform with the developer app's permitted test accounts and configured redirect/signing identity.

Never paste client secrets or provider tokens into chat, player-editable fields, PlayerPrefs or source code. The supplied UI has no password/token entry field and does not log tokens.

After token acquisition, RoyalSocialAuth initializes Unity Services, invokes the official provider sign-in API, and requires an authorized session and non-empty Unity PlayerId. RoyalAccountFlow creates/loads a local profile only after that check succeeds. A saved provider name by itself is insufficient to sign in.

Production QA still required: success, provider cancel/deny, offline failure, timeout, expired token, app restart/session restoration, account switch, sign-out and local-profile association. No live provider account was used during this implementation.

Official references:
- https://docs.unity.com/en-us/authentication/platform-signin/google
- https://docs.unity.com/en-us/authentication/platform-signin/facebook

