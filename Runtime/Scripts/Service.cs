using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading;
#if UNITY_IOS && !UNITY_EDITOR
using AOT;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
#endif

namespace Hapticlabs.Player
{

    public enum IOSBuiltInEffect
    {
        Light,
        Medium,
        Heavy,
        Rigid,
        Soft,
        Error,
        Warning,
        Success,
        Selection,
    };

    public enum AndroidBuiltInEffect
    {
        Click,
        DoubleClick,
        HeavyClick,
        Tick
    };

    /// <summary>
    /// How a file plays. The scales and the offset change the haptics, and <see cref="DurationScale"/> stretches
    /// the audio of the file's media along with them.
    /// </summary>
    [Serializable]
    public sealed class PlaybackOptions
    {
        /// <summary>
        /// The playback method to load for, as a haptic support level from 0 to 4, such as 3 to always play OGGs.
        /// -1 for the device's level. Only applies on Android.
        /// </summary>
        public int HapticSupportLevel = -1;

        /// <summary>
        /// Where to start playing, in seconds after the start, in the playback's time, where
        /// <see cref="DurationScale"/> stretched the haptics and the audio. Haptics and audio that started before
        /// then play from there on, except transients, which can't start part-way through. 0 or more.
        /// </summary>
        public double Seek = 0;

        /// <summary>What to multiply the intensity of the haptics with, up to full scale. 0 or more.</summary>
        public double AmplitudeScale = 1;

        /// <summary>What to add to the sharpness of the haptics, from -1 to 1. It stays from 0 to 1.</summary>
        public double FrequencyOffset = 0;

        /// <summary>
        /// What to multiply the durations of the haptics with, such as 2 to play them half as fast. More than 0.
        /// Transients stay transients. Stretches the media's audio too, by 0.5 to 2.
        /// </summary>
        public double DurationScale = 1;

        /// <summary>
        /// Whether pulses play as the device's primitives on haptic support levels 1, 2 and 4, which is crisper,
        /// but silences the other haptics around each pulse for about a tenth of a second. Only applies on Android.
        /// </summary>
        public bool AccuratePulses = false;

        /// <summary>The volume of the media's audio, from 0 for silence to 1 for the volume the file sets.</summary>
        public double AudioVolume = 1;

        /// <summary>A copy of these options, with <paramref name="seek"/> in place of their <see cref="Seek"/>.</summary>
        internal PlaybackOptions WithSeek(double seek)
        {
            var copy = (PlaybackOptions)MemberwiseClone();
            copy.Seek = seek;
            return copy;
        }

        /// <summary>Whether <paramref name="other"/> has the same values, other than <see cref="Seek"/>.</summary>
        internal bool EqualsIgnoringSeek(PlaybackOptions other)
        {
            return other != null &&
                   other.HapticSupportLevel == HapticSupportLevel &&
                   other.AmplitudeScale == AmplitudeScale &&
                   other.FrequencyOffset == FrequencyOffset &&
                   other.DurationScale == DurationScale &&
                   other.AccuratePulses == AccuratePulses &&
                   other.AudioVolume == AudioVolume;
        }

        /// <summary>Throws an <see cref="ArgumentOutOfRangeException"/> for a value outside of its range.</summary>
        public void Validate()
        {
            if (HapticSupportLevel < -1 || HapticSupportLevel > 4)
                throw new ArgumentOutOfRangeException(nameof(HapticSupportLevel), HapticSupportLevel, "must be 0 to 4, or -1 for the device's");
            if (!(Seek >= 0) || double.IsInfinity(Seek))
                throw new ArgumentOutOfRangeException(nameof(Seek), Seek, "must be 0 or more");
            if (!(AmplitudeScale >= 0) || double.IsInfinity(AmplitudeScale))
                throw new ArgumentOutOfRangeException(nameof(AmplitudeScale), AmplitudeScale, "must be 0 or more");
            if (!(FrequencyOffset >= -1 && FrequencyOffset <= 1))
                throw new ArgumentOutOfRangeException(nameof(FrequencyOffset), FrequencyOffset, "must be from -1 to 1");
            if (!(DurationScale > 0) || double.IsInfinity(DurationScale))
                throw new ArgumentOutOfRangeException(nameof(DurationScale), DurationScale, "must be more than 0");
            if (!(AudioVolume >= 0 && AudioVolume <= 1))
                throw new ArgumentOutOfRangeException(nameof(AudioVolume), AudioVolume, "must be from 0 to 1");
        }
    }

    /// <summary>What a haptic file plays.</summary>
    public sealed class HapticMetadata
    {
        /// <summary>
        /// The media the file links to, each as an http(s) URL, an absolute path in the filesystem or a path in
        /// the app's assets (Android) or main bundle (iOS). Empty if it links none.
        /// </summary>
        public string[] MediaPaths;

        /// <summary>
        /// How long the file plays: until both its haptics and its media end. Null if its haptics repeat forever.
        /// </summary>
        public TimeSpan? Duration;

        /// <summary>Whether any of the media has audio.</summary>
        public bool ReferencesAudio;

        /// <summary>Whether any of the media has video.</summary>
        public bool ReferencesVideo;

        /// <summary>
        /// Reads the metadata as the native players report it: the media paths one per line, and the duration in
        /// seconds, or -1 if the haptics repeat forever.
        /// </summary>
        internal static HapticMetadata Of(string mediaPaths, double durationSeconds, bool referencesAudio, bool referencesVideo)
        {
            return new HapticMetadata
            {
                MediaPaths = string.IsNullOrEmpty(mediaPaths) ? new string[0] : mediaPaths.Split('\n'),
                Duration = durationSeconds < 0 ? (TimeSpan?)null : TimeSpan.FromSeconds(durationSeconds),
                ReferencesAudio = referencesAudio,
                ReferencesVideo = referencesVideo,
            };
        }
    }

    /// <summary>The haptic capabilities of the Android device the app runs on.</summary>
    public sealed class AndroidHapticCapabilities
    {
        /// <summary>The device's haptic support level, from 0 to 4, which sets how files play.</summary>
        public int HapticSupportLevel;

        /// <summary>Whether the device vibrates on and off.</summary>
        public bool AreOnOffHapticsSupported;

        /// <summary>Whether the device vibrates at different amplitudes.</summary>
        public bool AreAmplitudeControlHapticsSupported;

        /// <summary>Whether the device plays haptics along with audio.</summary>
        public bool AreAudioCoupledHapticsSupported;

        /// <summary>Whether the device plays envelope effects, of amplitude and frequency curves.</summary>
        public bool AreEnvelopeHapticsSupported;

        /// <summary>Whether the OS has a vendor haptics engine, such as Xiaomi's for IEEE 2861.3.</summary>
        public bool AreVendorHapticsSupported;

        /// <summary>The version of the format the vendor haptics engine plays, or null without one.</summary>
        public int? VendorHapticsVersion;

        /// <summary>The resonance frequency of the vibrator, in Hz, or null if the device doesn't report it.</summary>
        public float? ResonanceFrequency;

        /// <summary>The Q factor of the vibrator, or null if the device doesn't report it.</summary>
        public float? QFactor;

        /// <summary>The lowest frequency the vibrator plays, in Hz. Null before Android 16.</summary>
        public float? MinFrequency;

