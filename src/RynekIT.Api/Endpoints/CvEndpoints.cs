using Microsoft.AspNetCore.Mvc;
using RynekIT.Application.Abstractions;
using RynekIT.Application.Cvs.AnalyzeCv;

namespace RynekIT.Api.Endpoints;

public static class CvEndpoints
{
    public static IEndpointRouteBuilder MapCvEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/cv").WithTags("Cv");

        group.MapPost("/analyze", AnalyzeCv)
            .WithName("AnalyzeCv")
            .DisableAntiforgery();

        return app;
    }

    private static async Task<IResult> AnalyzeCv(
        IFormFile? file,
        [FromForm(Name = "level")] string? levelName,
        AnalyzeCvHandler handler,
        CancellationToken cancellationToken)
    {
        if (file is null)
        {
            return TypedResults.Problem("Nie wybrano pliku CV.", statusCode: StatusCodes.Status400BadRequest);
        }

        var error = AnalyzeCvCommand.Validate(file.FileName, file.Length);
        if (error is not null)
        {
            return TypedResults.Problem(error, statusCode: StatusCodes.Status400BadRequest);
        }

        if (!AnalyzeCvCommand.TryParseLevel(levelName, out var level))
        {
            return TypedResults.Problem(
                $"Nieznany poziom stanowiska. Dozwolone: {string.Join(", ", AnalyzeCvCommand.AllowedLevels)}.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        try
        {
            await using var content = file.OpenReadStream();
            var result = await handler.HandleAsync(new AnalyzeCvCommand(content, file.FileName, level), cancellationToken);

            return TypedResults.Ok(result);
        }
        catch (UnreadableCvFileException exception)
        {
            return TypedResults.Problem(exception.Message, statusCode: StatusCodes.Status422UnprocessableEntity);
        }
    }
}
