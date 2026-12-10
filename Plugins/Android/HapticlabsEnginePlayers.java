package io.hapticlabs.unityplayer;

import android.content.Context;
import android.os.Handler;
import android.os.Looper;
import android.text.TextUtils;
import android.util.Log;

import java.util.HashMap;
import java.util.Map;

import io.hapticlabs.ahapplayer.AhapPlayer;
import io.hapticlabs.engine.HapticMetadata;
import io.hapticlabs.engine.HapticPlayer;
import io.hapticlabs.xmlplayer.XmlPlayer;
import kotlin.Unit;
import kotlin.jvm.functions.Function0;
import kotlin.time.Duration;
import kotlin.time.DurationUnit;

/**
 * What {@code HapticlabsService} calls through JNI for the haptics engine's players, {@code AhapPlayer}
 * and {@code XmlPlayer}: static methods of primitives, called from Unity's thread, that run on the main
 * thread, which the players are called from, and call back from it.
 */
public final class HapticlabsEnginePlayers {
    /** When a playback started, as {@link #play} reports it */
    public interface StartCallback {
        /**
         * @param uptimeMillis The {@code SystemClock.uptimeMillis()} at which the start of the playback
         *                     played, or would have had it not been sought past
         * @param mediaSpeed   How fast the media plays
         */
        void onStart(long uptimeMillis, double mediaSpeed);
    }

    /** What a file plays, as {@link #getMetadata} reports it */
    public interface MetadataCallback {
        /**
         * @param mediaPaths      The media the file links to, one per line, or an empty string
         * @param durationSeconds How long the file plays, or -1 if its haptics repeat forever
         */
        void onMetadata(String mediaPaths, double durationSeconds, boolean referencesAudio, boolean referencesVideo);

        /** Called if the file can't be read */
        void onNone();
    }

    private static final String TAG = "HapticlabsEnginePlayers";
    private static final Handler mainThread = new Handler(Looper.getMainLooper());
    private static final Function0<Unit> nothing = () -> Unit.INSTANCE;

    /** What aborts the playbacks in progress, by the ids the C# side gave them. Used on the main thread only. */
    private static final Map<Integer, Function0<Unit>> playbacks = new HashMap<>();

    private HapticlabsEnginePlayers() {
    }

    /**
     * Plays a file with the engine's player of {@code format}, tells {@code onStart} when the playback
     * starts, and runs {@code onCompletion} once it completes or is aborted with {@link #abortPlayback}. A
     * file that can't be played completes at once.
     *
     * @param format             {@code ahap} or {@code xml}
     * @param hapticSupportLevel 0 to 4, or -1 for the device's
     */
    public static void play(
            Context context,
            String format,
            String path,
            int hapticSupportLevel,
            long seekMillis,
            double amplitudeScale,
            double frequencyOffset,
            double durationScale,
            boolean accuratePulses,
            double audioVolume,
            int playbackId,
            StartCallback onStart,
            Runnable onCompletion
    ) {
        mainThread.post(() -> {
            // Registered before playing, so that a playback that completes at once unregisters itself
            playbacks.put(playbackId, nothing);
            Function0<Unit> abort;
            try {
                abort = playerOf(context, format).play(
                        path,
                        levelOrNull(hapticSupportLevel),
                        seekMillis,
                        amplitudeScale,
                        frequencyOffset,
                        durationScale,
                        accuratePulses,
                        audioVolume,
                        start -> {
                            onStart.onStart(start.getUptimeMillis(), start.getMediaSpeed());
                            return Unit.INSTANCE;
                        },
                        () -> {
                            playbacks.remove(playbackId);
                            onCompletion.run();
                            return Unit.INSTANCE;
                        }
                );
            } catch (IllegalArgumentException e) {
                Log.e(TAG, "Playing " + path + " failed: " + e.getMessage());
                playbacks.remove(playbackId);
                onCompletion.run();
                return;
            }
            if (playbacks.containsKey(playbackId)) {
                playbacks.put(playbackId, abort);
            }
        });
    }

    public static void abortPlayback(int playbackId) {
        mainThread.post(() -> {
            Function0<Unit> abort = playbacks.get(playbackId);
            if (abort != null) {
                abort.invoke();
            }
        });
    }

    /** Preloads a file, and runs {@code onLoaded} once it's loaded. */
    public static void preload(Context context, String format, String path, int hapticSupportLevel, Runnable onLoaded) {
        onMainThread("Preloading " + path, () ->
                playerOf(context, format).preload(path, levelOrNull(hapticSupportLevel), () -> {
                    onLoaded.run();
                    return Unit.INSTANCE;
                })
        );
    }

    public static void unload(Context context, String format, String path, int hapticSupportLevel) {
        onMainThread("Unloading " + path, () ->
                playerOf(context, format).unload(path, levelOrNull(hapticSupportLevel))
        );
    }

    public static void unloadAll(Context context, String format) {
        onMainThread("Unloading the " + format + " files", () -> playerOf(context, format).unloadAll());
    }

    public static void clearCache(Context context) {
        // The engine's players share the cache
        onMainThread("Clearing the cache", () -> AhapPlayer.getInstance(context).clearCache());
    }

    public static void getMetadata(Context context, String format, String path, MetadataCallback callback) {
        onMainThread("Reading " + path, () ->
                playerOf(context, format).getMetadata(path, metadata -> {
                    if (metadata == null) {
                        callback.onNone();
                    } else {
                        callback.onMetadata(
                                TextUtils.join("\n", metadata.getMediaPaths()),
                                durationSeconds(metadata),
                                metadata.getReferencesAudio(),
                                metadata.getReferencesVideo()
                        );
                    }
                    return Unit.INSTANCE;
                })
        );
    }

    /**
     * How long the file plays in seconds, or -1 if its haptics repeat forever. The duration is a
     * {@code kotlin.time.Duration}, an inline class, whose getter and operations Kotlin compiles under
     * names mangled with a hash of their signature, which Java source can't spell, hence the reflection.
     */
    private static double durationSeconds(HapticMetadata metadata) {
        try {
            long duration = (Long) HapticMetadata.class.getMethod("getDuration-UwyO8pc").invoke(metadata);
            if ((Boolean) Duration.class.getMethod("isInfinite-impl", long.class).invoke(null, duration)) {
                return -1;
            }
            return (Double) Duration.class.getMethod("toDouble-impl", long.class, DurationUnit.class)
                    .invoke(null, duration, DurationUnit.SECONDS);
        } catch (ReflectiveOperationException e) {
            throw new IllegalStateException("Can't read the duration of the metadata", e);
        }
    }

    /** @throws IllegalArgumentException for a format other than {@code ahap} and {@code xml} */
    private static HapticPlayer playerOf(Context context, String format) {
        switch (format) {
            case "ahap":
                return AhapPlayer.getInstance(context);
            case "xml":
                return XmlPlayer.getInstance(context);
            default:
                throw new IllegalArgumentException("Unknown format: " + format);
        }
    }

    private static Integer levelOrNull(int hapticSupportLevel) {
        return hapticSupportLevel < 0 ? null : hapticSupportLevel;
    }

    /** Runs {@code action} on the main thread, logging what the players reject as {@code what} failing */
    private static void onMainThread(String what, Runnable action) {
        mainThread.post(() -> {
            try {
                action.run();
            } catch (IllegalArgumentException e) {
                Log.e(TAG, what + " failed: " + e.getMessage());
            }
        });
    }
}
