using System;
using System.Collections.Generic;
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

        /// <summary>Where in the media the playback is now, in seconds. Negative before it started.</summary>
        public double MediaPosition => (clockSeconds() - startSeconds) * MediaRate;
    }

    /// <summary>Something that plays along with playbacks of haptic files, such as a <see cref="HapticVideoPlayer"/>.</summary>
    internal interface IPlaysAlong
    {
        /// <summary>
        /// Plays from where the playback that started at <paramref name="start"/> is, and on along with it, in
        /// place of what it played along with before.
        /// </summary>
        void PlayAlong(PlaybackStart start);

        /// <summary>Stops playing along and goes back to the start.</summary>
        void Rewind();
    }

    /// <summary>
    /// The video of one playback: a group that plays along with it from its start until it ends, if it plays
    /// video. Call it from Unity's main thread.
    /// </summary>
    internal sealed class PlaybackVideo
    {
        private readonly PlayAlongGroup group;
        private readonly bool playsVideo;

        /// <summary>What rewinds the group, once the playback started</summary>
        private Action rewind;

        public PlaybackVideo(PlayAlongGroup group, bool playsVideo)
        {
            this.group = group;
            this.playsVideo = playsVideo;
        }

        /// <summary>Plays the group along with the playback, if it plays video.</summary>
        public void Start(PlaybackStart start)
        {
            if (playsVideo) rewind = group.PlayAlong(start);
        }

        /// <summary>Rewinds the group once the playback ended, unless a later one plays video meanwhile.</summary>
        public void Stop()
        {
            rewind?.Invoke();
            rewind = null;
        }
    }

    /// <summary>
    /// Plays its members along with the latest playback passed to <see cref="PlayAlong"/>, such as the video
    /// players of the playbacks that play video. A member added while that playback plays joins it from where
    /// it is. Call it from Unity's main thread.
    /// </summary>
    internal sealed class PlayAlongGroup
    {
        /// <summary>A playback that the members play along with</summary>
        private sealed class Playing
        {
            public readonly PlaybackStart Start;

            public Playing(PlaybackStart start)
            {
                Start = start;
            }
        }

        private readonly List<IPlaysAlong> members = new List<IPlaysAlong>();
        private Playing playing;

        /// <summary>Adds <paramref name="member"/>, which the group keeps until <see cref="Remove"/>.</summary>
        public void Add(IPlaysAlong member)
        {
            if (members.Contains(member)) return;
            members.Add(member);
            if (playing != null) member.PlayAlong(playing.Start);
        }

        public void Remove(IPlaysAlong member)
        {
            members.Remove(member);
        }

        /// <summary>Plays the members along with the playback that started at <paramref name="start"/>.</summary>
        /// <returns>What rewinds the members once that playback ended, unless a later one started meanwhile</returns>
        public Action PlayAlong(PlaybackStart start)
        {
            var current = new Playing(start);
            playing = current;
            // Copied, as members may leave the group when they're told to play
            foreach (var member in members.ToArray()) member.PlayAlong(start);
            return () =>
            {
                if (playing != current) return;
                playing = null;
                foreach (var member in members.ToArray()) member.Rewind();
            };
        }
    }
}