        /// <summary>The highest frequency the vibrator plays, in Hz. Null before Android 16.</summary>
        public float? MaxFrequency;

        /// <summary>The highest acceleration the vibrator reaches, in g. Null before Android 16.</summary>
        public float? MaxAcceleration;

        /// <summary>The acceleration the vibrator reaches, in g, by frequency in Hz. Null before Android 16.</summary>
        public Dictionary<int, float> FrequencyResponse;

        /// <summary>The shortest duration of an envelope's control point, in milliseconds. Null before Android 16.</summary>
        public long? EnvelopeControlPointMinDurationMillis;

        /// <summary>The longest duration of an envelope's control point, in milliseconds. Null before Android 16.</summary>
        public long? EnvelopeControlPointMaxDurationMillis;

        /// <summary>The longest duration of an envelope, in milliseconds. Null before Android 16.</summary>
        public long? EnvelopeMaxDurationMillis;

        /// <summary>The most control points an envelope has. Null before Android 16.</summary>
        public int? EnvelopeMaxControlPointCount;

        /// <summary>A value the device reports as a float, which is NaN where it reports none.</summary>
        internal static float? Reported(float value)
        {
            return float.IsNaN(value) ? (float?)null : value;
        }
    }

    /// <summary>A playback of a haptic file, which completes when it's complete or aborted.</summary>
    public sealed class HapticPlayback
    {
        private readonly Action abort;

        /// <summary>Whether the playback is complete or aborted.</summary>
        public bool IsComplete { get; private set; }

        internal HapticPlayback(Action abort)
        {
            this.abort = abort;
        }

        /// <summary>A playback that is complete already, of a file that plays nothing.</summary>
        internal static HapticPlayback Completed()
        {
            return new HapticPlayback(null) { IsComplete = true };
        }

        internal void Complete()
        {
            IsComplete = true;
        }

        /// <summary>
        /// Aborts the playback, which completes it. Does nothing once it's complete, or for the deprecated
        /// formats.
        /// </summary>
        public void Abort()
        {
            if (!IsComplete)
            {
                abort?.Invoke();
            }
        }
    }

    /// <summary>
    /// Plays Hapticlabs Studio's exports: AHAP files on both platforms and vibration XML files on Android, through
    /// the haptics engine, which mixes the haptics of the files playing together, plays the audio of the media
    /// they link, and caches what it renders on disk; and the deprecated HLA, HAC and OGG formats on Android.
    /// Callbacks are called on Unity's main thread.
    /// </summary>
    public class HapticlabsService
    {
        public delegate void CompletionCallback();
        public delegate void FailureCallback(string errorMessage);
        /// <summary>Gets what a file plays, or null if it can't be read.</summary>
        public delegate void MetadataCallback(HapticMetadata metadata);

        private static HapticlabsService _instance;
        public static HapticlabsService Instance => _instance ?? (_instance = new HapticlabsService());

        private static readonly PlaybackOptions DefaultOptions = new PlaybackOptions();

        /// <summary>Unity's main thread, which the service is first used on, and which the callbacks run on</summary>
        private readonly SynchronizationContext unityThread = SynchronizationContext.Current;

        private int nextPlaybackId = 0;

        /// <summary>Runs <paramref name="action"/> on Unity's main thread, where the players call back from other threads.</summary>
        private void OnUnityThread(Action action)
        {
            if (action == null) return;
            if (unityThread == null) action();
            else unityThread.Post(_ => action(), null);
        }

        private int NextPlaybackId()
        {
            return Interlocked.Increment(ref nextPlaybackId);
        }

        /// <summary>
        /// The format the haptics engine plays a file as on Android, by its extension: "ahap" or "xml", or null
        /// for the deprecated formats, OGG files and directories.
        /// </summary>
        public static string AndroidFormatOf(string path)
        {
            switch (ExtensionOf(path))
            {
                case "ahap": return "ahap";
                case "xml": return "xml";
                default: return null;
            }
        }

        /// <summary>
        /// The file of the platform the app runs on that the haptics engine plays there: on a device, the path for
        /// its platform, unless it's empty. Null in the Editor and on other platforms.
        /// </summary>
        /// <exception cref="ArgumentException">On Android, for a path of another format than AHAP or vibration XML</exception>
        internal static string EngineFileOf(string androidPath, string iosPath)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (string.IsNullOrEmpty(androidPath)) return null;
            if (AndroidFormatOf(androidPath) == null)
            {
                throw new ArgumentException($"The haptics engine plays AHAP and vibration XML files: {androidPath}", nameof(androidPath));
            }
            return androidPath;
#elif UNITY_IOS && !UNITY_EDITOR
            return string.IsNullOrEmpty(iosPath) ? null : iosPath;
#else
            return null;
#endif
        }

        /// <summary>
        /// Plays a file that <see cref="EngineFileOf"/> gave with the haptics engine, telling
        /// <paramref name="onStart"/> when the playback starts.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException">For options outside of their ranges</exception>
        internal HapticPlayback PlayEngineFile(string path, PlaybackOptions options, Action<PlaybackStart> onStart, CompletionCallback onCompletion)
        {
            options.Validate();
#if UNITY_ANDROID && !UNITY_EDITOR
            return PlayWithEngine(AndroidFormatOf(path), path, options, onStart, onCompletion);
#elif UNITY_IOS && !UNITY_EDITOR
            return PlayWithEngine(path, options, onStart, onCompletion);
#else
            throw new InvalidOperationException("The haptics engine only plays on Android and iOS devices");
#endif
        }

        /// <summary>
        /// The path the service plays a file of Assets/StreamingAssets from, on the platform the app runs on: under
        /// Data/Raw in the iOS app's main bundle, and unchanged in the Android app's assets, and elsewhere.
        /// </summary>
        public static string StreamingAssetsPath(string streamingAssetsPath)
        {
            if (string.IsNullOrEmpty(streamingAssetsPath) || Application.platform != RuntimePlatform.IPhonePlayer)
            {
                return streamingAssetsPath;
            }
            return "Data/Raw/" + streamingAssetsPath;
        }

