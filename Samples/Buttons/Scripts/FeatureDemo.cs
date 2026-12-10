using System;
using UnityEngine;
using UnityEngine.Video;

namespace Hapticlabs.Player.Samples
{
    /// <summary>
    /// A button for every feature of <see cref="HapticlabsService"/>, drawn with IMGUI so that the
    /// sample scene needs no UI for them: "All features" at the top opens them, and hides
    /// <see cref="hideWhileOpen"/> meanwhile. The files are the sample's, which its README says to
    /// copy into Assets/StreamingAssets.
    /// </summary>
    public class FeatureDemo : MonoBehaviour
    {
        [Tooltip("What to hide while the features are open, such as the scene's canvas")]
        [SerializeField] private GameObject hideWhileOpen;

        /// <summary>The AHAP files play on both platforms.</summary>
        private const string ButtonAhap = "iOSSamples/Button.ahap";
        private const string PurringAhap = "iOSSamples/CatPurring.ahap";

        /// <summary>An AHAP file that plays the audio of the video beside it.</summary>
        private const string SintelAhap = "Video/sintel.ahap";
        private const string SintelVideo = "Video/sintel.mp4";

        /// <summary>The Android-only files.</summary>
        private const string EnvelopeXml = "AndroidSamples/envelope.xml";
        private const string HeartbeatXml = "AndroidSamples/heartbeat.xml";
        private const string EightBitHac = "AndroidSamples/8bit.hac";
        private const string EightBitHla = "AndroidSamples/8bit/main.hla";
        private const string EightBitOgg = "AndroidSamples/8bit/main.ogg";

        private static readonly GUILayoutOption ButtonHeight = GUILayout.Height(40);

        private bool open;
        private Vector2 scroll;
        private GUIStyle headingStyle;
        private bool hapticsMuted;
        private bool audioMuted;

        /// <summary>What the last action reports.</summary>
        private string status = "";

        /// <summary>The AHAP file playing, while one does, so that a button can abort it.</summary>
        private HapticPlayback ahap;

        /// <summary>The repeating heartbeat, which doesn't end by itself, while it plays.</summary>
        private HapticPlayback heartbeat;

        /// <summary>The player of the video, which renders it for <see cref="DrawVideo"/> to draw.</summary>
        private VideoPlayer videoPlayer;

        /// <summary>Plays the video and the AHAP file along with it.</summary>
        private HapticVideoPlayer hapticVideo;

        /// <summary>Whether the video plays, as the buttons last set it.</summary>
        private bool videoPlays;

        private static HapticlabsService Service => HapticlabsService.Instance;

        /// <summary>Screen pixels per pixel of the layout, so that the buttons are the same size on every screen.</summary>
        private static float Scale => (Screen.dpi > 0 ? Screen.dpi : 320) / 160f;

        private void Start()
        {
            // The video has to be set before the HapticVideoPlayer is added, which prepares it to show its
            // first frame
            var video = new GameObject("Sintel video");
            video.transform.SetParent(transform, false);
            videoPlayer = video.AddComponent<VideoPlayer>();
            videoPlayer.renderMode = VideoRenderMode.APIOnly;
            videoPlayer.url = Application.streamingAssetsPath + "/" + SintelVideo;
            // Plays the AHAP file along with the video, with the video's audio, which the file links, once the
            // Play button asks it to
            hapticVideo = video.AddComponent<HapticVideoPlayer>();
            hapticVideo.Pause();
            SetVideoHaptics(true);
            hapticVideo.Ended += () =>
            {
                videoPlays = false;
                Report("Video played");
            };
        }

        private void OnGUI()
        {
            var scale = Scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            if (headingStyle == null)
            {
                headingStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 16 };
            }
            var area = LayoutArea(scale);
            if (!open)
            {
                if (GUI.Button(new Rect(area.x, area.y, area.width, 40), "All features"))
                {
                    SetOpen(true);
                }
                return;
            }
            GUILayout.BeginArea(area);
            if (Button("Back"))
            {
                SetOpen(false);
            }
            GUILayout.Label(status);
            scroll = GUILayout.BeginScrollView(scroll);
            DrawCrossPlatform();
            DrawVideo();
            // The platforms' own methods are only compiled for them, like the sections that call them
#if UNITY_IOS && !UNITY_EDITOR
            DrawIOS();
#elif UNITY_ANDROID && !UNITY_EDITOR
            DrawAndroid();
            DrawDeprecated();
#else
            GUILayout.Space(12);
            GUILayout.Label("The Android and iOS sections show on the device.");
#endif
            GUILayout.EndScrollView();
            GUILayout.EndArea();
        }

