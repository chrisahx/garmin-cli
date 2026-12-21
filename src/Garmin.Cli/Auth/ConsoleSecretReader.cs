using System.Text;

namespace Garmin.Cli.Auth;

/// <summary>
/// Production hidden-prompt reader for interactive login: prompt and masked echo go to stderr so
/// stdout carries only the output contract (D013). Tests inject their own prompt seam instead.
/// Only called when interactive mode is active (input and output not redirected).
/// </summary>
internal static class ConsoleSecretReader
{
    /// <summary>Reads one hidden line from the console, echoing <c>*</c> per character.</summary>
    /// <param name="prompt">The prompt written to stderr before reading.</param>
    /// <returns>The entered line (may be empty; the caller validates).</returns>
    internal static string Read(string prompt)
    {
        Console.Error.Write(prompt);
        StringBuilder entry = new();
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                break;
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (entry.Length > 0)
                {
                    entry.Length--;
                    Console.Error.Write("\b \b");
                }

                continue;
            }

            if (!char.IsControl(key.KeyChar))
            {
                entry.Append(key.KeyChar);
                Console.Error.Write('*');
            }
        }

        Console.Error.WriteLine();
        return entry.ToString();
    }
}
