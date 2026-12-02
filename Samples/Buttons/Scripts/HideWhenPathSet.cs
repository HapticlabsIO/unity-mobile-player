using UnityEngine;

namespace Hapticlabs.Player.Samples
{
    /// <summary>
    /// Hides its GameObject once the watched <see cref="HapticlabsCustom"/> references a haptic file
    /// for the platform it runs on. Used by the sample's warning, which asks to set one.
    /// </summary>
    public class HideWhenPathSet : MonoBehaviour
    {
        [SerializeField] private HapticlabsCustom custom;

        private void Awake()
        {
            if (custom != null)
            {
                gameObject.SetActive(!IsPathSet(Application.platform, custom.androidPath, custom.iosPath));
            }
        }

        /// <summary>
        /// Whether a path is set for <paramref name="platform"/>. Platforms without custom haptics of
        /// their own, such as the Editor, count a path for either mobile platform.
        /// </summary>
        public static bool IsPathSet(RuntimePlatform platform, string androidPath, string iosPath)
        {
            switch (platform)
            {
                case RuntimePlatform.Android:
                    return !string.IsNullOrWhiteSpace(androidPath);
                case RuntimePlatform.IPhonePlayer:
                    return !string.IsNullOrWhiteSpace(iosPath);
                default:
                    return !string.IsNullOrWhiteSpace(androidPath) || !string.IsNullOrWhiteSpace(iosPath);
            }
        }
    }
}
