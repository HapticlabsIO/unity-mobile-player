using System;

namespace Hapticlabs.Player
{
    /// <summary>
    /// Plays rounds of a playback on repeat, with a video playing along: each round lasts until both its playback
    /// and the video ended, as far as the video's length is known by then, and the next one then plays both from
    /// the start. A C# port of the haptics engines' <c>playLooping</c>, which comes with their video views, as
    /// Unity plays the video itself. Call it from Unity's main thread, and <see cref="Update"/> every frame.
    /// </summary>
    internal sealed class LoopingPlayback
    {
        /// <summary>
        /// Plays a round from <paramref name="seek"/>, in seconds of the playback's time, calling
        /// <paramref name="onStart"/> when it starts and <paramref name="onComplete"/> once it's complete or
        /// aborted, and returns what aborts it.
        /// </summary>
        public delegate Action PlayRound(double seek, Action<PlaybackStart> onStart, Action onComplete);

        /// <summary>
        /// How long a round lasts at least, in seconds, so that rounds in which nothing plays, such as of a file
        /// that can't be read along with a video of unknown length, don't follow each other every frame.
        /// </summary>
        internal const double MinimumRoundSeconds = 0.1;

        private readonly Func<double?> videoLength;
        private readonly PlayRound playRound;
        private readonly Action<PlaybackStart> onStart;

        /// <summary>Whether the loop was aborted</summary>
        private bool isAborted;

        /// <summary>Aborts the playback of the round while it plays</summary>
        private Action abortRound;

        /// <summary>Whether the playback of the round completed, and the loop waits for the video to end too</summary>
        private bool isWaiting;

        /// <summary>When the round that the loop waits for started, null if it didn't</summary>
        private PlaybackStart waitingRoundStart;

        /// <param name="videoLength">How long the video lasts, in seconds of its media, or null while unknown</param>
        /// <param name="playRound">Plays each round</param>
        /// <param name="onStart">Called when each round starts</param>
        public LoopingPlayback(Func<double?> videoLength, PlayRound playRound, Action<PlaybackStart> onStart)
        {
            this.videoLength = videoLength;
            this.playRound = playRound;
            this.onStart = onStart;
        }

        /// <summary>Plays a round from <paramref name="seek"/>, in seconds of the playback's time.</summary>
        public void Play(double seek)
        {
            PlaybackStart start = null;
            var isRoundComplete = false;
            var abort = playRound(seek, playbackStart =>
            {
                if (isAborted) return;
                start = playbackStart;
                onStart(playbackStart);
            }, () =>
            {
                isRoundComplete = true;
                abortRound = null;
                // Unless the loop was aborted, which aborts the round
                if (isAborted) return;
                isWaiting = true;
                waitingRoundStart = start;
            });
            // Unless the round completed at once
            if (!isRoundComplete)
            {
                abortRound = abort;
            }
        }

        /// <summary>Plays the next round from the start once both the playback of the round and the video ended.</summary>
        public void Update()
        {
            if (!isWaiting || isAborted) return;
            var start = waitingRoundStart;
            if (start != null && start.Position < RoundSeconds(start)) return;
            isWaiting = false;
            waitingRoundStart = null;
            Play(0);
        }

        /// <summary>Stops playing, unless it did already.</summary>
        public void Abort()
        {
            if (isAborted) return;
            isAborted = true;
            isWaiting = false;
            abortRound?.Invoke();
            abortRound = null;
        }

        /// <summary>How long the round that started at <paramref name="start"/> lasts at least, in seconds of its time</summary>
        private double RoundSeconds(PlaybackStart start)
        {
            var length = videoLength();
            return Math.Max(MinimumRoundSeconds, length.HasValue ? length.Value / start.MediaRate : 0);
        }
    }
}
