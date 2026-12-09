using System;
using UnityEngine;
using UnityEngine.Video;

namespace Hapticlabs.Player
{
    /// <summary>
    /// Plays the video of the <see cref="VideoPlayer"/> beside it, and a haptic file along with it, with the audio
    /// of the media the file links: once, or on repeat with <see cref="Loop"/>. Without a haptic file for the
    /// platform the app runs on, and in the Editor, the video plays by itself.
    ///
    /// The haptic playback sets the time: it starts once the video is prepared, and the video follows it, from
    /// where it is and at the rate <see cref="PlaybackOptions.DurationScale"/> plays the media's audio. So link
    /// the video in the haptic file to play its audio, and preload the file to start without delay.
    ///
    /// Another video, set on the VideoPlayer, joins the haptics where they are once it's prepared, and another
    /// haptic file, or one added to a video that plays, starts where the video is. Without a haptic file, the
    /// video plays on from where it is. Both changed in the same frame, or another video without haptics, start
    /// from the beginning. Changes apply in the next frame.
    /// </summary>
    [RequireComponent(typeof(VideoPlayer))]
    public sealed class HapticVideoPlayer : MonoBehaviour
    {
        /// <summary>How far off the video may start without seeking, in seconds, as a seek stalls it</summary>
        private const double MaxUnsoughtOffset = 0.1;

        [Tooltip("The haptic file for Android, an .ahap or .xml file in Android's assets/ directory, as HapticlabsService.Play takes it. Empty to play the video by itself")]
        [SerializeField] private string androidHapticsPath = "";

        [Tooltip("The .ahap file for iOS in the app's main bundle, as HapticlabsService.Play takes it. Empty to play the video by itself")]
        [SerializeField] private string iosHapticsPath = "";

        [Tooltip("Whether it plays once enabled and the video is prepared")]
        [SerializeField] private bool playOnEnable = true;

        [Tooltip("Whether the haptics and the video play on repeat, as long as the longer of the two lasts")]
        [SerializeField] private bool loop;

        [Tooltip("How the haptic file plays. Its Seek doesn't apply")]
        [SerializeField] private PlaybackOptions options = new PlaybackOptions();

        /// <summary>
        /// The haptic file for Android: an .ahap or .xml file, as HapticlabsService.Play takes it. Empty plays the
        /// video by itself.
        /// </summary>
        public string AndroidHapticsPath
        {
            get => androidHapticsPath;
            set => androidHapticsPath = value ?? "";
        }

        /// <summary>The .ahap file for iOS, as HapticlabsService.Play takes it. Empty plays the video by itself.</summary>
        public string IOSHapticsPath
        {
            get => iosHapticsPath;
            set => iosHapticsPath = value ?? "";
        }

        /// <summary>Whether it plays once enabled and the video is prepared. True by default.</summary>
        public bool PlayOnEnable
        {
            get => playOnEnable;
            set => playOnEnable = value;
        }

        /// <summary>
        /// Whether the haptics and the video play on repeat. Each round lasts until both the haptic file and the
        /// video ended, so the longer of the two sets its length, and then both start again from their beginning.
        /// Without haptics, the video repeats. Preload the haptic file, or each round loads it before it starts. A
        /// change while it plays goes on from where it is. False by default.
        /// </summary>
        public bool Loop
        {
            get => loop;
            set => loop = value;
        }

        /// <summary>
        /// How the haptic file plays, other than its <see cref="PlaybackOptions.Seek"/>, which doesn't apply. A
        /// change while it plays, also of their fields, restarts it from where it is. Without haptics, they don't
        /// apply.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">For values outside of their ranges</exception>
        public PlaybackOptions Options
        {
            get => options;
            set
            {
                value = value ?? new PlaybackOptions();
                value.Validate();
                options = value;
            }
        }

        /// <summary>Whether the haptics, or without them the video, play.</summary>
        public bool IsPlaying => playing != null;

        /// <summary>
        /// Called once the haptic file, or without one the video, played to its end, which a <see cref="Loop"/>
        /// never does. The video is back at its start then, and <see cref="Play"/> plays it again.
        /// </summary>
        public event Action Ended;

        /// <summary>A playback of the items, and what tells it apart from playbacks of other items</summary>
        private sealed class Playing
        {
            public int Epoch;

            /// <summary>Null for the video by itself</summary>
            public string HapticsPath;

            /// <summary>The options it plays with, null for the video by itself</summary>
            public PlaybackOptions Options;

            public bool Loop;

            /// <summary>Stops it where it is</summary>
            public Action Abort;

            public bool Plays(int epoch, string hapticsPath, PlaybackOptions options, bool loop)
            {
                return Epoch == epoch && HapticsPath == hapticsPath && Loop == loop &&
                       (HapticsPath == null || Options.EqualsIgnoringSeek(options));
            }
        }

