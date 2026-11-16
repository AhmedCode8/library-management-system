using System.Globalization;
using LibraryManagementSystem.Business.Common;
using LibraryManagementSystem.DTOs;

namespace LibraryManagementSystem.UI.Menus
{
    /// <summary>
    /// Provides reusable console input parsing and formatted output utilities.
    /// </summary>
    internal static class ConsoleHelper
    {
        public static void ClearScreen()
        {
            try
            {
                if (!System.Console.IsOutputRedirected)
                {
                    System.Console.Clear();
                }
            }
            catch (IOException)
            {
                // Ignore if console handle does not support clearing.
            }
        }

        public static void PrintHeader(string title)
        {
            System.Console.ForegroundColor = ConsoleColor.Cyan;
            System.Console.WriteLine("======================================================================");
            System.Console.WriteLine($"  {title}");
            System.Console.WriteLine("======================================================================");
            System.Console.ResetColor();
            System.Console.WriteLine();
        }

        public static string ReadRequiredString(string prompt)
        {
            System.Console.Write($"{prompt}: ");
            return System.Console.ReadLine() ?? string.Empty;
        }

        public static string? ReadOptionalString(string prompt)
        {
            System.Console.Write($"{prompt} (optional, press Enter to skip): ");
            string? input = System.Console.ReadLine();
            return string.IsNullOrWhiteSpace(input) ? null : input;
        }

        public static int ReadInt(string prompt)
        {
            while (true)
            {
                System.Console.Write($"{prompt}: ");
                string? input = System.Console.ReadLine();
                if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
                {
                    return value;
                }

                PrintWarning("Invalid integer value. Please try again.");
            }
        }

        public static int? ReadOptionalInt(string prompt)
        {
            while (true)
            {
                System.Console.Write($"{prompt} (optional, press Enter to skip): ");
                string? input = System.Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input))
                {
                    return null;
                }

                if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int value))
                {
                    return value;
                }

                PrintWarning("Invalid integer value. Please enter a valid number or press Enter to skip.");
            }
        }

        public static decimal ReadDecimal(string prompt)
        {
            while (true)
            {
                System.Console.Write($"{prompt}: ");
                string? input = System.Console.ReadLine();
                if (decimal.TryParse(input, NumberStyles.Number, CultureInfo.InvariantCulture, out decimal value))
                {
                    return value;
                }

                PrintWarning("Invalid decimal amount. Please try again (e.g., 2.50).");
            }
        }

        public static DateTime ReadDate(string prompt)
        {
            while (true)
            {
                System.Console.Write($"{prompt} (yyyy-MM-dd): ");
                string? input = System.Console.ReadLine();
                if (DateTime.TryParseExact(
                        input?.Trim(),
                        "yyyy-MM-dd",
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.None,
                        out DateTime date))
                {
                    return date;
                }

                PrintWarning("Invalid date format. Please use yyyy-MM-dd (e.g., 2027-12-31).");
            }
        }

        public static MemberGender? ReadOptionalGender(string prompt)
        {
            while (true)
            {
                System.Console.Write($"{prompt} [M = Male, F = Female, Enter = Skip]: ");
                string? input = System.Console.ReadLine()?.Trim();

                if (string.IsNullOrEmpty(input))
                {
                    return null;
                }

                if (input.Equals("M", StringComparison.OrdinalIgnoreCase) ||
                    input.Equals("Male", StringComparison.OrdinalIgnoreCase))
                {
                    return MemberGender.Male;
                }

                if (input.Equals("F", StringComparison.OrdinalIgnoreCase) ||
                    input.Equals("Female", StringComparison.OrdinalIgnoreCase))
                {
                    return MemberGender.Female;
                }

                PrintWarning("Invalid selection. Enter 'M', 'F', or press Enter to skip.");
            }
        }

        public static void PrintResult(Result result, string successMessage)
        {
            System.Console.WriteLine();
            if (result.IsSuccess)
            {
                System.Console.ForegroundColor = ConsoleColor.Green;
                System.Console.WriteLine($"[SUCCESS] {successMessage}");
            }
            else
            {
                System.Console.ForegroundColor = ConsoleColor.Red;
                System.Console.WriteLine($"[FAILURE] Code: {result.ErrorCode} | Message: {result.ErrorMessage}");
            }
            System.Console.ResetColor();
        }

        public static void PrintWarning(string message)
        {
            System.Console.ForegroundColor = ConsoleColor.Yellow;
            System.Console.WriteLine(message);
            System.Console.ResetColor();
        }

        public static void PrintException(Exception ex)
        {
            System.Console.WriteLine();
            System.Console.ForegroundColor = ConsoleColor.Red;
            System.Console.WriteLine($"[ERROR] {ex.GetType().Name}: {ex.Message}");
            System.Console.ResetColor();
        }

        public static void Pause()
        {
            System.Console.WriteLine();
            System.Console.ForegroundColor = ConsoleColor.DarkGray;
            System.Console.Write("Press any key to return to the main menu...");
            System.Console.ResetColor();

            if (!System.Console.IsInputRedirected)
            {
                System.Console.ReadKey(intercept: true);
            }
            else
            {
                System.Console.ReadLine();
            }
        }
    }
}