        /// <summary>The extension of <paramref name="path"/> in lower case, or an empty string without one.</summary>
        private static string ExtensionOf(string path)
        {
            if (string.IsNullOrEmpty(path)) return "";
            int dot = path.LastIndexOf('.');
            return dot <= path.LastIndexOf('/') ? "" : path.Substring(dot + 1).ToLowerInvariant();
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject hapticlabsPlayer;
        private AndroidJavaObject activity;
        /// <summary>The engine's players, through the package's Java helper (Plugins/Android/HapticlabsEnginePlayers.java)</summary>
        private readonly AndroidJavaClass enginePlayers = new AndroidJavaClass("io.hapticlabs.unityplayer.HapticlabsEnginePlayers");

        // Callback proxy for the deprecated player's Kotlin Function0
        private class PlayCallback : AndroidJavaProxy
        {
            private readonly Action completionCallback;

            public PlayCallback(Action completionCallback) : base("kotlin.jvm.functions.Function0")
            {
                this.completionCallback = completionCallback;
            }

            public object invoke()
            {
                completionCallback?.Invoke();
                return null;
            }
        }

        /// <summary>What the Java helper reports the start of a playback to</summary>
        private class StartProxy : AndroidJavaProxy
        {
            private readonly Action<long, double> callback;

            public StartProxy(Action<long, double> callback) : base("io.hapticlabs.unityplayer.HapticlabsEnginePlayers$StartCallback")
            {
                this.callback = callback;
            }

            public void onStart(long uptimeMillis, double mediaSpeed)
            {
                callback(uptimeMillis, mediaSpeed);
            }
        }

        private static readonly AndroidJavaClass systemClock = new AndroidJavaClass("android.os.SystemClock");

        /// <summary>The clock of the engine's playback starts on Android: the uptime, in seconds</summary>
        private static double UptimeSeconds()
        {
            return systemClock.CallStatic<long>("uptimeMillis") / 1000.0;
        }

        /// <summary>What the Java helper reports a file's metadata to</summary>
        private class MetadataProxy : AndroidJavaProxy
        {
            private readonly Action<HapticMetadata> callback;

            public MetadataProxy(Action<HapticMetadata> callback) : base("io.hapticlabs.unityplayer.HapticlabsEnginePlayers$MetadataCallback")
            {
                this.callback = callback;
            }

            public void onMetadata(string mediaPaths, double durationSeconds, bool referencesAudio, bool referencesVideo)
            {
                callback(HapticMetadata.Of(mediaPaths, durationSeconds, referencesAudio, referencesVideo));
            }

            public void onNone()
            {
                callback(null);
            }
        }

        /// <summary>
        /// Starts playback through one of the Android player's methods that return a function aborting the playback.
        /// Unity matches Java methods by return type too, so these must be called with one; the abort function is not kept.
        /// </summary>
        private void StartPlayback(string methodName, string path, CompletionCallback onCompletion)
        {
            using (hapticlabsPlayer.Call<AndroidJavaObject>(methodName, path, new PlayCallback(() => OnUnityThread(() => onCompletion?.Invoke())))) { }
        }

        /// <summary>
        /// Plays a file with the engine's player of <paramref name="format"/>, through the Java helper, telling
        /// <paramref name="onStart"/>, if any, when the playback starts.
        /// </summary>
        private HapticPlayback PlayWithEngine(string format, string path, PlaybackOptions options, Action<PlaybackStart> onStart, CompletionCallback onCompletion)
        {
            int id = NextPlaybackId();
            var playback = new HapticPlayback(() => enginePlayers.CallStatic("abortPlayback", id));
            try
            {
                enginePlayers.CallStatic(
                    "play", activity, format, path, options.HapticSupportLevel, (long)Math.Round(options.Seek * 1000),
                    options.AmplitudeScale, options.FrequencyOffset, options.DurationScale, options.AccuratePulses,
                    options.AudioVolume, id,
                    new StartProxy((uptimeMillis, mediaSpeed) => OnUnityThread(() =>
                        onStart?.Invoke(new PlaybackStart(uptimeMillis / 1000.0, mediaSpeed, UptimeSeconds)))),
                    new AndroidJavaRunnable(() => OnUnityThread(() =>
                    {
                        playback.Complete();
                        onCompletion?.Invoke();
                    })));
            }
            catch (Exception e)
            {
                Debug.LogError($"[Hapticlabs.Player.Service] Android play error: {e.Message}");
                playback.Complete();
                onCompletion?.Invoke();
            }
            return playback;
        }

        private void PreloadWithEngine(string format, string path, int hapticSupportLevel, CompletionCallback onLoaded)
        {
            try
            {
                enginePlayers.CallStatic("preload", activity, format, path, hapticSupportLevel,
                    new AndroidJavaRunnable(() => OnUnityThread(() => onLoaded?.Invoke())));
            }
            catch (Exception e)
            {
                Debug.LogError($"[Hapticlabs.Player.Service] Android preload error: {e.Message}");
            }
        }

        private void UnloadWithEngine(string format, string path, int hapticSupportLevel)
        {
            try
            {
                enginePlayers.CallStatic("unload", activity, format, path, hapticSupportLevel);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Hapticlabs.Player.Service] Android unload error: {e.Message}");
            }
        }

        private void UnloadAllWithEngine(string format)
        {
            try
            {
                enginePlayers.CallStatic("unloadAll", activity, format);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Hapticlabs.Player.Service] Android unloadAll error: {e.Message}");
            }
        }

        private void GetMetadataWithEngine(string format, string path, MetadataCallback onMetadata)
        {
            try
            {
                enginePlayers.CallStatic("getMetadata", activity, format, path,
                    new MetadataProxy(metadata => OnUnityThread(() => onMetadata?.Invoke(metadata))));
            }
            catch (Exception e)
            {
                Debug.LogError($"[Hapticlabs.Player.Service] Android getMetadata error: {e.Message}");
                OnUnityThread(() => onMetadata?.Invoke(null));
            }
        }

        /// <summary>Plays through one of the deprecated player's methods, as a playback that can't be aborted.</summary>
        private HapticPlayback PlayDeprecated(Action<CompletionCallback> start, CompletionCallback onCompletion)
        {
            var playback = new HapticPlayback(null);
            start(() =>
            {
                playback.Complete();
                onCompletion?.Invoke();
            });
            return playback;
        }
#endif

        private HapticlabsService()
        {
            // Optional: platform-specific initialization
#if UNITY_ANDROID && !UNITY_EDITOR
			// Android initialization here
            using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                this.activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                this.hapticlabsPlayer = new AndroidJavaObject("io.hapticlabs.hapticlabsplayer.HapticlabsPlayer", activity);
            }
#endif
        }

        ~HapticlabsService()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (hapticlabsPlayer != null)
            {
                hapticlabsPlayer.Dispose();
                hapticlabsPlayer = null;
            }
            if (activity != null)
            {
                activity.Dispose();
                activity = null;
            }
