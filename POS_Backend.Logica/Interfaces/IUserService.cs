using System;
using System.Collections.Generic;
using POS_Backend.Logica.Dtos;

namespace POS_Backend.Logica.Interfaces;

public interface IUserService
{
    Task<List<UserDto>> GetAllAsync(bool? isActive = null, CancellationToken ct = default);
    Task<UserDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<string> CreateAsync(CreateUserRequest request, CancellationToken ct = default);
    Task<string> UpdateAsync(int id, UpdateUserRequest request, CancellationToken ct = default);
    Task<string> ChangePasswordAsync(int id, ChangeUserPasswordRequest request, CancellationToken ct = default);
    Task<string> SetActiveStatusAsync(int id, bool isActive, CancellationToken ct = default);
}
