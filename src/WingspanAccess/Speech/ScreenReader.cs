using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using BepInEx.Logging;

namespace WingspanAccess.Speech;

/// <summary>
/// Speech and braille output through Prism. Every message is also written to the BepInEx log,
/// so the mod can be debugged without a screen reader.
/// </summary>
internal static class ScreenReader
{
    private static ManualLogSource _log;
    private static IntPtr _context;
    private static IntPtr _backend;
    private static readonly OutputState SpeechOutput = new("speech");
    private static readonly OutputState BrailleOutput = new("braille");

    /// <summary>Whether the backend may take braille; the first message shows it.</summary>
    private static bool _hasBraille = true;

    public static string BackendName { get; private set; } = "none";

    public static void Initialize(ManualLogSource log)
    {
        _log = log;
        try
        {
            NativeLibrary.SetDllImportResolver(typeof(ScreenReader).Assembly, ResolvePrism);
            _context = PrismNative.prism_init(IntPtr.Zero);
            if (_context == IntPtr.Zero)
            {
                log.LogError("prism_init failed");
                return;
            }

            _backend = PrismNative.prism_registry_create_best(_context);
            if (_backend == IntPtr.Zero)
            {
                log.LogError("Prism found no usable speech backend");
                return;
            }

            BackendName = Marshal.PtrToStringUTF8(PrismNative.prism_backend_name(_backend)) ?? "unknown";
        }
        catch (Exception e)
        {
            log.LogError($"Prism could not be initialized: {e}");
        }
    }

    private static int _lastSpeechFrame = -1;

    /// <summary>
    /// Speaks and brailles a message. Messages spoken within the same frame are queued instead of
    /// interrupting each other, so "screen name" and "selected element" are both heard.
    /// </summary>
    public static void Say(string text, bool interrupt = true, bool history = true)
    {
        if (string.IsNullOrWhiteSpace(text))
            return;
        if (history)
            MessageHistory.Add(text);

        int frame = UnityEngine.Time.frameCount;
        if (frame == _lastSpeechFrame)
            interrupt = false;
        _lastSpeechFrame = frame;

        _log?.LogInfo($"[Speech{(interrupt ? "" : "+")}] {text}");
        if (_backend == IntPtr.Zero)
            return;

        // Speech and braille on their own, not with prism_backend_output: that one stops at the first
        // error and does not tell which of the two failed.
        byte[] utf8Text = Encoding.UTF8.GetBytes(text + "\0");
        SpeechOutput.Report(PrismNative.prism_backend_speak(_backend, utf8Text, interrupt));
        if (!_hasBraille)
            return;
        int error = PrismNative.prism_backend_braille(_backend, utf8Text);
        if (error == PrismNative.NotImplemented)
            _hasBraille = false;
        else
            BrailleOutput.Report(error);
    }

    /// <summary>
    /// The state of speech or braille output. The log says when it starts to fail (once per error) and
    /// when it works again, not every message that failed.
    /// </summary>
    private sealed class OutputState
    {
        private readonly string _name;
        private readonly HashSet<int> _logged = new();
        private int _failures;

        public OutputState(string name) => _name = name;

        public void Report(int error)
        {
            if (error == 0)
            {
                if (_failures > 0)
                    _log?.LogInfo($"Prism {_name} output works again after {_failures} failed messages");
                _failures = 0;
                _logged.Clear();
                return;
            }

            _failures++;
            if (_logged.Add(error))
                _log?.LogWarning($"Prism {_name} output failed: {ErrorString(error)} ({error}); not logged again until it works");
        }
    }

    /// <summary>Speaks something that is not kept in the message history (focus, information asked for).</summary>
    public static void SayTransient(string text, bool interrupt = true) => Say(text, interrupt, history: false);

    public static void Stop()
    {
        if (_backend != IntPtr.Zero)
            PrismNative.prism_backend_stop(_backend);
    }

    private static string ErrorString(int error) =>
        Marshal.PtrToStringUTF8(PrismNative.prism_error_string(error)) ?? error.ToString();

    private static IntPtr ResolvePrism(string libraryName, Assembly assembly, DllImportSearchPath? searchPath)
    {
        if (libraryName != PrismNative.Library)
            return IntPtr.Zero;

        string path = Path.Combine(Path.GetDirectoryName(assembly.Location) ?? ".", "prism.dll");
        return NativeLibrary.TryLoad(path, out IntPtr handle) ? handle : IntPtr.Zero;
    }
}
