using Hapticlabs.Player;
using NUnit.Framework;

namespace Hapticlabs.Tests
{
    public class AndroidFormatTests
    {
        [TestCase("iOSSamples/Button.ahap", "ahap")]
        [TestCase("iOSSamples/Button.AHAP", "ahap")]
        [TestCase("AndroidSamples/envelope.xml", "xml")]
        [TestCase("AndroidSamples/Button.hac", null)]
        [TestCase("AndroidSamples/8bit/main.hla", null)]
        [TestCase("AndroidSamples/8bit/main.ogg", null)]
        [TestCase("AndroidSamples/8bit", null)]
        [TestCase("samples.v2/8bit", null)]
        [TestCase("", null)]
        [TestCase(null, null)]
        public void AndroidFormatOf_IsTheEnginesFormatOfTheExtension(string path, string expectedFormat)
        {
            Assert.AreEqual(expectedFormat, HapticlabsService.AndroidFormatOf(path));
        }

        [TestCase("iOSSamples/Button.ahap")]
        [TestCase("")]
        [TestCase(null)]
        public void StreamingAssetsPath_IsUnchangedOutsideIOS(string path)
        {
            // The Editor isn't iOS: there, the bundle's Data/Raw prefix is added
            Assert.AreEqual(path, HapticlabsService.StreamingAssetsPath(path));
        }
    }
}
