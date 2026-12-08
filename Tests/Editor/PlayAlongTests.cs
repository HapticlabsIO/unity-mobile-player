using System.Collections.Generic;
using Hapticlabs.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Video;

namespace Hapticlabs.Tests
{
    public class PlayAlongTests
    {
        /// <summary>Records what it's told to do</summary>
        private class Member : IPlaysAlong
        {
            public readonly List<string> Calls = new List<string>();
            public PlaybackStart PlayingAlong;

            public void PlayAlong(PlaybackStart start)
            {
                PlayingAlong = start;
                Calls.Add("play");
            }

            public void Rewind()
            {
                PlayingAlong = null;
                Calls.Add("rewind");
            }
        }

        private static PlaybackStart StartAt(double seconds) => new PlaybackStart(seconds, 1, () => seconds);

        [Test]
        public void PlaybackStart_IsAtTheMediaPositionOfTheTimeSinceItStarted_AtItsRate()
        {
            var now = 12.0;
            var start = new PlaybackStart(10, 0.5, () => now);

            Assert.AreEqual(1.0, start.MediaPosition, 1e-9);
            now = 9;
            Assert.AreEqual(-0.5, start.MediaPosition, 1e-9);
        }

        [Test]
        public void Group_PlaysItsMembersAlongWithAPlayback_AndRewindsThemOnceItEnded()
        {
            var group = new PlayAlongGroup();
            var member = new Member();
            group.Add(member);
            var start = StartAt(1);

            var rewind = group.PlayAlong(start);
            Assert.AreSame(start, member.PlayingAlong);
            rewind();

            CollectionAssert.AreEqual(new[] { "play", "rewind" }, member.Calls);
        }

        [Test]
        public void Group_DoesntRewind_OnceALaterPlaybackStarted()
        {
            var group = new PlayAlongGroup();
            var member = new Member();
            group.Add(member);
            var rewindFirst = group.PlayAlong(StartAt(1));
            var second = StartAt(2);
            var rewindSecond = group.PlayAlong(second);

            rewindFirst();
            Assert.AreSame(second, member.PlayingAlong);
            rewindSecond();

            CollectionAssert.AreEqual(new[] { "play", "play", "rewind" }, member.Calls);
        }

        [Test]
        public void Group_PlaysAMemberAddedDuringAPlayback_AlongWithIt()
        {
            var group = new PlayAlongGroup();
            var start = StartAt(1);
            var rewind = group.PlayAlong(start);
            var member = new Member();

            group.Add(member);
            Assert.AreSame(start, member.PlayingAlong);
            rewind();
            group.Add(new Member());

            CollectionAssert.AreEqual(new[] { "play", "rewind" }, member.Calls);
        }

        [Test]
        public void Group_LeavesRemovedMembersAlone()
        {
            var group = new PlayAlongGroup();
            var member = new Member();
            group.Add(member);
            group.Add(member);
            group.Remove(member);

            group.PlayAlong(StartAt(1))();

            CollectionAssert.IsEmpty(member.Calls);
        }

        [Test]
        public void PlaybackVideo_PlaysTheGroupAlong_OnlyIfThePlaybackPlaysVideo()
        {
            var group = new PlayAlongGroup();
            var member = new Member();
            group.Add(member);
            var withoutVideo = new PlaybackVideo(group, false);
            var withVideo = new PlaybackVideo(group, true);

            withoutVideo.Start(StartAt(1));
            withoutVideo.Stop();
            Assert.IsEmpty(member.Calls);
            withVideo.Start(StartAt(2));
            withVideo.Stop();
            withVideo.Stop();

            CollectionAssert.AreEqual(new[] { "play", "rewind" }, member.Calls);
        }

        [Test]
        public void PlaybackVideo_StoppedBeforeItStarted_DoesNothing()
        {
            var group = new PlayAlongGroup();
            var member = new Member();
            group.Add(member);
            var playing = group.PlayAlong(StartAt(1));

            new PlaybackVideo(group, true).Stop();

            Assert.IsNotNull(member.PlayingAlong);
            CollectionAssert.AreEqual(new[] { "play" }, member.Calls);
            playing();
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
    }
}
