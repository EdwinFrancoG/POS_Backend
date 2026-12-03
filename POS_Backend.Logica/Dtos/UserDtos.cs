namespace POS_Backend.Logica.Dtos;

public record UserDto(
    int Id,
    string Username,
    string FullName,
    string Email,
    bool IsActive,
    DateTime? LastLoginAt,
    int FailedLoginCount,
    DateTime? LockoutEndAt,
    List<int> RoleIds);

public record CreateUserRequest(
    string Username,
    string FullName,
    string Email,
    string Password,
    bool IsActive = true,
    List<int>? RoleIds = null);

public record UpdateUserRequest(
    string FullName,
    string Email,
    bool IsActive,
    List<int>? RoleIds = null);

public record ChangeUserPasswordRequest(
    string CurrentPassword,
    string NewPassword);