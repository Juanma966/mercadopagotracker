using MercadoPagoTracker.Application.Ports;
using MercadoPagoTracker.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;

namespace MercadoPagoTracker.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("Auth");

        group.MapPost("/login", LoginAsync);
        group.MapPost("/refresh", RefreshAsync);
        group.MapPost("/logout", LogoutAsync);
    }

    private record LoginRequest(string Email, string Password);
    private record TokenResponse(string AccessToken, int ExpiresIn);

    private static async Task<IResult> LoginAsync(
        LoginRequest request,
        HttpContext httpContext,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager,
        IJwtTokenGenerator tokenGenerator,
        IRefreshTokenRepository refreshTokenRepository,
        CancellationToken ct)
    {
        var user = await userManager.FindByEmailAsync(request.Email);
        if (user is null) return Results.Unauthorized();

        var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);
        if (!result.Succeeded) return Results.Unauthorized();

        var roles = await userManager.GetRolesAsync(user);
        var accessToken = tokenGenerator.GenerateAccessToken(user.Id, user.Email!, roles);
        var refreshToken = tokenGenerator.GenerateRefreshToken();
        var refreshExpiresAt = DateTime.UtcNow.AddDays(7);

        await refreshTokenRepository.SaveAsync(user.Id, refreshToken, refreshExpiresAt, ct);

        httpContext.Response.Cookies.Append("refreshToken", refreshToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Expires = refreshExpiresAt
        });

        return Results.Ok(new TokenResponse(accessToken, 900));
    }

    private static async Task<IResult> RefreshAsync(
        HttpContext httpContext,
        UserManager<ApplicationUser> userManager,
        IJwtTokenGenerator tokenGenerator,
        IRefreshTokenRepository refreshTokenRepository,
        CancellationToken ct)
    {
        var refreshToken = httpContext.Request.Cookies["refreshToken"];
        if (string.IsNullOrEmpty(refreshToken)) return Results.Unauthorized();

        var userId = await refreshTokenRepository.GetValidUserIdAsync(refreshToken, ct);
        if (userId is null) return Results.Unauthorized();

        var user = await userManager.FindByIdAsync(userId.ToString()!);
        if (user is null) return Results.Unauthorized();

        var roles = await userManager.GetRolesAsync(user);
        var newAccessToken = tokenGenerator.GenerateAccessToken(user.Id, user.Email!, roles);

        return Results.Ok(new TokenResponse(newAccessToken, 900));
    }

    private static async Task<IResult> LogoutAsync(
        HttpContext httpContext,
        IRefreshTokenRepository refreshTokenRepository,
        CancellationToken ct)
    {
        var refreshToken = httpContext.Request.Cookies["refreshToken"];
        if (!string.IsNullOrEmpty(refreshToken))
        {
            await refreshTokenRepository.RevokeAsync(refreshToken, ct);
        }

        httpContext.Response.Cookies.Delete("refreshToken");
        return Results.Ok();
    }
}
