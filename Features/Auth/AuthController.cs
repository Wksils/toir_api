using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using toir_api.Common;
using toir_api.Models;

namespace toir_api.Features.Auth;

public record LoginDto(string Email, string Password);

[ApiController]
[Route("api/[controller]")]
public class AuthController(AppDbContext db, JwtProvider jwt) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] LoginDto dto, CancellationToken ct)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        var user = await db.Users
            .Include(u => u.Workshop)
            .Include(u => u.Crew)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == email, ct);

        if (user is null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new UnauthorizedAccessException("Неверный email или пароль.");

        if (!user.IsActive)
            throw new ForbiddenException("Учётная запись заблокирована. Обратитесь к администратору.");

        var token = jwt.GenerateToken(user);

        return Ok(new
        {
            accessToken = token,
            user = new
            {
                user.Id,
                fullName = $"{user.LastName} {user.FirstName} {user.MiddleName}".Trim(),
                user.Email,
                user.Role,
                user.WorkshopId,
                workshopName = user.Workshop?.Name,
                user.CrewId,
                crewName = user.Crew?.Name
            }
        });
    }
}
