using System;
using UnityEngine;
using UnityEngine.Video;

namespace Hapticlabs.Player
{
    /// <summary>
    /// Plays the video of the <see cref="VideoPlayer"/> beside it along with the playbacks started with
    /// <see cref="PlaybackOptions.PlaysVideo"/>, while it's enabled: from where the playback is, at the rate
    /// <see cref="PlaybackOptions.DurationScale"/> plays the media's audio, until the playback ends. Then it
    /// goes back to the start. Enabled while such a playback plays, it joins it from where it is.
    ///
    /// Set the video and where it renders on the VideoPlayer, before this component is added or enabled, so
    /// that it shows the first frame. The video's audio doesn't play: link the video in the haptic file to
    /// play its audio along with the haptics.
    /// </summary>
    [RequireComponent(typeof(VideoPlayer))]
    public sealed class HapticVideoPlayer : MonoBehaviour, IPlaysAlong
    {
        /// <summary>How far off the video may start without seeking, in seconds, as a seek stalls it</summary>
        private const double MaxUnsoughtOffset = 0.1;

        private VideoPlayer videoPlayer;

        /// <summary>The playback the video plays along with, while there is one</summary>
        private PlaybackStart playingAlong;

        private void Awake()
        {
            videoPlayer = GetComponent<VideoPlayer>();
            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;
            // The haptic file plays the video's audio, in sync with the haptics
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            videoPlayer.prepareCompleted += OnPrepared;
        }

        private void OnEnable()
        {
            HapticlabsService.Instance.VideoPlayers.Add(this);
            if (videoPlayer.clip != null || !string.IsNullOrEmpty(videoPlayer.url))
            {
                videoPlayer.Prepare();
            }
        }

        private void OnDisable()
        {
            HapticlabsService.Instance.VideoPlayers.Remove(this);
            playingAlong = null;
        }

        private void OnDestroy()
        {
            videoPlayer.prepareCompleted -= OnPrepared;
        }

        void IPlaysAlong.PlayAlong(PlaybackStart start)
        {
            playingAlong = start;
            Follow();
        }

        void IPlaysAlong.Rewind()
        {
            playingAlong = null;
            videoPlayer.Pause();
            videoPlayer.time = 0;
        }

        private void OnPrepared(VideoPlayer source)
        {
            if (playingAlong != null)
            {
                Follow();
            }
            else
            {
                // Shows the first frame
                videoPlayer.Pause();
            }
        }

        /// <summary>Plays the video in time with the playback it plays along with, once it's prepared.</summary>
        private void Follow()
        {
            if (playingAlong == null) return;
            if (!videoPlayer.isPrepared)
            {
                // Such as after the video played to its end, which releases it
                videoPlayer.Prepare();
                return;
            }
            var position = Math.Max(0, playingAlong.MediaPosition);
            if (Math.Abs(videoPlayer.time - position) > MaxUnsoughtOffset)
            {
                videoPlayer.time = position;
            }
            videoPlayer.playbackSpeed = (float)playingAlong.MediaRate;
            videoPlayer.Play();
        }
    }
}
