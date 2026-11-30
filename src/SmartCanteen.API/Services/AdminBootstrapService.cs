using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SmartCanteen.API.Data;
using SmartCanteen.API.Models;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Services;

public sealed class AdminBootstrapService(
    ApplicationDbContext dbContext,
    IPasswordHasher<User> passwordHasher,
    IConfiguration configuration,
    TimeProvider timeProvider,
    ILogger<AdminBootstrapService> logger)
{
    public async Task EnsureAdminAsync(CancellationToken cancellationToken = default)
    {
        if (!configuration.GetValue<bool>("BootstrapAdmin:Enabled")) return;

        var fullName = configuration["BootstrapAdmin:FullName"]?.Trim();
        var email = configuration["BootstrapAdmin:Email"]?.Trim().ToLowerInvariant();
        var password = configuration["BootstrapAdmin:Password"];
        if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            throw new InvalidOperationException("Enabled admin bootstrap requires FullName, Email, and Password configuration.");
        }

        if (password.Length < 12 || !password.Any(char.IsUpper) || !password.Any(char.IsLower) || !password.Any(char.IsDigit))
        {
            throw new InvalidOperationException("Bootstrap admin password must contain at least 12 characters, uppercase, lowercase, and a number.");
        }

        var normalizedEmail = email.ToUpperInvariant();
        var user = await dbContext.Users.SingleOrDefaultAsync(candidate => candidate.NormalizedEmail == normalizedEmail, cancellationToken);
        if (user is null)
        {
            user = new User
            {
                FullName = fullName,
                Email = email,
                NormalizedEmail = normalizedEmail,
                PasswordHash = string.Empty,
                Role = AppRoles.Admin,
                CreatedAt = timeProvider.GetUtcNow(),
                IsActive = true
            };
            user.PasswordHash = passwordHasher.HashPassword(user, password);
            dbContext.Users.Add(user);
        }
        else
        {
            user.FullName = fullName;
            user.Email = email;
            user.Role = AppRoles.Admin;
            user.IsActive = true;
            user.PasswordHash = passwordHasher.HashPassword(user, password);
        }

        await dbContext.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Bootstrap administrator is ready for {AdminEmail}. Disable BootstrapAdmin after initial provisioning.", email);
    }
}
