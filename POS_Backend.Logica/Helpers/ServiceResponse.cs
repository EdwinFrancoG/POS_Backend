namespace POS_Backend.Logica.Helpers;

public static class ServiceResponse
{
    public const string Ok = "OK";

    public static bool IsOk(string response) => response == Ok;

    public static string FromErrors(IReadOnlyCollection<string> errors) =>
        errors.Count == 0 ? Ok : string.Join(" ", errors);
}