#endif
        }

        /// <summary>
        /// Plays a haptic pattern for the current platform (Android or iOS), with the default <see cref="PlaybackOptions"/>.
        /// </summary>
        /// <param name="androidPath">Path to the Android file in Android's assets/ directory: an .ahap or .xml file, which the haptics engine plays, or a deprecated .hac, .hla or .ogg file or a directory of them. For files in Unity's Assets/StreamingAssets, use the relative path, e.g. for "Assets/StreamingAssets/AndroidSamples/envelope.xml", use "AndroidSamples/envelope.xml"</param>
        /// <param name="iosPath">Path to the iOS .ahap file in the iOS app's main bundle. For files in Unity's Assets/StreamingAssets, add the prefix "Data/Raw/", e.g. for "Assets/StreamingAssets/iOSSamples/Button.ahap", use "Data/Raw/iOSSamples/Button.ahap"</param>
        /// <param name="onCompletion">Callback invoked once the playback is complete or aborted.</param>
        /// <param name="onFailure">Callback invoked if a deprecated format fails to play.</param>
        /// <returns>The playback, to abort it. Complete at once if there is no path for the platform.</returns>
        public HapticPlayback Play(string androidPath, string iosPath, CompletionCallback onCompletion = null, FailureCallback onFailure = null)
        {
            return Play(androidPath, iosPath, null, onCompletion, onFailure);
        }

        /// <summary>
        /// Plays a haptic pattern for the current platform (Android or iOS). On Android, the file plays by its
        /// extension: .ahap and .xml files like <see cref="PlayAHAP"/> and PlayAndroidXML, the deprecated
        /// formats like PlayHAC, PlayHLA, PlayOGG or a directory of them, without the options and without aborting.
        /// </summary>
        /// <param name="androidPath">Path to the Android file in Android's assets/ directory, see the other overload.</param>
        /// <param name="iosPath">Path to the iOS .ahap file in the iOS app's main bundle, see the other overload.</param>
        /// <param name="options">How the file plays. Null for the defaults. Throws an <see cref="ArgumentOutOfRangeException"/> for values outside of their ranges.</param>
        /// <param name="onCompletion">Callback invoked once the playback is complete or aborted.</param>
        /// <param name="onFailure">Callback invoked if a deprecated format fails to play.</param>
        /// <returns>The playback, to abort it. Complete at once if there is no path for the platform.</returns>
        public HapticPlayback Play(string androidPath, string iosPath, PlaybackOptions options, CompletionCallback onCompletion = null, FailureCallback onFailure = null)
        {
            options = options ?? DefaultOptions;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (string.IsNullOrEmpty(androidPath)) return HapticPlayback.Completed();
            string format = AndroidFormatOf(androidPath);
            if (format != null)
            {
                options.Validate();
                return PlayWithEngine(format, androidPath, options, null, onCompletion);
            }
#pragma warning disable 618
            switch (ExtensionOf(androidPath))
            {
                case "hla":
                    return PlayDeprecated(completion => PlayHLA(androidPath, completion, onFailure), onCompletion);
                case "ogg":
                    return PlayDeprecated(completion => PlayOGG(androidPath, completion, onFailure), onCompletion);
                default:
                    return PlayDeprecated(completion => PlayAndroid(androidPath, completion, onFailure), onCompletion);
            }
#pragma warning restore 618
#elif UNITY_IOS && !UNITY_EDITOR
            if (string.IsNullOrEmpty(iosPath)) return HapticPlayback.Completed();
            options.Validate();
            return PlayWithEngine(iosPath, options, null, onCompletion);
#else
            Debug.Log($"[Hapticlabs.Player.Service] Play called with patterns '{androidPath}' and '{iosPath}' (no-op in editor or unsupported platform)");
            return HapticPlayback.Completed();
#endif
        }

        /// <summary>
        /// Preloads the file that <see cref="Play"/> plays on the current platform, so that it plays with low
        /// latency, like <see cref="PreloadAHAP"/> and PreloadAndroidXML. On Android, an .ogg file preloads like
        /// PreloadOGG, and a .hac file or a directory like PreloadAndroid; an .hla file can't be preloaded by itself.
        /// </summary>
        /// <param name="androidPath">Path to the Android file, as for <see cref="Play"/>.</param>
        /// <param name="iosPath">Path to the iOS .ahap file, as for <see cref="Play"/>.</param>
        /// <param name="hapticSupportLevel">The playback method to load for on Android, see <see cref="PlaybackOptions.HapticSupportLevel"/>.</param>
        /// <param name="onLoaded">Callback invoked once the file is loaded, for the haptics engine's formats.</param>
        public void PreloadHaptics(string androidPath, string iosPath, int hapticSupportLevel = -1, CompletionCallback onLoaded = null)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (string.IsNullOrEmpty(androidPath)) return;
            string format = AndroidFormatOf(androidPath);
            if (format != null)
            {
                PreloadWithEngine(format, androidPath, hapticSupportLevel, onLoaded);
                return;
            }
#pragma warning disable 618
            switch (ExtensionOf(androidPath))
            {
                case "ogg":
                    PreloadOGG(androidPath);
                    break;
                case "hla":
                    Debug.LogError($"[Hapticlabs.Player.Service] HLA files are preloaded by their directory, not {androidPath}");
                    break;
                default:
                    PreloadAndroid(androidPath);
                    break;
            }
#pragma warning restore 618
#elif UNITY_IOS && !UNITY_EDITOR
            if (string.IsNullOrEmpty(iosPath)) return;
            PreloadWithEngine(iosPath, onLoaded);
#else
            Debug.Log($"[Hapticlabs.Player.Service] PreloadHaptics called with patterns '{androidPath}' and '{iosPath}' (no-op in editor or unsupported platform)");
#endif
        }

        /// <summary>Unloads the file that <see cref="PreloadHaptics"/> preloaded on the current platform.</summary>
        /// <param name="androidPath">Path to the Android file, as for <see cref="Play"/>.</param>
        /// <param name="iosPath">Path to the iOS .ahap file, as for <see cref="Play"/>.</param>
        /// <param name="hapticSupportLevel">The level the file was preloaded with.</param>
        public void UnloadHaptics(string androidPath, string iosPath, int hapticSupportLevel = -1)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (string.IsNullOrEmpty(androidPath)) return;
            string format = AndroidFormatOf(androidPath);
            if (format != null)
            {
                UnloadWithEngine(format, androidPath, hapticSupportLevel);
                return;
            }
#pragma warning disable 618
            switch (ExtensionOf(androidPath))
            {
                case "ogg":
                    UnloadOGG(androidPath);
                    break;
                case "hla":
                    Debug.LogError($"[Hapticlabs.Player.Service] HLA files are unloaded by their directory, not {androidPath}");
                    break;
                default:
                    Unload(androidPath);
                    break;
            }
#pragma warning restore 618
#elif UNITY_IOS && !UNITY_EDITOR
            if (string.IsNullOrEmpty(iosPath)) return;
            _unloadIOSAHAP(iosPath);
#else
            Debug.Log($"[Hapticlabs.Player.Service] UnloadHaptics called with patterns '{androidPath}' and '{iosPath}' (no-op in editor or unsupported platform)");
#endif
        }

        /// <summary>
        /// Unloads all AHAP and vibration XML files that were preloaded. The deprecated formats and OGG files stay
        /// loaded, see UnloadAll.
        /// </summary>
        public void UnloadAllHaptics()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            UnloadAllWithEngine("ahap");
            UnloadAllWithEngine("xml");
#elif UNITY_IOS && !UNITY_EDITOR
            _unloadAllIOSAHAP();
#else
            Debug.Log("[Hapticlabs.Player.Service] UnloadAllHaptics called (no-op in editor or unsupported platform)");
#endif
        }

        /// <summary>
        /// Gets what the file that <see cref="Play"/> plays on the current platform plays, or null if it can't be
        /// read, or is of one of the deprecated formats, an .ogg file or a directory.
        /// </summary>
        /// <param name="androidPath">Path to the Android file, as for <see cref="Play"/>.</param>
        /// <param name="iosPath">Path to the iOS .ahap file, as for <see cref="Play"/>.</param>
        /// <param name="onMetadata">Callback invoked with the metadata.</param>
        public void GetHapticsMetadata(string androidPath, string iosPath, MetadataCallback onMetadata)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            string format = string.IsNullOrEmpty(androidPath) ? null : AndroidFormatOf(androidPath);
            if (format == null)
            {
                OnUnityThread(() => onMetadata?.Invoke(null));
                return;
            }
            GetMetadataWithEngine(format, androidPath, onMetadata);
#elif UNITY_IOS && !UNITY_EDITOR
            if (string.IsNullOrEmpty(iosPath))
            {
                OnUnityThread(() => onMetadata?.Invoke(null));
                return;
            }
            GetMetadataWithEngine(iosPath, onMetadata);
