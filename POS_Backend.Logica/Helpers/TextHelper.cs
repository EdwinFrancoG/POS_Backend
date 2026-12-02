namespace POS_Backend.Logica.Helpers;

public static class TextHelper
{
    public static string? CleanText(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}