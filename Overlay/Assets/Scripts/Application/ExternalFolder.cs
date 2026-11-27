using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Locations of the folders outside the Unity project, shared with the web app.
///   Content : game content (maps, factions, heroes). Overridden by `-contentPath {PATH}`.
///   Shared  : assets both projects use (e.g. Images/NotFound.png). Overridden by `-sharedPath {PATH}`.
/// A relative path is resolved from the application directory.
/// Default: the folder of the same name next to the executable. In the editor, the repository's folder.
/// </summary>
public static class ExternalFolder
{
    private static string content;
    private static string shared;

    public static string Content => content ??= Resolve("-contentPath", "Content");
    public static string Shared => shared ??= Resolve("-sharedPath", "Shared");

    /// <summary>
    /// Resolves the folder from its command line argument, or its default location.
    /// </summary>
    private static string Resolve(string argumentName, string folderName)
    {
        // Build: {exe dir}/{name}_Data -> {exe dir}. Editor: Overlay/Assets -> Overlay.
        var appDirectory = Path.GetDirectoryName(Application.dataPath);

        var args = Environment.GetCommandLineArgs();
        var argumentIndex = Array.FindIndex(args, arg => string.Equals(arg, argumentName, StringComparison.OrdinalIgnoreCase));
        if ((argumentIndex >= 0) && (argumentIndex + 1 < args.Length))
            return Path.GetFullPath(Path.Combine(appDirectory, args[argumentIndex + 1]));

#if UNITY_EDITOR
        return Path.GetFullPath(Path.Combine(appDirectory, "..", folderName));
#else
        return Path.Combine(appDirectory, folderName);
#endif
    }
}
