using POS_Backend.Datos.Models;
using POS_Backend.Logica.Dtos;
using POS_Backend.Logica.Helpers;

namespace POS_Backend.Logica.Domain;

public class UserDomain
{
    private const int MinUsernameLength = 3;
    private const int MaxUsernameLength = 50;
    private const int MinPasswordLength = 4;
    private const int MaxFailedAttempts = 5;
    private const int LockoutMinutes = 15;

    public string VerifyCreation(
        CreateUserRequest request,
        bool usernameExists,
        bool emailExists,
        IReadOnlyCollection<int> existingRoleIds)
    {
        var errors = new List<string>();
        var username = TextHelper.CleanText(request.Username);
        var fullName = TextHelper.CleanText(request.FullName);
        var email = TextHelper.CleanText(request.Email);

        AddCommonFieldErrors(username, fullName, email, errors);

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < MinPasswordLength)
            errors.Add($"La contraseña debe tener al menos {MinPasswordLength} caracteres.");

        if (usernameExists)
            errors.Add($"Ya existe un usuario con el nombre '{username}'.");

        if (emailExists)
            errors.Add($"Ya existe un usuario registrado con el correo '{email}'.");

        AddRoleErrors(request.RoleIds, existingRoleIds, errors);

        return ServiceResponse.FromErrors(errors);
    }

    public string VerifyUpdate(
        Users user,
        UpdateUserRequest request,
        bool emailExists,
        IReadOnlyCollection<int> existingRoleIds)
    {
        var errors = new List<string>();
        var fullName = TextHelper.CleanText(request.FullName);
        var email = TextHelper.CleanText(request.Email);

        AddCommonFieldErrors(user.Username, fullName, email, errors);

        if (emailExists)
            errors.Add($"Ya existe otro usuario registrado con el correo '{email}'.");

        AddRoleErrors(request.RoleIds, existingRoleIds, errors);

        return ServiceResponse.FromErrors(errors);
    }

    public string VerifyPasswordChange(Users user, ChangeUserPasswordRequest request)
    {
        if (!user.IsActive)
            return "El usuario está inactivo.";

        if (string.IsNullOrWhiteSpace(request.CurrentPassword))
            return "La contraseña actual es obligatoria.";

        if (user.PasswordHash != request.CurrentPassword)
            return "La contraseña actual no es correcta.";

        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < MinPasswordLength)
            return $"La nueva contraseña debe tener al menos {MinPasswordLength} caracteres.";

        if (request.CurrentPassword == request.NewPassword)
            return "La nueva contraseña debe ser diferente a la actual.";

        return ServiceResponse.Ok;
    }

    public Users BuildUser(CreateUserRequest request)
    {
        var roleIds = (request.RoleIds ?? new List<int>()).Distinct().ToList();

        return new Users
        {
            Username = TextHelper.CleanText(request.Username)!,
            FullName = TextHelper.CleanText(request.FullName)!,
            Email = TextHelper.CleanText(request.Email)!,
            PasswordHash = request.Password,
            IsActive = request.IsActive,
            FailedLoginCount = 0,
            LockoutEndAt = null,
            UserRoles = roleIds.Select(roleId => new UserRoles
            {
                RoleId = roleId
            }).ToList()
        };
    }

    public void ApplyUpdate(Users user, UpdateUserRequest request)
    {
        user.FullName = TextHelper.CleanText(request.FullName)!;
        user.Email = TextHelper.CleanText(request.Email)!;
        user.IsActive = request.IsActive;

        if (request.RoleIds is not null)
        {
            var targetRoleIds = request.RoleIds.Distinct().ToHashSet();

            user.UserRoles = user.UserRoles
                .Where(ur => targetRoleIds.Contains(ur.RoleId))
                .ToList();

            var existingIds = user.UserRoles.Select(ur => ur.RoleId).ToHashSet();
            foreach (var roleId in targetRoleIds.Where(id => !existingIds.Contains(id)))
            {
                user.UserRoles.Add(new UserRoles { RoleId = roleId });
            }
        }
    }

    public void RegisterFailedLogin(Users user, DateTime now)
    {
        user.FailedLoginCount += 1;

        if (user.FailedLoginCount >= MaxFailedAttempts)
        {
            user.LockoutEndAt = now.AddMinutes(LockoutMinutes);
            user.FailedLoginCount = 0;
        }
    }

    public void RegisterSuccessfulLogin(Users user, DateTime now)
    {
        user.LastLoginAt = now;
        user.FailedLoginCount = 0;
        user.LockoutEndAt = null;
    }

    public void SetActiveStatus(Users user, bool isActive)
    {
        user.IsActive = isActive;
        if (isActive)
        {
            user.FailedLoginCount = 0;
            user.LockoutEndAt = null;
        }
    }

    private static void AddCommonFieldErrors(
        string? username, string? fullName, string? email, List<string> errors)
    {
        if (string.IsNullOrWhiteSpace(username))
            errors.Add("El nombre de usuario es obligatorio.");
        else if (username.Length < MinUsernameLength || username.Length > MaxUsernameLength)
            errors.Add($"El nombre de usuario debe tener entre {MinUsernameLength} y {MaxUsernameLength} caracteres.");

        if (string.IsNullOrWhiteSpace(fullName))
            errors.Add("El nombre completo es obligatorio.");

        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@'))
            errors.Add("El correo electrónico no es válido.");
    }

    private static void AddRoleErrors(
        List<int>? requestedRoleIds, IReadOnlyCollection<int> existingRoleIds, List<string> errors)
    {
        if (requestedRoleIds is null || requestedRoleIds.Count == 0)
            return;

        var existingSet = existingRoleIds.ToHashSet();
        var missingRoles = requestedRoleIds.Distinct().Where(id => !existingSet.Contains(id)).ToList();

        if (missingRoles.Count > 0)
            errors.Add($"No existen los roles con id: {string.Join(", ", missingRoles)}.");
    }
}