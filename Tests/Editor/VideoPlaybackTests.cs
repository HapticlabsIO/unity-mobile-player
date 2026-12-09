using System;
using System.Collections.Generic;
using System.Linq;
using Hapticlabs.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Video;
using Object = UnityEngine.Object;

namespace Hapticlabs.Tests
{
    public class VideoPlaybackTests
    {
        /// <summary>A round that a <see cref="LoopingPlayback"/> played, which the tests start and complete</summary>
        private class Round
        {
            public double Seek;
            public Action<PlaybackStart> OnStart;
            public Action OnComplete;
            public bool IsAborted;
        }

        private readonly List<Round> rounds = new List<Round>();
        private readonly List<double> starts = new List<double>();
        private double now;
        private double? videoLength;

        private LoopingPlayback Loop()
        {
            return new LoopingPlayback(() => videoLength, (seek, onStart, onComplete) =>
            {
                var round = new Round { Seek = seek, OnStart = onStart, OnComplete = onComplete };
                rounds.Add(round);
                return () =>
                {
                    round.IsAborted = true;
                    onComplete();
                };
            }, start => starts.Add(start.Position));
        }

        /// <summary>Starts the last round at <paramref name="startSeconds"/>, and completes it <paramref name="seconds"/> later</summary>
        private void PlayLastRound(double startSeconds, double seconds, double mediaRate = 1)
        {
            var round = rounds.Last();
            round.OnStart(new PlaybackStart(startSeconds, mediaRate, () => now));
            now = startSeconds + round.Seek + seconds;
            round.OnComplete();
        }

        [SetUp]
        public void Reset()
        {
            rounds.Clear();
            starts.Clear();
            now = 100;
            videoLength = null;
        }

        [Test]
        public void PlaybackStart_IsAtTheTimeSinceItStarted_AndInTheMediaAtItsRate()
        {
            var clock = 12.0;
            var start = new PlaybackStart(10, 0.5, () => clock);

            Assert.AreEqual(2.0, start.Position, 1e-9);
            Assert.AreEqual(1.0, start.MediaPosition, 1e-9);
            clock = 9;
            Assert.AreEqual(-0.5, start.MediaPosition, 1e-9);
        }

        [Test]
        public void Loop_PlaysTheFirstRoundFromTheSeek_AndTheOthersFromTheStart()
        {
            var loop = Loop();

            loop.Play(2);
            PlayLastRound(98, 1);
            loop.Update();
            PlayLastRound(101, 1);
            loop.Update();

            CollectionAssert.AreEqual(new[] { 2.0, 0, 0 }, rounds.Select(round => round.Seek));
        }

        [Test]
        public void Loop_TellsWhenEachRoundStarts()
        {
            var loop = Loop();

            loop.Play(0);
            PlayLastRound(100, 1);
            loop.Update();
            rounds.Last().OnStart(new PlaybackStart(101, 1, () => 101.5));

            CollectionAssert.AreEqual(new[] { 0.0, 0.5 }, starts);
        }

        [Test]
        public void Loop_PlaysTheNextRoundAtOnce_IfTheVideoEndedBeforeThePlayback()
        {
            videoLength = 0.5;
            var loop = Loop();
            loop.Play(0);

            PlayLastRound(100, 1);
            loop.Update();

            Assert.AreEqual(2, rounds.Count);
        }

        [Test]
        public void Loop_WaitsForTheVideoToEnd_IfItEndsAfterThePlayback()
        {
            videoLength = 1.2;
            var loop = Loop();
            loop.Play(0);
            PlayLastRound(100, 1);

            loop.Update();
            Assert.AreEqual(1, rounds.Count);
            now = 101.2;
            loop.Update();

            Assert.AreEqual(2, rounds.Count);
        }

        [Test]
        public void Loop_MeasuresTheVideoFromWhereTheSoughtRoundWouldHaveStarted()
        {
            videoLength = 1.5;
            var loop = Loop();
            loop.Play(1);

            // Started at 100 had it not been sought past, so the video ended at 101.5
            PlayLastRound(100, 1);
            loop.Update();

            Assert.AreEqual(2, rounds.Count);
        }

        [Test]
        public void Loop_MeasuresTheVideoInTheTimeOfItsMedia()
        {
            videoLength = 1.5;
            var loop = Loop();
            loop.Play(0);

            // The media plays twice as fast, so the video ended at 100.75
            PlayLastRound(100, 1, mediaRate: 2);
            loop.Update();

            Assert.AreEqual(2, rounds.Count);
        }