        /// <summary>The screen's safe area in the layout's pixels, with a margin.</summary>
        private static Rect LayoutArea(float scale)
        {
            var safe = Screen.safeArea;
            const float margin = 8;
            var left = safe.x / scale + margin;
            var top = (Screen.height - safe.yMax) / scale + margin;
            return new Rect(left, top, safe.width / scale - 2 * margin, safe.height / scale - 2 * margin);
        }

        private void SetOpen(bool isOpen)
        {
            open = isOpen;
            if (hideWhileOpen != null)
            {
                hideWhileOpen.SetActive(!isOpen);
            }
            if (isOpen)
            {
                RefreshMutes();
            }
        }

        private void DrawCrossPlatform()
        {
            Heading("Cross-platform");
            if (Button("Play haptics (cross-platform)"))
            {
                // Plays the file of the platform. The Android file plays by its extension: here the same
                // AHAP file as on iOS, with its audio, like PlayAHAP
                Service.Play(Bundle(ButtonAhap), Bundle(ButtonAhap), () => Report("Haptics played"), Report);
            }
            if (Button(ahap == null ? "Play AHAP" : "Stop AHAP"))
            {
                if (ahap != null)
                {
                    // Aborting completes the playback, which calls back
                    ahap.Abort();
                }
                else
                {
                    // AHAP files play on both platforms, with the AHAP files their description lists and
                    // the audio files they reference
                    ahap = PlayUntilComplete(
                        onCompletion => Service.PlayAHAP(Bundle(PurringAhap), null, onCompletion),
                        () => ahap = null, "AHAP played");
                }
            }
            if (Button("Play AHAP from 1 s, half as fast, softer, sharper, quieter"))
            {
                // The options seek into the file and scale its haptics. DurationScale stretches the audio
                // too, and AudioVolume turns it down. Options outside of their ranges throw
                Try(() => Service.PlayAHAP(Bundle(PurringAhap), new PlaybackOptions
                {
                    Seek = 1,
                    DurationScale = 2,
                    AmplitudeScale = 0.5,
                    FrequencyOffset = 0.3,
                    AudioVolume = 0.3
                }, () => Report("AHAP played with options")));
            }
            if (Button("Preload AHAP and read its metadata"))
            {
                // Preloading keeps a file in memory, so that it plays with low latency. The metadata
                // tells what a file plays, such as how long it lasts and which media it references
                Service.PreloadAHAP(Bundle(ButtonAhap), -1, () =>
                    Service.GetAHAPMetadata(Bundle(ButtonAhap), metadata =>
                        Report("Preloaded: " + Describe(ButtonAhap, metadata))));
            }
            if (Button("Unload AHAP"))
            {
                Service.UnloadAHAP(Bundle(ButtonAhap));
                Report("AHAP unloaded");
            }
            if (Button("Unload all AHAP"))
            {
                Service.UnloadAllAHAP();
                Report("All AHAP files unloaded");
            }
            if (Button("Preload haptics (cross-platform) and read their metadata"))
            {
                // Preloads and reads the file of the platform, like Play
                Service.PreloadHaptics(Bundle(ButtonAhap), Bundle(ButtonAhap), -1, () =>
                    Service.GetHapticsMetadata(Bundle(ButtonAhap), Bundle(ButtonAhap), metadata =>
                        Report("Preloaded: " + Describe(ButtonAhap, metadata))));
            }
            if (Button("Unload haptics (cross-platform)"))
            {
                Service.UnloadHaptics(Bundle(ButtonAhap), Bundle(ButtonAhap));
                Report("Haptics unloaded");
            }
            if (Button("Unload all haptics"))
            {
                // Unloads all AHAP and vibration XML files that were preloaded
                Service.UnloadAllHaptics();
                Report("All haptics unloaded");
            }
            if (Button("Clear haptics cache"))
            {
                // Deletes what was rendered for AHAP and vibration XML files from disk, such as the audio
                // extracted from their media. It's rendered again when the files play or preload next
                Service.ClearHapticsCache();
                Report("Haptics cache cleared");
            }
            if (Button("Built-in \"Heavy\""))
            {
                Service.PlayBuiltIn(AndroidBuiltInEffect.HeavyClick, IOSBuiltInEffect.Heavy);
                Report("Played the built-in \"Heavy\" effect");
            }
        }

