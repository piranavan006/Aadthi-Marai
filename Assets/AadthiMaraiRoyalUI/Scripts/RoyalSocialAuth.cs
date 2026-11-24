using System;
using System.Threading;
using System.Threading.Tasks;
#if AADTHI_UNITY_AUTH
using Unity.Services.Core;
using Unity.Services.Authentication;
#endif
using UnityEngine;
namespace AadthiMarai.Royal {
public sealed class RoyalSocialAuth : MonoBehaviour {
 public RoyalSocialTokenSource googleTokenSource,facebookTokenSource;
 public string CurrentProvider { get; private set; }
 public string CurrentUserId { get; private set; }
#if AADTHI_UNITY_AUTH
 public bool IsAuthorized => UnityServices.State==ServicesInitializationState.Initialized&&AuthenticationService.Instance.IsAuthorized&&!string.IsNullOrEmpty(CurrentUserId);
 RoyalSocialTokenSource Source(string provider) => provider=="Google"?googleTokenSource:provider=="Facebook"?facebookTokenSource:null;
 public bool IsAvailable(string provider) { var source=Source(provider);return source&&source.IsConfigured; }
 public async Task<string> SignInAsync(string provider,CancellationToken cancellation,bool restore=false) {
  var source=Source(provider);
  if(!source||!source.IsConfigured)throw new InvalidOperationException("ProviderNotConfigured");
  string token=restore?await source.RestoreTokenAsync(cancellation):await source.AcquireTokenAsync(cancellation);
  cancellation.ThrowIfCancellationRequested();
  if(string.IsNullOrWhiteSpace(token))return null;
  if(UnityServices.State!=ServicesInitializationState.Initialized)await UnityServices.InitializeAsync();
  cancellation.ThrowIfCancellationRequested();
  var auth=AuthenticationService.Instance;
  if(auth.IsSignedIn)auth.SignOut();
  if(provider=="Google")await auth.SignInWithGoogleAsync(token);
  else if(provider=="Facebook")await auth.SignInWithFacebookAsync(token);
  else throw new InvalidOperationException("UnsupportedProvider");
  if(cancellation.IsCancellationRequested){auth.SignOut();cancellation.ThrowIfCancellationRequested();}
  if(!auth.IsAuthorized||string.IsNullOrWhiteSpace(auth.PlayerId))throw new InvalidOperationException("NoVerifiedSession");
  CurrentProvider=provider;CurrentUserId=auth.PlayerId;
  return CurrentUserId;
 }
 public void SignOut() {
  if(UnityServices.State==ServicesInitializationState.Initialized&&AuthenticationService.Instance.IsSignedIn)AuthenticationService.Instance.SignOut();
  if(googleTokenSource)googleTokenSource.SignOut();if(facebookTokenSource)facebookTokenSource.SignOut();
  CurrentProvider=null;CurrentUserId=null;
 }
#else
 // Guest mode remains available until Unity Authentication and provider adapters are configured.
 public bool IsAuthorized => false;
 public bool IsAvailable(string provider) => false;
 public Task<string> SignInAsync(string provider,CancellationToken cancellation,bool restore=false) {
  return Task.FromException<string>(new InvalidOperationException("ProviderNotConfigured"));
 }
 public void SignOut() { CurrentProvider=null;CurrentUserId=null; }
#endif
}
}

