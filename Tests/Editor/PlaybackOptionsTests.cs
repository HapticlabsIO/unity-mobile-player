using System;
using Hapticlabs.Player;
using NUnit.Framework;

namespace Hapticlabs.Tests
{
    public class PlaybackOptionsTests
    {
        [Test]
        public void Validate_AcceptsTheDefaults()
        {
            Assert.DoesNotThrow(() => new PlaybackOptions().Validate());
        }

        [Test]
        public void Validate_AcceptsTheBoundsOfTheRanges()
        {
            var lowest = new PlaybackOptions
            {
                HapticSupportLevel = -1, Seek = 0, AmplitudeScale = 0, FrequencyOffset = -1, DurationScale = 0.001, AudioVolume = 0
            };
            var highest = new PlaybackOptions
            {
                HapticSupportLevel = 4, Seek = 100, AmplitudeScale = 10, FrequencyOffset = 1, DurationScale = 100, AudioVolume = 1
            };

            Assert.DoesNotThrow(() => lowest.Validate());
            Assert.DoesNotThrow(() => highest.Validate());
        }

        [TestCase(nameof(PlaybackOptions.HapticSupportLevel), 5.0)]
        [TestCase(nameof(PlaybackOptions.HapticSupportLevel), -2.0)]
        [TestCase(nameof(PlaybackOptions.Seek), -1.0)]
        [TestCase(nameof(PlaybackOptions.Seek), double.PositiveInfinity)]
        [TestCase(nameof(PlaybackOptions.Seek), double.NaN)]
        [TestCase(nameof(PlaybackOptions.AmplitudeScale), -0.1)]
        [TestCase(nameof(PlaybackOptions.FrequencyOffset), 1.5)]
        [TestCase(nameof(PlaybackOptions.FrequencyOffset), -1.5)]
        [TestCase(nameof(PlaybackOptions.FrequencyOffset), double.NaN)]
        [TestCase(nameof(PlaybackOptions.DurationScale), 0.0)]
        [TestCase(nameof(PlaybackOptions.DurationScale), double.PositiveInfinity)]
        [TestCase(nameof(PlaybackOptions.AudioVolume), 2.0)]
        [TestCase(nameof(PlaybackOptions.AudioVolume), -1.0)]
        public void Validate_RejectsAValueOutsideOfItsRange(string option, double value)
        {
            var options = new PlaybackOptions();
            typeof(PlaybackOptions).GetField(option).SetValue(options, option == nameof(PlaybackOptions.HapticSupportLevel) ? (object)(int)value : value);

            var exception = Assert.Throws<ArgumentOutOfRangeException>(() => options.Validate());
            Assert.AreEqual(option, exception.ParamName);
        }
    }
}
