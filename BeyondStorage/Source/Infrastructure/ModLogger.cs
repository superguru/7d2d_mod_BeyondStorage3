using System;
using BeyondStorage.Configuration;
using BeyondStorage.Diagnostics;

namespace BeyondStorage.Infrastructure;

public static class ModLogger
{
    private static string s_prefix = "";
    private static string Prefix
    {
        get
        {
            if (string.IsNullOrEmpty(s_prefix))
            {
                try
                {
                    s_prefix = $"{ModInfo.ModName}(v{ModInfo.Version})";
                }
                catch (Exception)
                {
                    // Fallback to just ModName if version retrieval fails
                    s_prefix = ModInfo.ModName;
                }
            }
            return s_prefix;
        }
    }

    public static void Info(string text)
    {
        Log.Out($"{Prefix}(Info) {text}");
    }

    public static void Error(string error, Exception e = null)
    {
        // Do NOT call this if you don't absolutely have to.
        // It will cause Red log message in the game console, which will also open because of that.
        // This disrupts players, server admins, and everyone else. Don't do it.
#if DEBUG
        error = StackTraceProvider.AppendStackTrace(error, e);
#endif
        if (LogErrorOverloadAvailable)
        {
            WriteError($"{Prefix}(Error) {error}");
        }
        else
        {
            // 7 Days To Die 3.5.0 b10 removed Log.Error(string). Writing it as a warning keeps
            // the message alive instead of losing it to a MissingMethodException.
            Log.Warning($"{Prefix}(Error) {error}");
        }
    }

    /// <summary>
    /// Calls <c>Log.Error(string)</c> - and nothing else.
    /// <para>
    /// The call lives in its own method on purpose. The runtime resolves a called method when the
    /// calling method is compiled, not when the call is actually reached, so a build without
    /// <c>Log.Error(string)</c> would throw <c>MissingMethodException</c> as soon as
    /// <see cref="Error"/> is called - even when the guard above keeps the call unreachable.
    /// Keeping it separate means the method is only ever compiled on a build that has the
    /// overload.
    /// </para>
    /// </summary>
    private static void WriteError(string message)
    {
        Log.Error(message);
    }

    /// <summary>
    /// Call to put debug information into the log that you might want users to send you when they report issues.
    /// </summary>
    public static void DebugLog(string text, Exception e = null)
    {
        if (ModConfig.IsDebug())
        {
#if DEBUG
            if (e != null)
            {
                text = StackTraceProvider.AppendStackTrace(text, e);
            }
#endif
            Log.Out($"{Prefix}(Debug) {text}");
        }
    }

    public static void Warning(string text)
    {
        Log.Warning($"{Prefix}(Warn) {text}");
    }

    /// <summary>
    /// True when the running game still offers <c>Log.Error(string)</c>
    /// (3.4.x, and 3.5.0 from build b16 onwards).
    /// </summary>
    public static bool LogErrorOverloadAvailable { get; } = DetectLogErrorOverload();

    private static bool DetectLogErrorOverload()
    {
        try
        {
            return typeof(Log).GetMethod(
                "Error",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static,
                null,
                new[] { typeof(string) },
                null) != null;
        }
        catch (Exception)
        {
            // If the API cannot be inspected, assume the stock overload is there.
            return true;
        }
    }
}