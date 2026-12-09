using UnityEngine;
namespace AadthiMarai.GuardianAI
{
    [CreateAssetMenu(menuName = "Aadthi Marai/Ancient Guardian settings")]
    public sealed class GuardianSettings : ScriptableObject
    {
        public string endpoint = "http://127.0.0.1:11434";
        public string model = "llama3.2:3b";
        [Range(15, 180)] public int timeoutSeconds = 75;
        [Range(0, 40)] public int gpuLayers = 0;
        [Tooltip("Enable only after testing a model that reliably answers in Tamil. Otherwise use the verified Tamil knowledge records.")]
        public bool generateTamilWithModel;
        public bool installInTemple;
    }
}