#else
            Debug.Log($"[Hapticlabs.Player.Service] GetHapticsMetadata called with patterns '{androidPath}' and '{iosPath}' (no-op in editor or unsupported platform)");
            OnUnityThread(() => onMetadata?.Invoke(null));
#endif
        }

        /// <summary>
        /// Plays an .ahap file on Android and iOS, together with the .ahap files its description lists and the
        /// audio files it references. Plays right away if the file is preloaded, see <see cref="PreloadAHAP"/>.
        /// </summary>
        /// <param name="path">Path to the .ahap file. On Android, in Android's assets/ directory, e.g. "iOSSamples/Button.ahap" for "Assets/StreamingAssets/iOSSamples/Button.ahap"; on iOS, in the app's main bundle, e.g. "Data/Raw/iOSSamples/Button.ahap" for the same file.</param>
        /// <param name="options">How the file plays. Null for the defaults. Throws an <see cref="ArgumentOutOfRangeException"/> for values outside of their ranges.</param>
        /// <param name="onCompletion">Callback invoked once the playback is complete or aborted.</param>
        /// <returns>The playback, to abort it.</returns>
        public HapticPlayback PlayAHAP(string path, PlaybackOptions options = null, CompletionCallback onCompletion = null)
        {
            options = options ?? DefaultOptions;
            options.Validate();
#if UNITY_ANDROID && !UNITY_EDITOR
            return PlayWithEngine("ahap", path, options, null, onCompletion);
#elif UNITY_IOS && !UNITY_EDITOR
            return PlayWithEngine(path, options, null, onCompletion);
#else
            Debug.Log($"[Hapticlabs.Player.Service] PlayAHAP called with pattern '{path}' (no-op in editor or unsupported platform)");
            return HapticPlayback.Completed();
#endif
        }

        /// <summary>
        /// Preloads an .ahap file for low-latency playback, and keeps it in memory until <see cref="UnloadAHAP"/>
        /// or <see cref="UnloadAllAHAP"/>.
        /// </summary>
        /// <param name="path">Path to the .ahap file, as for <see cref="PlayAHAP"/>.</param>
        /// <param name="hapticSupportLevel">The playback method to load for on Android, see <see cref="PlaybackOptions.HapticSupportLevel"/>.</param>
        /// <param name="onLoaded">Callback invoked once the file is loaded. From then on, <see cref="PlayAHAP"/> starts right away.</param>
        public void PreloadAHAP(string path, int hapticSupportLevel = -1, CompletionCallback onLoaded = null)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            PreloadWithEngine("ahap", path, hapticSupportLevel, onLoaded);
#elif UNITY_IOS && !UNITY_EDITOR
            PreloadWithEngine(path, onLoaded);
#else
            Debug.Log($"[Hapticlabs.Player.Service] PreloadAHAP called with pattern '{path}' (no-op in editor or unsupported platform)");
#endif
        }

        /// <summary>Unloads an .ahap file preloaded with <see cref="PreloadAHAP"/>.</summary>
        /// <param name="path">The path the file was preloaded with.</param>
        /// <param name="hapticSupportLevel">The level the file was preloaded with.</param>
        public void UnloadAHAP(string path, int hapticSupportLevel = -1)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            UnloadWithEngine("ahap", path, hapticSupportLevel);
#elif UNITY_IOS && !UNITY_EDITOR
            _unloadIOSAHAP(path);
#else
            Debug.Log($"[Hapticlabs.Player.Service] UnloadAHAP called with pattern '{path}' (no-op in editor or unsupported platform)");
#endif
        }

        /// <summary>Unloads all .ahap files preloaded with <see cref="PreloadAHAP"/>.</summary>
        public void UnloadAllAHAP()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            UnloadAllWithEngine("ahap");
#elif UNITY_IOS && !UNITY_EDITOR
            _unloadAllIOSAHAP();
#else
            Debug.Log("[Hapticlabs.Player.Service] UnloadAllAHAP called (no-op in editor or unsupported platform)");
#endif
        }

        /// <summary>Gets what an .ahap file plays.</summary>
        /// <param name="path">Path to the .ahap file, as for <see cref="PlayAHAP"/>.</param>
        /// <param name="onMetadata">Callback invoked with the file's metadata, or null if it can't be read.</param>
        public void GetAHAPMetadata(string path, MetadataCallback onMetadata)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            GetMetadataWithEngine("ahap", path, onMetadata);
#elif UNITY_IOS && !UNITY_EDITOR
            GetMetadataWithEngine(path, onMetadata);
#else
            Debug.Log($"[Hapticlabs.Player.Service] GetAHAPMetadata called with pattern '{path}' (no-op in editor or unsupported platform)");
            OnUnityThread(() => onMetadata?.Invoke(null));
#endif
        }

        /// <summary>
        /// Deletes the files rendered for .ahap and vibration XML files from disk, such as the audio extracted from
        /// their media. They are rendered again when the files play or preload next.
        /// </summary>
        public void ClearHapticsCache()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                enginePlayers.CallStatic("clearCache", activity);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Hapticlabs.Player.Service] Android clearCache error: {e.Message}");
            }
#elif UNITY_IOS && !UNITY_EDITOR
            _clearIOSHapticsCache();
#else
            Debug.Log("[Hapticlabs.Player.Service] ClearHapticsCache called (no-op in editor or unsupported platform)");
#endif
        }

        /// <summary>
        /// Plays a built-in haptic effect for the current platform.
        /// </summary>
        /// <param name="androidEffect">Android built-in effect enum value.</param>
        /// <param name="iosEffect">iOS built-in effect enum value.</param>
        public void PlayBuiltIn(AndroidBuiltInEffect androidEffect, IOSBuiltInEffect iosEffect)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            PlayPredefinedAndroidEffect(androidEffect);
#elif UNITY_IOS && !UNITY_EDITOR
            PlayPredefinedIOSEffect(iosEffect);
