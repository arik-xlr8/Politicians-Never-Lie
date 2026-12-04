using System;
using System.Text;

// Cosmetic input only. Never an ownership, AI, voting or authorization identifier.
public static class RallyDisplayName
{
    public const int MinLength = 2, MaxLength = 20;
    public static bool TryNormalize(string input, out string name, out string error)
    {
        name = null; error = "2–20 harf/rakam kullan. Boşluk, kesme işareti, tire, nokta ve alt çizgi kullanılabilir.";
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
    // Cosmetic text only; authorization continues using the immutable PlayerRef.
    public static string Label(string name, int seat) => string.IsNullOrEmpty(name) ? "İsim bekleniyor" : name;
}
