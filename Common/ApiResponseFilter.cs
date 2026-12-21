using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace toir_api.Common;

public class ApiResponseFilter : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        if (context.Result is FileResult ||
            context.HttpContext.Request.Path.StartsWithSegments("/swagger") ||
            context.HttpContext.Request.Path.StartsWithSegments("/openapi"))
        {
            await next();
            return;
        }

        if (context.Result is ObjectResult obj && (obj.StatusCode is >= 200 and < 300 || obj.StatusCode is null))
        {
            if (obj.Value?.GetType().IsGenericType == true && obj.Value.GetType().GetGenericTypeDefinition() == typeof(ApiResponse<>))
            {
                await next();
                return;
            }

            var wrapped = new ApiResponse<object>(true, obj.Value, "Операция выполнена успешно");
            context.Result = new ObjectResult(wrapped)
            {
                StatusCode = obj.StatusCode ?? StatusCodes.Status200OK
            };
        }

        await next();
    }
}