#else
            Debug.Log($"[Hapticlabs.Player.Service] PlayBuiltIn called with effects '{androidEffect}, {iosEffect}' (no-op in editor or unsupported platform)");
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        /// <summary>
        /// Plays a vibration XML file on Android, together with the media it links in an hl_media comment. Both
        /// of Android's root tags play, vibration-effect and hapticPattern. Repeating effects play until the
        /// playback is aborted.
        /// </summary>
        /// <param name="path">Path to the .xml file in Android's assets/ directory, e.g. "AndroidSamples/envelope.xml" for "Assets/StreamingAssets/AndroidSamples/envelope.xml".</param>
        /// <param name="options">How the file plays. Null for the defaults. Throws an <see cref="ArgumentOutOfRangeException"/> for values outside of their ranges.</param>
        /// <param name="onCompletion">Callback invoked once the playback is complete or aborted.</param>
        /// <returns>The playback, to abort it.</returns>
        public HapticPlayback PlayAndroidXML(string path, PlaybackOptions options = null, CompletionCallback onCompletion = null)
        {
            options = options ?? DefaultOptions;
            options.Validate();
            return PlayWithEngine("xml", path, options, null, onCompletion);
        }

        /// <summary>
        /// Preloads a vibration XML file for low-latency playback, and keeps it in memory until
        /// <see cref="UnloadAndroidXML"/> or <see cref="UnloadAllAndroidXML"/>.
        /// </summary>
        /// <param name="path">Path to the .xml file, as for <see cref="PlayAndroidXML"/>.</param>
        /// <param name="hapticSupportLevel">The playback method to load for, see <see cref="PlaybackOptions.HapticSupportLevel"/>.</param>
        /// <param name="onLoaded">Callback invoked once the file is loaded.</param>
        public void PreloadAndroidXML(string path, int hapticSupportLevel = -1, CompletionCallback onLoaded = null)
        {
            PreloadWithEngine("xml", path, hapticSupportLevel, onLoaded);
        }

        /// <summary>Unloads a vibration XML file preloaded with <see cref="PreloadAndroidXML"/>.</summary>
        /// <param name="path">The path the file was preloaded with.</param>
        /// <param name="hapticSupportLevel">The level the file was preloaded with.</param>
        public void UnloadAndroidXML(string path, int hapticSupportLevel = -1)
        {
            UnloadWithEngine("xml", path, hapticSupportLevel);
        }

        /// <summary>Unloads all vibration XML files preloaded with <see cref="PreloadAndroidXML"/>.</summary>
        public void UnloadAllAndroidXML()
        {
            UnloadAllWithEngine("xml");
        }

        /// <summary>Gets what a vibration XML file plays. The metadata of a file with repeating effects has no duration.</summary>
        /// <param name="path">Path to the .xml file, as for <see cref="PlayAndroidXML"/>.</param>
        /// <param name="onMetadata">Callback invoked with the file's metadata, or null if it can't be read.</param>
        public void GetAndroidXMLMetadata(string path, MetadataCallback onMetadata)
        {
            GetMetadataWithEngine("xml", path, onMetadata);
        }

            /// <summary>
            /// Plays a .hac file, or a directory of .hla and .ogg files, on Android.
            /// </summary>
            /// <param name="hacPath">Path to the .hac file. For files in Unity's Assets/StreamingAssets, use the relative path, e.g. for "Assets/StreamingAssets/AndroidSamples/Button.hac", use "AndroidSamples/Button.hac"</param>
            /// <param name="onCompletion">Callback invoked on successful playback.</param>
            /// <param name="onFailure">Callback invoked if playback fails.</param>
        [Obsolete("HAC files are deprecated. Export AHAP or vibration XML files from Hapticlabs Studio instead, and play them with PlayAHAP or PlayAndroidXML.")]
		public void PlayAndroid(string hacPath, CompletionCallback onCompletion = null, FailureCallback onFailure = null)
		{
			try
			{
                StartPlayback("play", hacPath, onCompletion);
			}
			catch (Exception e)
			{
				Debug.LogError($"[Hapticlabs.Player.Service] Android play error: {e.Message}");
                onFailure?.Invoke(e.Message);
			}
		}

            /// <summary>
            /// Plays a predefined Android haptic effect.
            /// </summary>
            /// <param name="effect">Android built-in effect enum value.</param>
        public void PlayPredefinedAndroidEffect(AndroidBuiltInEffect effect)
        {
            try
            {
                switch (effect)
                {
                    case AndroidBuiltInEffect.Click:
                        hapticlabsPlayer.Call("playBuiltIn", "Click");
                        break;
                    case AndroidBuiltInEffect.DoubleClick:
                        hapticlabsPlayer.Call("playBuiltIn", "Double Click");
                        break;
                    case AndroidBuiltInEffect.HeavyClick:
                        hapticlabsPlayer.Call("playBuiltIn", "Heavy Click");
                        break;
                    case AndroidBuiltInEffect.Tick:
                        hapticlabsPlayer.Call("playBuiltIn", "Tick");
                        break;
                    default:
                        Debug.LogError("Unknown Android built-in effect: " + effect);
                        break;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[Hapticlabs.Player.Service] Android play built-in effect error: {e.Message}");
            }
        }

            /// <summary>
            /// Preloads a .hac file, or a directory of .hla and .ogg files, for Android for lower latency playback.
            /// </summary>
            /// <param name="hacPath">Path to the .hac file. For files in Unity's Assets/StreamingAssets, use the relative path, e.g. for "Assets/StreamingAssets/AndroidSamples/Button.hac", use "AndroidSamples/Button.hac"</param>
        [Obsolete("HAC files and directories are deprecated. Preload AHAP and vibration XML files with PreloadAHAP and PreloadAndroidXML.")]
        public void PreloadAndroid(string hacPath)
        {
            try
            {
                hapticlabsPlayer.Call("preload", hacPath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Hapticlabs.Player.Service] Android preload error: {e.Message}");
            }
        }

            /// <summary>
            /// Plays a .hla file on Android.
            /// </summary>
            /// <param name="hlaPath">Path to the .hla file. For files in Unity's Assets/StreamingAssets, use the relative path, e.g. for "Assets/StreamingAssets/AndroidSamples/Button.hla", use "AndroidSamples/Button.hla"</param>
            /// <param name="onCompletion">Callback invoked on successful playback.</param>
            /// <param name="onFailure">Callback invoked if playback fails.</param>
        [Obsolete("HLA files are deprecated. Export AHAP or vibration XML files from Hapticlabs Studio instead, and play them with PlayAHAP or PlayAndroidXML.")]
        public void PlayHLA(string hlaPath, CompletionCallback onCompletion = null, FailureCallback onFailure = null)
        {
            try
            {
                hapticlabsPlayer.Call("playHLA", hlaPath, new PlayCallback(() => OnUnityThread(() => onCompletion?.Invoke())));
            }
            catch (Exception e)
            {
                Debug.LogError($"[Hapticlabs.Player.Service] Android playHLA error: {e.Message}");
                onFailure?.Invoke(e.Message);
            }
        }

            /// <summary>
            /// Plays a .hac file on Android.
            /// </summary>
            /// <param name="hacPath">Path to the .hac file. For files in Unity's Assets/StreamingAssets, use the relative path, e.g. for "Assets/StreamingAssets/AndroidSamples/Button.hac", use "AndroidSamples/Button.hac"</param>
            /// <param name="onCompletion">Callback invoked on successful playback.</param>
            /// <param name="onFailure">Callback invoked if playback fails.</param>
        [Obsolete("HAC files are deprecated. Export AHAP or vibration XML files from Hapticlabs Studio instead, and play them with PlayAHAP or PlayAndroidXML.")]
        public void PlayHAC(string hacPath, CompletionCallback onCompletion = null, FailureCallback onFailure = null)
        {
            try
            {
                StartPlayback("playHAC", hacPath, onCompletion);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Hapticlabs.Player.Service] Android playHAC error: {e.Message}");
                onFailure?.Invoke(e.Message);
            }
        }

            /// <summary>
            /// Plays an .ogg file on Android.
            /// </summary>
            /// <param name="oggPath">Path to the .ogg file. For files in Unity's Assets/StreamingAssets, use the relative path, e.g. for "Assets/StreamingAssets/AndroidSamples/Button.ogg", use "AndroidSamples/Button.ogg"</param>
            /// <param name="onCompletion">Callback invoked on successful playback.</param>
            /// <param name="onFailure">Callback invoked if playback fails.</param>
        public void PlayOGG(string oggPath, CompletionCallback onCompletion = null, FailureCallback onFailure = null)
        {
            try
            {
                hapticlabsPlayer.Call("playOGG", oggPath, new PlayCallback(() => OnUnityThread(() => onCompletion?.Invoke())));
            }
            catch (Exception e)
            {
                Debug.LogError($"[Hapticlabs.Player.Service] Android playOGG error: {e.Message}");
                onFailure?.Invoke(e.Message);
            }
        }

            /// <summary>
            /// Preloads an .ogg file for Android for lower latency playback.
            /// </summary>
            /// <param name="oggPath">Path to the .ogg file. For files in Unity's Assets/StreamingAssets, use the relative path, e.g. for "Assets/StreamingAssets/AndroidSamples/Button.ogg", use "AndroidSamples/Button.ogg"</param>
        public void PreloadOGG(string oggPath)
        {
            try
            {
                hapticlabsPlayer.Call("preloadOGG", oggPath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Hapticlabs.Player.Service] Android preloadOGG error: {e.Message}");
            }
        }

            /// <summary>
            /// Unloads a specific .hac file or directory from memory.
            /// </summary>
            /// <param name="directoryOrHacPath">Path to the .hac file. For files in Unity's Assets/StreamingAssets, use the relative path, e.g. for "Assets/StreamingAssets/AndroidSamples/Button.hac", use "AndroidSamples/Button.hac"</param>
        [Obsolete("HAC files and directories are deprecated. Unload AHAP and vibration XML files with UnloadAHAP and UnloadAndroidXML.")]
        public void Unload(string directoryOrHacPath)
        {
            try
            {
                hapticlabsPlayer.Call("unload", directoryOrHacPath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Hapticlabs.Player.Service] Android unload error: {e.Message}");
            }
        }

            /// <summary>
            /// Unloads a specific .ogg file from memory.
            /// </summary>
            /// <param name="oggPath">Path to the .ogg file. For files in Unity's Assets/StreamingAssets, use the relative path, e.g. for "Assets/StreamingAssets/AndroidSamples/Button.ogg", use "AndroidSamples/Button.ogg"</param>
        public void UnloadOGG(string oggPath)
        {
            try
            {
                hapticlabsPlayer.Call("unloadOGG", oggPath);
            }
            catch (Exception e)
            {
                Debug.LogError($"[Hapticlabs.Player.Service] Android unloadOGG error: {e.Message}");
            }
        }

            /// <summary>
            /// Unloads all preloaded .hac files, directories and .ogg files from memory. AHAP and vibration XML
            /// files stay loaded, see <see cref="UnloadAllHaptics"/>.
            /// </summary>
        public void UnloadAll()
        {
            try
            {
                hapticlabsPlayer.Call("unloadAll");
            }
            catch (Exception e)
            {
                Debug.LogError($"[Hapticlabs.Player.Service] Android unloadAll error: {e.Message}");
            }
        }

        private AndroidHapticCapabilities androidCapabilities;

        /// <summary>
        /// Gets the haptic capabilities of the device, which don't change while the app runs.
        /// </summary>
        public AndroidHapticCapabilities GetAndroidCapabilities()
        {
            if (androidCapabilities != null)
            {
                return androidCapabilities;
            }
            using (var capabilities = hapticlabsPlayer.Call<AndroidJavaObject>("getHapticsCapabilities"))
            using (var vendorHapticsVersion = capabilities.Call<AndroidJavaObject>("getVendorHapticsVersion"))
            {
                var read = new AndroidHapticCapabilities
                {
                    HapticSupportLevel = capabilities.Call<int>("getHapticSupportLevel"),
                    AreOnOffHapticsSupported = capabilities.Call<bool>("getSupportsOnOff"),
                    AreAmplitudeControlHapticsSupported = capabilities.Call<bool>("getSupportsAmplitudeControl"),
                    AreAudioCoupledHapticsSupported = capabilities.Call<bool>("getSupportsAudioCoupled"),
                    AreEnvelopeHapticsSupported = capabilities.Call<bool>("getSupportsEnvelopeEffects"),
                    AreVendorHapticsSupported = capabilities.Call<bool>("getSupportsVendorHaptics"),
                    // A java.lang.Integer, or null without a vendor haptics engine
                    VendorHapticsVersion = vendorHapticsVersion?.Call<int>("intValue"),
                    ResonanceFrequency = AndroidHapticCapabilities.Reported(capabilities.Call<float>("getResonantFrequency")),
                    QFactor = AndroidHapticCapabilities.Reported(capabilities.Call<float>("getQFactor")),
                };
                // Their types only exist from Android 16 (API level 36) on
                if (AndroidApiLevel() >= 36)
                {
                    ReadFrequencyResponse(capabilities, read);
                    ReadEnvelopeLimits(capabilities, read);
                }
                androidCapabilities = read;
                return read;
            }
        }

        private static int AndroidApiLevel()
        {
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
            {
                return version.GetStatic<int>("SDK_INT");
            }
        }

        /// <summary>Reads the vibrator's frequency profile into <paramref name="read"/>, if it has one.</summary>
        private static void ReadFrequencyResponse(AndroidJavaObject capabilities, AndroidHapticCapabilities read)
        {
            using (var profile = capabilities.Call<AndroidJavaObject>("getFrequencyResponse"))
            {
                if (profile == null)
                {
                    return;
                }
                read.MinFrequency = profile.Call<float>("getMinFrequencyHz");
                read.MaxFrequency = profile.Call<float>("getMaxFrequencyHz");
                read.MaxAcceleration = profile.Call<float>("getMaxOutputAccelerationGs");
                // A SparseArray<Float> of the acceleration by frequency
                using (var accelerations = profile.Call<AndroidJavaObject>("getFrequenciesOutputAcceleration"))
                {
                    var response = new Dictionary<int, float>();
                    var count = accelerations.Call<int>("size");
                    for (var i = 0; i < count; i++)
                    {
                        using (var acceleration = accelerations.Call<AndroidJavaObject>("valueAt", i))
                        {
                            response[accelerations.Call<int>("keyAt", i)] = acceleration.Call<float>("floatValue");
                        }
                    }
                    read.FrequencyResponse = response;
                }
            }
        }

        /// <summary>Reads the limits of envelope effects into <paramref name="read"/>, if the device plays them.</summary>
        private static void ReadEnvelopeLimits(AndroidJavaObject capabilities, AndroidHapticCapabilities read)
        {
            using (var envelopes = capabilities.Call<AndroidJavaObject>("getEnvelopeEffectInfo"))
            {
                if (envelopes == null)
                {
                    return;
                }
                read.EnvelopeControlPointMinDurationMillis = envelopes.Call<long>("getMinControlPointDurationMillis");
                read.EnvelopeControlPointMaxDurationMillis = envelopes.Call<long>("getMaxControlPointDurationMillis");
                read.EnvelopeMaxDurationMillis = envelopes.Call<long>("getMaxDurationMillis");
                read.EnvelopeMaxControlPointCount = envelopes.Call<int>("getMaxSize");
            }
        }
