using MercadoPagoTracker.Application.Services;

namespace MercadoPagoTracker.Api.Endpoints;

public static class IncomeEndpoints
{
    public static void MapIncomeEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/income")
            .WithTags("Income")
            .RequireAuthorization(); // todo lo relacionado a ingresos exige login

        group.MapGet("/subtotal", GetSubtotalAsync);
    }

    private static async Task<IResult> GetSubtotalAsync(
        DateOnly from,
        DateOnly to,
        IncomeQueryService incomeQueryService,
        CancellationToken ct)
    {
        try
        {
            var subtotal = await incomeQueryService.GetSubtotalAsync(from, to, ct);
            return Results.Ok(subtotal);
        }
        catch (ArgumentException ex)
        {
            return Results.BadRequest(new { error = ex.Message });
        }
    }
}
