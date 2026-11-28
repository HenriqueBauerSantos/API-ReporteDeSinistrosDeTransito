using System.ComponentModel.DataAnnotations;

namespace Api_InfoTransito.DTOs;

public class RegisterUserDto
{
    [Required(ErrorMessage = "O campo {0} é obrigatório")]
    public string Name { get; set; }

    [Required(ErrorMessage = "O campo {0} é obrigatório")]
    [EmailAddress(ErrorMessage = "O campo {0} está em formato invalido")]
    public string Email { get; set; }

    [Required(ErrorMessage = "O campo {0} é obrigatório")]
    [StringLength(100, ErrorMessage = "O campo {0} precisa ter entre {2} e {1} caracteres", MinimumLength = 6)]
    public string Password { get; set; }

    [Compare("Password", ErrorMessage = "As senhas não conferem")]
    public string ConfirmPassword { get; set; }
}

public class LoginUserDto
{
    [Required(ErrorMessage = "O campo {0} é obrigatório")]
    [EmailAddress(ErrorMessage = "O campo {0} está em formato inválido")]
    public string Email { get; set; }

    [Required(ErrorMessage = "O campo {0} é obrigatório")]
    [StringLength(100, ErrorMessage = "O campo {0} precisa ter entre {2} e {1} caracteres", MinimumLength = 6)]
    public string Password { get; set; }
}

public class ClaimDto
{
    public string Value { get; set; }
    public string Type { get; set; }
}

public class UserClaimsDto
{
    public string Id { get; set; }
    public string? Name { get; set; }
    public string? Email { get; set; }
    public IReadOnlyCollection<string> Claims { get; set; } = Array.Empty<string>();
}

public class UpdateUserClaimsDto
{
    [Required(ErrorMessage = "O campo {0} é obrigatório")]
    public string Id { get; set; }

    public List<string> Claims { get; set; } = new();
}

public class UserTokenDto
{
    public string Id { get; set; }
    public string Name { get; set; }
    public string Email { get; set; }
    public IEnumerable<ClaimDto> Claims { get; set; }
}

public class LoginResponseDto
{
    public string AccessToken { get; set; }
    public double ExpiresIn { get; set; }
    public UserTokenDto UserToken { get; set; }
}

public class resetPasswordDto
{
    public string Email { get; set; }
    public string NewPassword { get; set; }
}