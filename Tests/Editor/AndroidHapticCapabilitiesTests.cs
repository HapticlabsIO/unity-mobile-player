using Hapticlabs.Player;
using NUnit.Framework;

namespace Hapticlabs.Tests
{
    public class AndroidHapticCapabilitiesTests
    {
        [Test]
        public void Reported_IsNullForTheNaNOfAValueTheDeviceDoesntReport()
        {
            Assert.IsNull(AndroidHapticCapabilities.Reported(float.NaN));
        }

        [TestCase(0f)]
        [TestCase(170.5f)]
        public void Reported_IsTheValueTheDeviceReports(float value)
        {
            Assert.AreEqual(value, AndroidHapticCapabilities.Reported(value));
        }
    }
}
