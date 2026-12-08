using UnityEngine;

namespace Hapticlabs.Player
{
    [AddComponentMenu("Hapticlabs/HapticlabsCustom")]
    public class HapticlabsCustom : MonoBehaviour
    {
        [Header("Hapticlabs Settings")]
        [Tooltip("Path to the Android haptic file within the Assets/StreamingAssets directory: an AHAP or vibration XML file, or a deprecated HAC file (e.g., AndroidSamples/envelope.xml if the file is located at Assets/StreamingAssets/AndroidSamples/envelope.xml)")]
        public string androidPath;

        [Tooltip("Path to the iOS AHAP file within the Assets/StreamingAssets directory (e.g., iOSSamples/Button.ahap if the file is located at Assets/StreamingAssets/iOSSamples/Button.ahap)")]
        public string iosPath;

        private void Reset()
        {
        }

        private void Awake()
        {
            // Preloaded, so that the haptics play with low latency
            HapticlabsService.Instance.PreloadHaptics(androidPath, HapticlabsService.StreamingAssetsPath(iosPath));
        }

        // Call this method to trigger haptic playback
        /// <summary>
        /// Triggers playback of the referenced haptic files using the service.
        /// </summary>
        public void TriggerHaptics()
        {
            HapticlabsService.Instance.Play(androidPath, HapticlabsService.StreamingAssetsPath(iosPath));
        }
    }
}
