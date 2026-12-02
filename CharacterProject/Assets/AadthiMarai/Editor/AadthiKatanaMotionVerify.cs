using UnityEditor;
public static class AadthiKatanaMotionVerify
{
    [InitializeOnLoadMethod]
    static void AfterReload()
    {
        if(!SessionState.GetBool("Aadthi.Katana.VerifyRequested",false))return;
        SessionState.SetBool("Aadthi.Katana.VerifyRequested",false);
        EditorApplication.delayCall+=Verify;
    }
    static void Verify() { AadthiKatanaRuntimeVerify.Start(); }
}