        [Test]
        public void Loop_WaitsBetweenRoundsInWhichNothingPlays()
        {
            var loop = Loop();
            loop.Play(0);

            PlayLastRound(100, 0);
            loop.Update();
            Assert.AreEqual(1, rounds.Count);
            now = 100 + LoopingPlayback.MinimumRoundSeconds + 1e-9;
            loop.Update();

            Assert.AreEqual(2, rounds.Count);
        }

        [Test]
        public void Loop_PlaysTheNextRound_ForARoundThatCompletedWithoutStarting()
        {
            var loop = Loop();
            loop.Play(0);

            rounds.Last().OnComplete();
            loop.Update();

            Assert.AreEqual(2, rounds.Count);
        }

        [Test]
        public void Loop_AbortingAbortsTheRound_AndPlaysNoMoreRounds()
        {
            var loop = Loop();
            loop.Play(0);
            rounds.Last().OnStart(new PlaybackStart(100, 1, () => now));

            loop.Abort();
            loop.Abort();
            loop.Update();

            Assert.IsTrue(rounds.Single().IsAborted);
        }

        [Test]
        public void Loop_AbortedWhileWaitingForTheVideo_PlaysNoMoreRounds()
        {
            videoLength = 1.2;
            var loop = Loop();
            loop.Play(0);
            PlayLastRound(100, 1);

            loop.Abort();
            now = 102;
            loop.Update();

            Assert.AreEqual(1, rounds.Count);
        }

        [Test]
        public void Loop_IgnoresTheStartOfARoundOnceAborted()
        {
            var loop = Loop();
            loop.Play(0);

            loop.Abort();
            rounds.Last().OnStart(new PlaybackStart(100, 1, () => now));

            CollectionAssert.IsEmpty(starts);
        }

        [Test]
        public void Items_KeepTheirEpoch_WhileTheVideoOrTheHapticsStay()
        {
            Assert.AreEqual(3, HapticVideoPlayer.EpochOf(3, true, "a.ahap", "b.ahap"), "other haptics");
            Assert.AreEqual(3, HapticVideoPlayer.EpochOf(3, true, "a.ahap", null), "no haptics");
            Assert.AreEqual(3, HapticVideoPlayer.EpochOf(3, true, null, "a.ahap"), "added haptics");
            Assert.AreEqual(3, HapticVideoPlayer.EpochOf(3, false, "a.ahap", "a.ahap"), "another video");
        }

        [Test]
        public void Items_StartAnotherEpoch_OnceNeitherStays()
        {
            Assert.AreEqual(4, HapticVideoPlayer.EpochOf(3, false, "a.ahap", "b.ahap"), "both replaced");
            Assert.AreEqual(4, HapticVideoPlayer.EpochOf(3, false, null, null), "another video without haptics");
        }

        [Test]
        public void Options_CopiedWithAnotherSeek_PlayTheSame()
        {
            var options = new PlaybackOptions { AmplitudeScale = 0.5, DurationScale = 2, Seek = 1 };

            var copy = options.WithSeek(3);

            Assert.AreEqual(3, copy.Seek);
            Assert.AreEqual(1, options.Seek);
            Assert.IsTrue(copy.EqualsIgnoringSeek(options));
            Assert.IsFalse(copy.EqualsIgnoringSeek(new PlaybackOptions { DurationScale = 2, Seek = 3 }));
        }

        [Test]
        public void VideoPlayer_SetUpToPlayAlong_PlaysNeitherOnItsOwnNorItsSoundtrack()
        {
            var gameObject = new GameObject();
            try
            {
                var videoPlayer = gameObject.AddComponent<VideoPlayer>();

                HapticVideoPlayer.SetUpToPlayAlong(videoPlayer);

                Assert.IsFalse(videoPlayer.playOnAwake);
                Assert.IsFalse(videoPlayer.isLooping);
                Assert.AreEqual(VideoAudioOutputMode.None, videoPlayer.audioOutputMode);
                Assert.IsFalse(videoPlayer.IsAudioTrackEnabled(0));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void VideoPlayer_PlaysItsUrl_OrItsClip()
        {
            var gameObject = new GameObject();
            try
            {
                var videoPlayer = gameObject.AddComponent<VideoPlayer>();
                videoPlayer.source = VideoSource.Url;
                videoPlayer.url = "file:///a.mp4";

                Assert.AreEqual("file:///a.mp4", HapticVideoPlayer.SourceOf(videoPlayer));
                videoPlayer.source = VideoSource.VideoClip;
                Assert.IsNull(HapticVideoPlayer.SourceOf(videoPlayer));
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }
    }
}