        private void DrawVideo()
        {
            Heading("Video");
            var frame = GUILayoutUtility.GetAspectRect(16f / 9f);
            GUI.DrawTexture(frame, Texture2D.blackTexture);
            if (videoPlayer.texture != null)
            {
                GUI.DrawTexture(frame, videoPlayer.texture, ScaleMode.ScaleToFit);
            }
            if (Button(videoPlays ? "Pause video" : "Play video"))
            {
                // The haptics set the time and the video follows them; without them, the video plays by itself
                videoPlays = !videoPlays;
                if (videoPlays) hapticVideo.Play();
                else hapticVideo.Pause();
            }
            var hasHaptics = !string.IsNullOrEmpty(hapticVideo.AndroidHapticsPath);
            if (Button(hasHaptics ? "Play without haptics" : "Play with haptics"))
            {
                SetVideoHaptics(!hasHaptics);
            }
            if (Button(hapticVideo.Loop ? "Play once" : "Play on repeat"))
            {
                // On repeat, as long as the longer of the haptics and the video lasts
                hapticVideo.Loop = !hapticVideo.Loop;
            }
        }

        /// <summary>Has the video play with the AHAP file, or without haptics.</summary>
        private void SetVideoHaptics(bool withHaptics)
        {
            var path = withHaptics ? Bundle(SintelAhap) : "";
            hapticVideo.AndroidHapticsPath = path;
            hapticVideo.IOSHapticsPath = path;
        }

#if UNITY_IOS && !UNITY_EDITOR
        private void DrawIOS()
        {
            Heading("iOS");
            if (Button(hapticsMuted ? "Unmute haptics" : "Mute haptics"))
            {
                // Mutes the haptics of the AHAP files, not the built-in effects. Playbacks go on
                // meanwhile, and their audio plays on
                Service.SetAHAPHapticsMuted(!hapticsMuted);
                RefreshMutes();
            }
            if (Button(audioMuted ? "Unmute audio" : "Mute audio"))
            {
                // Mutes the audio of the media the files reference
                Service.SetAHAPAudioMuted(!audioMuted);
                RefreshMutes();
            }
            if (Button("Built-in iOS \"Selection\""))
            {
                Service.PlayPredefinedIOSEffect(IOSBuiltInEffect.Selection);
                Report("Played the built-in \"Selection\" effect");
            }
        }

        private void RefreshMutes()
        {
            hapticsMuted = Service.IsAHAPHapticsMuted();
            audioMuted = Service.IsAHAPAudioMuted();
        }
#else
        private void RefreshMutes()
        {
        }
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        private void DrawAndroid()
        {
            Heading("Android");
            if (Button("Play XML with accurate pulses"))
            {
                // Vibration XML files play with the media they link in an hl_media comment. Accurate
                // pulses play as the device's primitives
                Try(() => Service.PlayAndroidXML(EnvelopeXml, new PlaybackOptions { AccuratePulses = true },
                    () => Report("XML played")));
            }
            if (Button(heartbeat == null ? "Play repeating XML" : "Stop repeating XML"))
            {
                if (heartbeat != null)
                {
                    heartbeat.Abort();
                }
                else
                {
                    // Repeating effects play until their playback is aborted
                    heartbeat = PlayUntilComplete(
                        onCompletion => Service.PlayAndroidXML(HeartbeatXml, null, onCompletion),
                        () => heartbeat = null, "Heartbeat stopped");
                }
            }
            if (Button("Play AHAP as on a level 1 device"))
            {
                // HapticSupportLevel loads the file for another playback method than the device's best:
                // here on/off haptics
                Try(() => Service.PlayAHAP(ButtonAhap, new PlaybackOptions { HapticSupportLevel = 1, AccuratePulses = true },
                    () => Report("AHAP played as on/off haptics")));
            }
            if (Button("Preload XML and read its metadata"))
            {
                Service.PreloadAndroidXML(EnvelopeXml, -1, () =>
                    Service.GetAndroidXMLMetadata(EnvelopeXml, metadata =>
                        Report("Preloaded: " + Describe(EnvelopeXml, metadata))));
            }
            if (Button("Read the repeating XML's metadata"))
            {
                // A file with repeating effects has no duration
                Service.GetAndroidXMLMetadata(HeartbeatXml, metadata => Report(Describe(HeartbeatXml, metadata)));
            }
            if (Button("Unload XML"))
            {
                Service.UnloadAndroidXML(EnvelopeXml);
                Report("XML unloaded");
            }
            if (Button("Unload all XML"))
            {
                Service.UnloadAllAndroidXML();
                Report("All XML files unloaded");
            }
            if (Button("Read the device's haptic capabilities"))
            {
                var capabilities = Service.GetAndroidCapabilities();
                Report($"Haptic support level {capabilities.HapticSupportLevel}, " +
                    $"envelopes: {capabilities.AreEnvelopeHapticsSupported}, " +
                    $"vendor haptics: {capabilities.AreVendorHapticsSupported}, " +
                    $"resonance: {capabilities.ResonanceFrequency?.ToString() ?? "unknown"} Hz, " +
                    $"frequencies: {capabilities.MinFrequency?.ToString() ?? "?"}–{capabilities.MaxFrequency?.ToString() ?? "?"} Hz");
            }
            if (Button("Built-in Android \"Tick\""))
            {
                Service.PlayPredefinedAndroidEffect(AndroidBuiltInEffect.Tick);
                Report("Played the built-in \"Tick\" effect");
            }
        }