#endif

#if UNITY_IOS && !UNITY_EDITOR
    private delegate void _CallbackWithId(uint id);
    private delegate void _StartCallbackWithId(uint id, double hostTime, double mediaRate);
    private delegate void _MetadataCallbackWithId(uint id, [MarshalAs(UnmanagedType.I1)] bool found, string mediaPaths, double durationSeconds,
                                                  [MarshalAs(UnmanagedType.I1)] bool referencesAudio, [MarshalAs(UnmanagedType.I1)] bool referencesVideo);

    // The callbacks of the calls in progress, by the ids given to the bridge
    private static ConcurrentDictionary<uint, Action> iosCallbacks = new ConcurrentDictionary<uint, Action>();
    private static ConcurrentDictionary<uint, Action<PlaybackStart>> iosStartCallbacks = new ConcurrentDictionary<uint, Action<PlaybackStart>>();
    private static ConcurrentDictionary<uint, MetadataCallback> iosMetadataCallbacks = new ConcurrentDictionary<uint, MetadataCallback>();

    [DllImport("__Internal")]
    private static extern void _playPredefinedIOSVibration(string patternName);

    [DllImport("__Internal")]
    private static extern void _playIOSAHAP(string path, double seek, double amplitudeScale, double frequencyOffset, double durationScale,
                                            double audioVolume, uint id, _StartCallbackWithId onStart, _CallbackWithId onCompletion);

    /// <summary>The clock of the engine's playback starts on iOS: the host time clock, in seconds</summary>
    [DllImport("__Internal")]
    private static extern double _iosHostTimeSeconds();

    [DllImport("__Internal")]
    private static extern void _abortIOSPlayback(uint id);

    [DllImport("__Internal")]
    private static extern void _preloadIOSAHAP(string path, uint id, _CallbackWithId onLoaded);

    [DllImport("__Internal")]
    private static extern void _unloadIOSAHAP(string path);

    [DllImport("__Internal")]
    private static extern void _unloadAllIOSAHAP();

    [DllImport("__Internal")]
    private static extern void _clearIOSHapticsCache();

    [DllImport("__Internal")]
    private static extern void _getIOSAHAPMetadata(string path, uint id, _MetadataCallbackWithId onMetadata);

    [DllImport("__Internal")]
    private static extern void _setIOSAHAPHapticsMuted(bool muted);

    [DllImport("__Internal")]
    private static extern bool _isIOSAHAPHapticsMuted();

    [DllImport("__Internal")]
    private static extern void _setIOSAHAPAudioMuted(bool muted);

    [DllImport("__Internal")]
    private static extern bool _isIOSAHAPAudioMuted();

    [MonoPInvokeCallback(typeof(_CallbackWithId))]
    private static void OnIOSCallback(uint id) {
        if (iosCallbacks.TryRemove(id, out var callback)) {
            callback();
        }
    }

    [MonoPInvokeCallback(typeof(_StartCallbackWithId))]
    private static void OnIOSStart(uint id, double hostTime, double mediaRate) {
        if (iosStartCallbacks.TryRemove(id, out var callback)) {
            callback(new PlaybackStart(hostTime, mediaRate, _iosHostTimeSeconds));
        }
    }

    [MonoPInvokeCallback(typeof(_MetadataCallbackWithId))]
    private static void OnIOSMetadata(uint id, bool found, string mediaPaths, double durationSeconds, bool referencesAudio, bool referencesVideo) {
        if (iosMetadataCallbacks.TryRemove(id, out var callback)) {
            callback(found ? HapticMetadata.Of(mediaPaths, durationSeconds, referencesAudio, referencesVideo) : null);
        }
    }

    /// <summary>
    /// Plays an .ahap file with the player, through the bridge, telling <paramref name="onStart"/>, if any, when the
    /// playback starts.
    /// </summary>
    private HapticPlayback PlayWithEngine(string path, PlaybackOptions options, Action<PlaybackStart> onStart, CompletionCallback onCompletion)
    {
        uint id = (uint)NextPlaybackId();
        var playback = new HapticPlayback(() => _abortIOSPlayback(id));
        iosStartCallbacks[id] = start => OnUnityThread(() => onStart?.Invoke(start));
        iosCallbacks[id] = () => OnUnityThread(() =>
        {
            iosStartCallbacks.TryRemove(id, out _);
            playback.Complete();
            onCompletion?.Invoke();
        });
        _playIOSAHAP(path, options.Seek, options.AmplitudeScale, options.FrequencyOffset, options.DurationScale, options.AudioVolume, id,
                     OnIOSStart, OnIOSCallback);
        return playback;
    }

    private void PreloadWithEngine(string path, CompletionCallback onLoaded)
    {
        uint id = (uint)NextPlaybackId();
        iosCallbacks[id] = () => OnUnityThread(() => onLoaded?.Invoke());
        _preloadIOSAHAP(path, id, OnIOSCallback);
    }

    private void GetMetadataWithEngine(string path, MetadataCallback onMetadata)
    {
        uint id = (uint)NextPlaybackId();
        iosMetadataCallbacks[id] = metadata => OnUnityThread(() => onMetadata?.Invoke(metadata));
        _getIOSAHAPMetadata(path, id, OnIOSMetadata);
    }

        /// <summary>
        /// Mutes or unmutes haptic playback for .ahap files on iOS. Playbacks go on meanwhile, and the audio of
        /// their media plays on.
        /// </summary>
        /// <param name="muted">True to mute, false to unmute.</param>
    public void SetAHAPHapticsMuted(bool muted)
    {
        _setIOSAHAPHapticsMuted(muted);
    }

        /// <summary>
        /// Returns whether haptic playback is muted for .ahap files on iOS.
        /// </summary>
    public bool IsAHAPHapticsMuted()
    {
        return _isIOSAHAPHapticsMuted();
    }

        /// <summary>
        /// Mutes or unmutes audio playback for .ahap files on iOS. Playbacks go on meanwhile, and their haptics
        /// play on.
        /// </summary>
        /// <param name="muted">True to mute, false to unmute.</param>
    public void SetAHAPAudioMuted(bool muted)
    {
        _setIOSAHAPAudioMuted(muted);
    }

        /// <summary>
        /// Returns whether audio playback is muted for .ahap files on iOS.
        /// </summary>
    public bool IsAHAPAudioMuted()
    {
        return _isIOSAHAPAudioMuted();
    }

        /// <summary>
        /// Plays a built-in iOS haptic effect.
        /// </summary>
        /// <param name="effect">iOS built-in effect enum value.</param>
    public void PlayPredefinedIOSEffect(IOSBuiltInEffect effect)
    {
        switch (effect)
        {
            case IOSBuiltInEffect.Light:
                _playPredefinedIOSVibration("light");
                break;
            case IOSBuiltInEffect.Medium:
                _playPredefinedIOSVibration("medium");
                break;
            case IOSBuiltInEffect.Heavy:
                _playPredefinedIOSVibration("heavy");
                break;
            case IOSBuiltInEffect.Rigid:
                _playPredefinedIOSVibration("rigid");
                break;
            case IOSBuiltInEffect.Soft:
                _playPredefinedIOSVibration("soft");
                break;
            case IOSBuiltInEffect.Error:
                _playPredefinedIOSVibration("error");
                break;
            case IOSBuiltInEffect.Warning:
                _playPredefinedIOSVibration("warning");
                break;
            case IOSBuiltInEffect.Success:
                _playPredefinedIOSVibration("success");
                break;
            case IOSBuiltInEffect.Selection:
                _playPredefinedIOSVibration("selection");
                break;
            default:
                Debug.LogError("Unknown iOS built-in effect: " + effect);
                break;
    }}
#endif
    }
}