        private VideoPlayer videoPlayer;

        // The items: the video, the haptic file that plays on this platform, if any, and an epoch, which advances
        // when neither of them stays as it was, which starts from the beginning
        private object source;
        private string hapticsPath;
        private int epoch;

        /// <summary>The Android haptics path that the engine can't play, once reported, so that it's reported once</summary>
        private string reportedHapticsPath;

        /// <summary>The epoch of the last video that was prepared</summary>
        private int? preparedEpoch;

        /// <summary>How long the video lasts, in seconds, once it's prepared</summary>
        private double? videoLength;

        /// <summary>The epoch that played to its end, until <see cref="Play"/></summary>
        private int? endedEpoch;

        private bool paused;

        // Where the last playback stopped: in an epoch, and in seconds of the media's time, the haptic file's own,
        // before DurationScale stretches it, which is the video's
        private int positionEpoch;
        private double positionSeconds;

        private Playing playing;

        /// <summary>The haptic playback the video plays along with, while there is one</summary>
        private PlaybackStart playingAlong;

        /// <summary>The loop of the haptics, while one plays</summary>
        private LoopingPlayback looping;

        private static HapticlabsService Service => HapticlabsService.Instance;

        /// <summary>Plays the haptics and the video from where they are, once the video is prepared.</summary>
        public void Play()
        {
            paused = false;
            endedEpoch = null;
        }

        /// <summary>Stops the haptics, the audio and the video where they are.</summary>
        public void Pause()
        {
            paused = true;
        }

        private void Awake()
        {
            videoPlayer = GetComponent<VideoPlayer>();
            SetUpToPlayAlong(videoPlayer);
            videoPlayer.prepareCompleted += OnPrepared;
            videoPlayer.loopPointReached += OnLoopPointReached;
            source = SourceOf(videoPlayer);
            hapticsPath = EngineHapticsPath();
        }

        /// <summary>
        /// Leaves when the video plays to the component, and its audio to the haptic file, which plays it in sync
        /// with the haptics.
        /// </summary>
        internal static void SetUpToPlayAlong(VideoPlayer videoPlayer)
        {
            // Releases what it prepared already, such as when it played on awake once its video was set: the
            // audio settings apply from the next preparation on
            videoPlayer.Stop();
            videoPlayer.playOnAwake = false;
            videoPlayer.isLooping = false;
            // With only the output mode set, iOS still played the soundtrack
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
            videoPlayer.EnableAudioTrack(0, false);
        }

        /// <summary>What a VideoPlayer plays: its URL, or its clip</summary>
        internal static object SourceOf(VideoPlayer videoPlayer)
        {
            return videoPlayer.source == VideoSource.Url ? (object)videoPlayer.url : videoPlayer.clip;
        }

        /// <summary>
        /// The epoch of other items: the same if the video or the haptic file stays, so that what's new joins it
        /// where it is, otherwise the next one.
        /// </summary>
        internal static int EpochOf(int epoch, bool sourceStays, string hapticsPath, string newHapticsPath)
        {
            var staysInPart = sourceStays || (newHapticsPath != null && newHapticsPath == hapticsPath);
            return staysInPart ? epoch : epoch + 1;
        }

        private void OnEnable()
        {
            paused = !playOnEnable;
            if (videoPlayer.clip != null || !string.IsNullOrEmpty(videoPlayer.url))
            {
                videoPlayer.Prepare();
            }
        }

        private void OnDisable()
        {
            StopPlaying();
        }

        private void OnDestroy()
        {
            videoPlayer.prepareCompleted -= OnPrepared;
            videoPlayer.loopPointReached -= OnLoopPointReached;
        }

        private void Update()
        {
            UpdateItems();
            UpdatePlayback();
            looping?.Update();
        }

        /// <summary>The haptic file of the platform that the engine plays here, or null, which plays the video by itself</summary>
        private string EngineHapticsPath()
        {
            try
            {
                return HapticlabsService.EngineFileOf(androidHapticsPath, iosHapticsPath);
            }
            catch (ArgumentException e)
            {
                if (reportedHapticsPath != androidHapticsPath)
                {
                    reportedHapticsPath = androidHapticsPath;
                    Debug.LogError($"[Hapticlabs.Player.HapticVideoPlayer] {e.Message}");
                }
                return null;
            }
        }

        /// <summary>Takes in another video or haptic file.</summary>
        private void UpdateItems()
        {
            var newSource = SourceOf(videoPlayer);
            var newHapticsPath = EngineHapticsPath();
            var sourceStays = Equals(newSource, source);
            if (sourceStays && newHapticsPath == hapticsPath) return;
            epoch = EpochOf(epoch, sourceStays, hapticsPath, newHapticsPath);
            if (!sourceStays)
            {
                videoLength = null;
                videoPlayer.Prepare();
            }
            source = newSource;
            hapticsPath = newHapticsPath;
        }

