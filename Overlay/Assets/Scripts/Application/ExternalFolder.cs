using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Locations of the folders outside the Unity project, shared with the web app.
///   Content : game content (maps, factions, heroes). Overridden by `-contentPath {PATH}`.
///   Shared  : assets both projects use (e.g. Images/NotFound.png). Overridden by `-sharedPath {PATH}`.
/// A relative path is resolved from the application directory.
/// Default, release: the folder of the same name next to the executable, where every published executable shares it. No search.
/// Default, editor: the nearest folder of the name upward from the project (Overlay/ → the repository's), wherever the repository is.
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
        return FindUpward(appDirectory, folderName);
#else
        return Path.Combine(appDirectory, folderName);
#endif
    }

#if UNITY_EDITOR
    /// <summary>
    /// Development only: the nearest folder of the name in the directory or its ancestors.
    /// None found: the one in the directory, so a missing folder is reported where it was expected.
    /// </summary>
    private static string FindUpward(string directory, string folderName)
    {
        for (var candidate = new DirectoryInfo(directory); candidate != null; candidate = candidate.Parent)
        {
            var folder = Path.Combine(candidate.FullName, folderName);
            if (Directory.Exists(folder))
                return folder;
        }

        return Path.Combine(directory, folderName);
    }
#endif
}
