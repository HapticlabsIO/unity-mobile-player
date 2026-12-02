using Hapticlabs.Player.Samples;
using NUnit.Framework;
using UnityEngine;

namespace Hapticlabs.Tests
{
    public class HideWhenPathSetTests
    {
        [TestCase(RuntimePlatform.Android, "AndroidSamples/Button.hac", "", true)]
        [TestCase(RuntimePlatform.Android, "", "iOSSamples/Button.ahap", false)]
        [TestCase(RuntimePlatform.IPhonePlayer, "", "iOSSamples/Button.ahap", true)]
        [TestCase(RuntimePlatform.IPhonePlayer, "AndroidSamples/Button.hac", "", false)]
        [TestCase(RuntimePlatform.LinuxEditor, "AndroidSamples/Button.hac", "", true)]
        [TestCase(RuntimePlatform.LinuxEditor, "", "iOSSamples/Button.ahap", true)]
        [TestCase(RuntimePlatform.LinuxEditor, "", "", false)]
        [TestCase(RuntimePlatform.Android, "  ", null, false)]
        public void IsPathSet_ChecksThePathOfThePlatform(
            RuntimePlatform platform, string androidPath, string iosPath, bool expectedIsSet)
        {
            Assert.AreEqual(expectedIsSet, HideWhenPathSet.IsPathSet(platform, androidPath, iosPath));
        }
    }
}
