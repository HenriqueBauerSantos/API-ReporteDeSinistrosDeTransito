using Api_InfoTransito.Data;
using Api_InfoTransito.DTOs;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Api_InfoTransito.Services;

public class UserClaimManagementService : IUserClaimManagementService
{
    private const string ManagedClaimType = "Sinistros";

    private static readonly IReadOnlyDictionary<string, string> ClaimNamesByCode = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["VI"] = "visaoTotal",
        ["ED"] = "editar",
        ["EX"] = "excluir",
        ["CANEX"] = "confirmaExclusao"
    };

    private static readonly IReadOnlyDictionary<string, string> ClaimCodesByName = ClaimNamesByCode
        .ToDictionary(claim => claim.Value, claim => claim.Key, StringComparer.Ordinal);

    private readonly UserManager<IdentityUser> _userManager;
    private readonly ApplicationDbContext _dbContext;

    public UserClaimManagementService(UserManager<IdentityUser> userManager, ApplicationDbContext dbContext)
    {
        _userManager = userManager;
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyCollection<UserClaimsDto>> GetUsersAsync()
    {
        var users = await _userManager.Users
            .OrderBy(user => user.UserName)
            .ToListAsync();
        var usersWithClaims = new List<UserClaimsDto>(users.Count);

        foreach (var user in users)
        {
            var claims = await _userManager.GetClaimsAsync(user);
            var displayedClaims = claims.SelectMany(ToDisplayValues).ToList();

            usersWithClaims.Add(new UserClaimsDto
            {
                Id = user.Id,
                Name = user.UserName,
                Email = user.Email,
                Claims = displayedClaims
            });
        }

        return usersWithClaims;
    }

    public async Task<UpdateUserClaimsResult?> UpdateClaimsAsync(UpdateUserClaimsDto updateDto)
    {
        var user = await _userManager.FindByIdAsync(updateDto.Id);
        if (user == null)
            return null;

        if (updateDto.Claims == null || updateDto.Claims.Any(claim => claim == null || !ClaimCodesByName.ContainsKey(claim)))
        {
            return new UpdateUserClaimsResult(false, new[]
            {
                "A lista contém uma permissão inválida."
            });
        }

        var userClaims = await _userManager.GetClaimsAsync(user);
        var requestedCodes = updateDto.Claims
            .Select(claim => ClaimCodesByName[claim])
            .ToHashSet(StringComparer.Ordinal);
        var currentCodes = GetValues(userClaims)
            .Where(ClaimNamesByCode.ContainsKey)
            .ToHashSet(StringComparer.Ordinal);

        if (requestedCodes.SetEquals(currentCodes))
            return new UpdateUserClaimsResult(true, Array.Empty<string>());

        var preservedValues = GetValues(userClaims)
            .Where(value => !ClaimNamesByCode.ContainsKey(value))
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var updatedValues = preservedValues
            .Concat(ClaimNamesByCode.Keys.Where(requestedCodes.Contains))
            .ToList();

        await using var transaction = await _dbContext.Database.BeginTransactionAsync();

        var existingClaims = userClaims.Where(claim => claim.Type == ManagedClaimType).ToList();
        var removeResult = await _userManager.RemoveClaimsAsync(user, existingClaims);
        if (!removeResult.Succeeded)
        {
            await transaction.RollbackAsync();
            return new UpdateUserClaimsResult(false, removeResult.Errors.Select(error => error.Description).ToArray());
        }

        if (updatedValues.Count > 0)
        {
            var claimValue = string.Join(',', updatedValues);
            if (updatedValues.Count == 1)
                claimValue += ",";

            var addResult = await _userManager.AddClaimAsync(user, new Claim(ManagedClaimType, claimValue));
            if (!addResult.Succeeded)
            {
                await transaction.RollbackAsync();
                return new UpdateUserClaimsResult(false, addResult.Errors.Select(error => error.Description).ToArray());
            }
        }

        await transaction.CommitAsync();
        return new UpdateUserClaimsResult(true, Array.Empty<string>());
    }

    private static IEnumerable<string> ToDisplayValues(Claim claim)
    {
        if (claim.Type != ManagedClaimType)
        {
            yield return claim.Value;
            yield break;
        }

        foreach (var value in claim.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            yield return ClaimNamesByCode.TryGetValue(value, out var displayName) ? displayName : value;
        }
    }

    private static IEnumerable<string> GetValues(IEnumerable<Claim> claims) => claims
        .Where(claim => claim.Type == ManagedClaimType)
        .SelectMany(claim => claim.Value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
}
