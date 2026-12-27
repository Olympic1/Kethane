namespace Kethane.Utilities;

/// <summary>
/// Writes to KSP.log and Player.log, with [Kethane] in front.
/// </summary>
internal static class Log
{
    private const string Prefix = "[Kethane] ";

    /// <summary>
    /// Always logged: keep it to rare, useful lines.
    /// </summary>
    internal static void Info(string message)
    {
        UnityEngine.Debug.Log(Prefix + message);
    }

    /// <summary>
    /// Something is wrong, but the mod goes on without it.
    /// </summary>
    internal static void Warning(string message)
    {
        UnityEngine.Debug.LogWarning(Prefix + message);
    }

    /// <summary>
    /// Something that should work does not.
    /// </summary>
    internal static void Error(string message)
    {
        UnityEngine.Debug.LogError(Prefix + message);
    }
}
