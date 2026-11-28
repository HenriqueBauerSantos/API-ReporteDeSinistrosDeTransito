using Api_InfoTransito.DTOs;

namespace Api_InfoTransito.Services;

public interface IUserClaimManagementService
{
    Task<IReadOnlyCollection<UserClaimsDto>> GetUsersAsync();
    Task<UpdateUserClaimsResult?> UpdateClaimsAsync(UpdateUserClaimsDto updateDto);
}

public sealed record UpdateUserClaimsResult(bool Succeeded, IReadOnlyCollection<string> Errors);
