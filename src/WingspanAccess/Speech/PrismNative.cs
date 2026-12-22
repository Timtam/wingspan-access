using System;
using System.Runtime.InteropServices;

namespace WingspanAccess.Speech;

/// <summary>
/// Minimal P/Invoke surface of the Prism C API (include/prism.h, v1.0.0-rc1).
/// On Windows every function uses __cdecl. Strings are null-terminated UTF-8.
/// </summary>
internal static class PrismNative
{
    internal const string Library = "prism";

    /// <summary>PRISM_ERROR_NOT_IMPLEMENTED: the backend does not offer the function at all.</summary>
    internal const int NotImplemented = 3;

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr prism_init(IntPtr config);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void prism_shutdown(IntPtr context);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr prism_registry_create_best(IntPtr context);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr prism_backend_name(IntPtr backend);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int prism_backend_speak(IntPtr backend, byte[] utf8Text, [MarshalAs(UnmanagedType.U1)] bool interrupt);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int prism_backend_braille(IntPtr backend, byte[] utf8Text);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern int prism_backend_stop(IntPtr backend);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern void prism_backend_free(IntPtr backend);

    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)]
    internal static extern IntPtr prism_error_string(int error);
}
