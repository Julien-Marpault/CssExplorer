using System;
using System.IO;

namespace CssExplorer.Diagnostics;

/// <summary>
/// Trace de diagnostic : %TEMP%\CssExplorer.log. Désactivée par défaut en
/// production ; activer avec la variable d'environnement CSSEXPLORER_DEBUG=1
/// (puis redémarrer VS). Ne casse jamais l'appelant.
/// </summary>
internal static class CssLog
{
    private static readonly string LogPath = Path.Combine(Path.GetTempPath(), "CssExplorer.log");

    private static readonly bool Enabled =
        Environment.GetEnvironmentVariable("CSSEXPLORER_DEBUG") == "1";

    public static void Write(string category, string message)
    {
        if (!Enabled)
            return;

        try
        {
            File.AppendAllText(LogPath, $"[{DateTime.Now:HH:mm:ss.fff}] [{category}] {message}\n");
        }
        catch
        {
        }
    }
}
