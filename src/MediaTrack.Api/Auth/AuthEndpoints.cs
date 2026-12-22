using System.Security.Claims;
using MediaTrack.Api.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediaTrack.Api.Auth;

public static class AuthEndpoints
{
    // shortcut: per-process lock, so it only holds with a single API instance; add a DB constraint before scaling out.
    private static readonly SemaphoreSlim RegistrationLock = new(1, 1);

    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var auth = app.MapGroup("/api/auth");
        auth.AddEndpointFilter(CloseRegistrationOnceAnAccountExistsAsync);
        auth.MapIdentityApi<User>();
        auth.MapPost("/logout", LogOutAsync).RequireAuthorization();
    }

    public static Guid GetUserId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    // Requiring a JSON body stops a plain form on another site from logging the user out.
    private static async Task<IResult> LogOutAsync(
        [FromBody] object body,
        SignInManager<User> signIn
    )
    {
        await signIn.SignOutAsync();
        return Results.Ok();
    }

    // v1 is single-user: the first account is the owner, so nobody else on the network can sign up.
    private static async ValueTask<object?> CloseRegistrationOnceAnAccountExistsAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next
    )
    {
        var http = context.HttpContext;
        if (
            !http.Request.Path.StartsWithSegments(
                "/api/auth/register",
                StringComparison.OrdinalIgnoreCase
            )
        )
        {
            return await next(context);
        }

        await RegistrationLock.WaitAsync(http.RequestAborted);
        try
        {
            var db = http.RequestServices.GetRequiredService<AppDbContext>();
            return await db.Users.AnyAsync(http.RequestAborted)
                ? Results.Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Registration is closed."
                )
                : await next(context);
        }
        finally
        {
            RegistrationLock.Release();
        }
    }
}