        private void DrawDeprecated()
        {
            Heading("Android, deprecated formats");
            // HAC and HLA files are deprecated: export AHAP or vibration XML files from Hapticlabs Studio
            // instead
#pragma warning disable 618
            if (Button("Play HAC (deprecated)"))
            {
                Service.PlayHAC(EightBitHac, () => Report("HAC played"), Report);
            }
            if (Button("Play HLA (deprecated)"))
            {
                // This one references an audio file that plays along
                Service.PlayHLA(EightBitHla, () => Report("HLA played"), Report);
            }
            if (Button("Play HAC by its path (deprecated)"))
            {
                // Plays a HAC file or a directory of HLA and OGG files
                Service.PlayAndroid(EightBitHac, () => Report("HAC played by its path"), Report);
            }
            if (Button("Preload HAC (deprecated)"))
            {
                Service.PreloadAndroid(EightBitHac);
                Report("HAC preloaded");
            }
            if (Button("Unload HAC (deprecated)"))
            {
                Service.Unload(EightBitHac);
                Report("HAC unloaded");
            }
#pragma warning restore 618
            if (Button("Preload OGG"))
            {
                // OGG files are only preloaded and cached if their uncompressed size is less than 1 MB
                // (see Android's SoundPool documentation)
                Service.PreloadOGG(EightBitOgg);
                Report("OGG preloaded");
            }
            if (Button("Play OGG"))
            {
                // OGG files need haptic support level 3
                Service.PlayOGG(EightBitOgg, () => Report("OGG played"), Report);
            }
            if (Button("Unload OGG"))
            {
                Service.UnloadOGG(EightBitOgg);
                Report("OGG unloaded");
            }
            if (Button("Unload all HAC and OGG"))
            {
                // AHAP and vibration XML files stay loaded, see UnloadAllHaptics
                Service.UnloadAll();
                Report("All HAC and OGG files unloaded");
            }
        }
#endif

        /// <summary>
        /// Starts a playback with <paramref name="play"/>, and returns it while it plays, so that a
        /// button can abort it: null if it completed at once. <paramref name="forget"/> drops it once
        /// it's complete, before <paramref name="done"/> is reported.
        /// </summary>
        private HapticPlayback PlayUntilComplete(
            Func<HapticlabsService.CompletionCallback, HapticPlayback> play, Action forget, string done)
        {
            status = "Playing";
            var playback = play(() =>
            {
                forget();
                Report(done);
            });
            return playback.IsComplete ? null : playback;
        }

        private void Heading(string title)
        {
            GUILayout.Space(12);
            GUILayout.Label(title, headingStyle);
        }

        private static bool Button(string label)
        {
            return GUILayout.Button(label, ButtonHeight);
        }

        private void Report(string message)
        {
            status = message;
        }

        /// <summary>Runs an action, and reports the exception it throws for options outside of their ranges.</summary>
        private void Try(Action action)
        {
            try
            {
                action();
            }
            catch (ArgumentOutOfRangeException exception)
            {
                Report(exception.Message);
            }
        }

        /// <summary>What a file's metadata says.</summary>
        private static string Describe(string path, HapticMetadata metadata)
        {
            if (metadata == null)
            {
                return path + " can't be read";
            }
            var lasts = metadata.Duration.HasValue
                ? $"lasts {metadata.Duration.Value.TotalSeconds:F2} s"
                : "repeats forever";
            var media = metadata.MediaPaths.Length == 0
                ? ""
                : $" with {(metadata.ReferencesAudio ? "audio" : "media")}: {string.Join(", ", metadata.MediaPaths)}";
            return $"{path} {lasts}{media}";
        }

        /// <summary>The path of a file of Assets/StreamingAssets on the platform the sample runs on.</summary>
        private static string Bundle(string streamingAssetsPath)
        {
            return HapticlabsService.StreamingAssetsPath(streamingAssetsPath);
        }
    }
}