        /// <summary>Starts what should play, unless it plays already, after stopping what played before.</summary>
        private void UpdatePlayback()
        {
            // Starts once a video of the epoch is prepared, and plays on while another replaces it, which then
            // joins the haptics where they are
            var plays = !paused && preparedEpoch == epoch && endedEpoch != epoch;
            if (playing == null ? !plays : plays && playing.Plays(epoch, hapticsPath, options, loop)) return;
            StopPlaying();
            if (!plays) return;
            var seconds = positionEpoch == epoch ? positionSeconds : 0;
            if (hapticsPath == null)
            {
                PlayVideo(seconds);
                return;
            }
            try
            {
                PlayHaptics(seconds);
            }
            catch (ArgumentOutOfRangeException e)
            {
                Debug.LogError($"[Hapticlabs.Player.HapticVideoPlayer] {e.Message}");
                paused = true;
            }
        }

        private void StopPlaying()
        {
            var current = playing;
            playing = null;
            current?.Abort();
        }

        private void SavePosition(int atEpoch, double seconds)
        {
            positionEpoch = atEpoch;
            positionSeconds = seconds;
        }

        /// <summary>Plays the video by itself from <paramref name="seconds"/>.</summary>
        private void PlayVideo(double seconds)
        {
            var current = new Playing { Epoch = epoch, Loop = loop };
            current.Abort = () =>
            {
                SavePosition(current.Epoch, videoPlayer.time);
                videoPlayer.Pause();
            };
            playing = current;
            videoPlayer.isLooping = loop;
            videoPlayer.playbackSpeed = 1;
            if (Math.Abs(videoPlayer.time - seconds) > MaxUnsoughtOffset)
            {
                videoPlayer.time = seconds;
            }
            videoPlayer.Play();
        }

        /// <summary>
        /// Plays the haptic file from <paramref name="seconds"/> of its own time, once or on repeat, with the video
        /// following it.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">For options outside of their ranges</exception>
        private void PlayHaptics(double seconds)
        {
            var playbackOptions = options.WithSeek(seconds * options.DurationScale);
            playbackOptions.Validate();
            var current = new Playing { Epoch = epoch, HapticsPath = hapticsPath, Options = playbackOptions, Loop = loop };
            var path = hapticsPath;
            var isAborted = false;
            PlaybackStart roundStart = null;
            Action<PlaybackStart> onStart = start =>
            {
                if (isAborted) return;
                roundStart = start;
                playingAlong = start;
                Follow();
            };
            videoPlayer.isLooping = false;
            playing = current;
            Action abortPlayback;
            if (loop)
            {
                var currentLoop = new LoopingPlayback(
                    () => videoLength,
                    (seek, onRoundStart, onRoundComplete) =>
                        Service.PlayEngineFile(path, playbackOptions.WithSeek(seek), onRoundStart, () => onRoundComplete()).Abort,
                    onStart);
                looping = currentLoop;
                abortPlayback = () =>
                {
                    if (looping == currentLoop) looping = null;
                    currentLoop.Abort();
                };
                currentLoop.Play(playbackOptions.Seek);
            }
            else
            {
                abortPlayback = Service.PlayEngineFile(path, playbackOptions, onStart, () =>
                {
                    if (!isAborted && playing == current) End(current);
                }).Abort;
            }
            current.Abort = () =>
            {
                isAborted = true;
                SavePosition(current.Epoch, (roundStart?.Position ?? playbackOptions.Seek) / playbackOptions.DurationScale);
                playingAlong = null;
                videoPlayer.Pause();
                abortPlayback();
            };
        }

        /// <summary>Ends <paramref name="current"/>, which played to its end, and rewinds the video.</summary>
        private void End(Playing current)
        {
            playing = null;
            playingAlong = null;
            SavePosition(current.Epoch, 0);
            endedEpoch = current.Epoch;
            videoPlayer.Pause();
            videoPlayer.time = 0;
            Ended?.Invoke();
        }

        private void OnPrepared(VideoPlayer prepared)
        {
            preparedEpoch = epoch;
            if (prepared.length > 0) videoLength = prepared.length;
            if (playingAlong != null)
            {
                Follow();
            }
            else if (playing == null)
            {
                // Shows the first frame
                videoPlayer.Pause();
            }
        }

        private void OnLoopPointReached(VideoPlayer ended)
        {
            // The video sets the time without haptics, and with them waits for them to end
            var current = playing;
            if (current != null && current.HapticsPath == null && !current.Loop)
            {
                End(current);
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
