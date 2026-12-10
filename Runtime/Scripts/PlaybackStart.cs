using System;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("Hapticlabs.Tests.Editor")]

namespace Hapticlabs.Player
{
    /// <summary>
    /// When a playback of a haptic file started, so that what plays along with it, such as a video, can be
    /// where it is.
    /// </summary>
    internal sealed class PlaybackStart
    {
        private readonly double startSeconds;
        private readonly Func<double> clockSeconds;

        /// <summary>How fast the media plays: 1, unless <see cref="PlaybackOptions.DurationScale"/> stretched its audio.</summary>
        public double MediaRate { get; }

        /// <param name="startSeconds">
        /// When the start of the playback played, or would have had it not been sought past, on the clock of
        /// <paramref name="clockSeconds"/>
        /// </param>
        /// <param name="mediaRate">How fast the media plays</param>
        /// <param name="clockSeconds">The time now, in seconds of the native players' monotonic clock</param>
        public PlaybackStart(double startSeconds, double mediaRate, Func<double> clockSeconds)
        {
            this.startSeconds = startSeconds;
            this.clockSeconds = clockSeconds;
            MediaRate = mediaRate;
        }

        /// <summary>
        /// Where the playback is now, in seconds of its time, as <see cref="PlaybackOptions.Seek"/> counts them.
        /// Negative before it started.
        /// </summary>
        public double Position => clockSeconds() - startSeconds;

        /// <summary>Where in the media the playback is now, in seconds. Negative before it started.</summary>
        public double MediaPosition => Position * MediaRate;
    }
}
