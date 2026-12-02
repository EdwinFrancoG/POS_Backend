namespace POS_Backend.Logica.Interfaces;

public interface IDatabaseConnectionService
{
    Task VerifyConnectionAsync(CancellationToken ct = default);
}
