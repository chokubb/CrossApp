using Core.Domain;
using Microsoft.AspNetCore.Diagnostics;

namespace Api.Errors;

public sealed class DomainExceptionHandler :
    IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not DomainException domainError)
        {
            return false;
        }

        await TypedResults.Problem(
            title: "Порушено правило замовлення",
            detail: domainError.Message,
            statusCode: StatusCodes.Status409Conflict
        ).ExecuteAsync(httpContext);

        return true;
    }
}