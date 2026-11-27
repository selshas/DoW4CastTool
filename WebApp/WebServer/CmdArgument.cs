namespace DoW4CastTool.WebServer;

/// <summary>
/// Describes a command line argument the app accepts.
/// If <see cref="DefaultValue"/> is null, the argument is a flag which takes no value.
/// Otherwise, it takes a value (`{Name} {VALUE}`), and is treated as given with <see cref="DefaultValue"/> when absent.
/// </summary>
public sealed class CmdArgument
{
    public readonly string Name;
    public readonly string? DefaultValue;

    /// <summary>
    /// Creates an argument description. Omit <paramref name="defaultValue"/> to describe a flag.
    /// </summary>
    public CmdArgument(string name, string? defaultValue = null)
    {
        Name = name;
        DefaultValue = defaultValue;

        return;
    }
}
