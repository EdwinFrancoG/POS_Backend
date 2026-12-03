using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using POS_Backend.Datos;
using POS_Backend.Datos.Models;
using POS_Backend.Logica.Domain;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Helpers;
using POS_Backend.Logica.Interfaces;

namespace POS_Backend.Logica.Services;

public class UserService : IUserService
{
    private readonly AppDbContext _db;
    private readonly UserDomain _userDomain;
    private readonly ILogger<UserService> _logger;

    public UserService(AppDbContext db, UserDomain userDomain, ILogger<UserService> logger)
    {
        _db = db;
        _userDomain = userDomain;
        _logger = logger;
    }

    public async Task<List<UserDto>> GetAllAsync(bool? isActive = null, CancellationToken ct = default)
    {
        var query = UsersWithRoles().AsNoTracking();

        if (isActive is not null)
            query = query.Where(u => u.IsActive == isActive.Value);

        var users = await query
            .OrderBy(u => u.FullName)
            .ThenBy(u => u.Id)
            .ToListAsync(ct);

        return users.Select(ToDto).ToList();
    }

    public async Task<UserDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var user = await UsersWithRoles()
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id, ct);

        return user is null ? null : ToDto(user);
    }

    public async Task<string> CreateAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        try
        {
            var cleanUsername = (TextHelper.CleanText(request.Username) ?? string.Empty).ToLower();
            var cleanEmail = (TextHelper.CleanText(request.Email) ?? string.Empty).ToLower();

            var usernameExists = await _db.Users
                .AsNoTracking()
                .AnyAsync(u => u.Username.ToLower() == cleanUsername, ct);

            var emailExists = await _db.Users
                .AsNoTracking()
                .AnyAsync(u => u.Email.ToLower() == cleanEmail, ct);

            var existingRoleIds = await GetExistingRoleIdsAsync(request.RoleIds, ct);

            var validation = _userDomain.VerifyCreation(request, usernameExists, emailExists, existingRoleIds);
            if (!ServiceResponse.IsOk(validation))
                return validation;

            var user = _userDomain.BuildUser(request);

            _db.Users.Add(user);
            await _db.SaveChangesAsync(ct);

            return ServiceResponse.Ok;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al crear el usuario {Username}.", request.Username);
            return ex.Message;
        }
    }

    public async Task<string> UpdateAsync(int id, UpdateUserRequest request, CancellationToken ct = default)
    {
        try
        {
            var user = await _db.Users
                .Include(u => u.UserRoles)
                .FirstOrDefaultAsync(u => u.Id == id, ct);

            if (user is null)
                return $"No existe el usuario con id {id}.";

            var cleanEmail = (TextHelper.CleanText(request.Email) ?? string.Empty).ToLower();

            var emailExists = await _db.Users
                .AsNoTracking()
                .AnyAsync(u => u.Id != id && u.Email.ToLower() == cleanEmail, ct);

            var existingRoleIds = await GetExistingRoleIdsAsync(request.RoleIds, ct);

            var validation = _userDomain.VerifyUpdate(user, request, emailExists, existingRoleIds);
            if (!ServiceResponse.IsOk(validation))
                return validation;

            _userDomain.ApplyUpdate(user, request);
            await _db.SaveChangesAsync(ct);

            return ServiceResponse.Ok;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al actualizar el usuario {UserId}.", id);
            return ex.Message;
        }
    }

    public async Task<string> ChangePasswordAsync(
        int id, ChangeUserPasswordRequest request, CancellationToken ct = default)
    {
        try
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
            if (user is null)
                return $"No existe el usuario con id {id}.";

            var validation = _userDomain.VerifyPasswordChange(user, request);
            if (!ServiceResponse.IsOk(validation))
                return validation;

            user.PasswordHash = request.NewPassword;
            await _db.SaveChangesAsync(ct);

            return ServiceResponse.Ok;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al cambiar la contraseña del usuario {UserId}.", id);
            return ex.Message;
        }
    }

    public async Task<string> SetActiveStatusAsync(int id, bool isActive, CancellationToken ct = default)
    {
        try
        {
            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);
            if (user is null)
                return $"No existe el usuario con id {id}.";

            _userDomain.SetActiveStatus(user, isActive);
            await _db.SaveChangesAsync(ct);

            return ServiceResponse.Ok;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al cambiar estado activo del usuario {UserId}.", id);
            return ex.Message;
        }
    }

    private async Task<List<int>> GetExistingRoleIdsAsync(List<int>? roleIds, CancellationToken ct)
    {
        if (roleIds is null || roleIds.Count == 0)
            return new List<int>();

        var distinctIds = roleIds.Distinct().ToList();

        return await _db.Roles
            .AsNoTracking()
            .Where(r => distinctIds.Contains(r.Id))
            .Select(r => r.Id)
            .ToListAsync(ct);
    }

    private IQueryable<Users> UsersWithRoles() =>
        _db.Users.Include(u => u.UserRoles);

    private static UserDto ToDto(Users user) => new(
        user.Id,
        user.Username,
        user.FullName,
        user.Email,
        user.IsActive,
        user.LastLoginAt,
        user.FailedLoginCount,
        user.LockoutEndAt,
        user.UserRoles.Select(ur => ur.RoleId).ToList());
}