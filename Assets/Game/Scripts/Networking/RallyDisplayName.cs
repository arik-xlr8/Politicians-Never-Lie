using System;
using System.Text;

// Cosmetic input only. Never an ownership, AI, voting or authorization identifier.
public static class RallyDisplayName
{
    public const int MinLength = 2, MaxLength = 20;
    public static bool TryNormalize(string input, out string name, out string error)
    {
        name = null; error = "Use 2–20 letters/numbers, spaces, apostrophes, hyphens, dots or underscores.";
        if (input == null || input.Length > 128) return false;
        string candidate;
        try { candidate = input.Trim().Normalize(NormalizationForm.FormC); }
        catch (ArgumentException) { return false; }
        if (candidate.Length < MinLength || candidate.Length > MaxLength) return false;
        bool hasLetterOrDigit = false;
        foreach (char c in candidate)
        {
            if (char.IsLetterOrDigit(c)) { hasLetterOrDigit = true; continue; }
            if (c != ' ' && c != '\'' && c != '-' && c != '.' && c != '_') return false;
        }
        if (!hasLetterOrDigit) return false;
        name = candidate; error = null; return true;
    }
    // Brackets cannot be entered by a player. The badge is the authoritative seat.
    public static string Label(string name, int seat) => (string.IsNullOrEmpty(name) ? "Name pending" : name) + " [" + seat + "]";
}
