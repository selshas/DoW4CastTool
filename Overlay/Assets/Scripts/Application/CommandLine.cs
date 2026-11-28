using System;

/// <summary>
/// The overlay's command line arguments, as `-name value` pairs (e.g. `-contentPath ../Content`, `-serverPort 5170`).
/// </summary>
public static class CommandLine
{
    /// <summary>
    /// Returns whether the argument is given with a value, and its value (the next argument). The name ignores case.
    /// </summary>
    public static bool TryGetArg(string name, out string value)
    {
        var args = Environment.GetCommandLineArgs();
        var nameIndex = Array.FindIndex(args, arg => string.Equals(arg, name, StringComparison.OrdinalIgnoreCase));
        var hasValue = (nameIndex >= 0) && (nameIndex + 1 < args.Length);

        value = (hasValue)
            ? args[nameIndex + 1]
            : string.Empty;

        return hasValue;
    }
}
