using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
namespace AadthiMarai.Royal {
// Implement this adapter with the platform's official Google/Facebook SDK.
// Google supplies an ID token; Facebook supplies an access token.
// Tokens must never be accepted from a player-editable text field.
public abstract class RoyalSocialTokenSource : MonoBehaviour {
 public abstract bool IsConfigured { get; }
 public abstract Task<string> AcquireTokenAsync(CancellationToken cancellation);
 public virtual Task<string> RestoreTokenAsync(CancellationToken cancellation) { return Task.FromResult<string>(null); }
 public virtual void SignOut() { }
}
}

