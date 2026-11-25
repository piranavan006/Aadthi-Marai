using UnityEngine;
using UnityEngine.SceneManagement;

namespace AadthiMarai.Royal
{
    [RequireComponent(typeof(RoyalUI))]
    public sealed class RoyalLoginMusic : MonoBehaviour
    {
        RoyalUI ui;
        AudioSource source;
        string loginScenePath;
        void Start()
        {
            ui=GetComponent<RoyalUI>();
            source=ui.musicSource;
            loginScenePath=gameObject.scene.path;
            if (!source) return;
            source.playOnAwake=false;
            source.loop=true;
            source.spatialBlend=0f;
            RefreshPlayback();
        }
        void Update() { RefreshPlayback(); }
        void RefreshPlayback()
        {
            if (!ui || !source || !source.clip) return;
            bool shouldPlay=(ui.currentScreen=="Account" || ui.currentScreen=="PlayOptions" || ui.currentScreen=="NewGameConfirm") && SceneManager.GetActiveScene().path==loginScenePath;
            if (shouldPlay && !source.isPlaying) source.Play();
            else if (!shouldPlay && source.isPlaying) source.Stop();
        }
    }
}

