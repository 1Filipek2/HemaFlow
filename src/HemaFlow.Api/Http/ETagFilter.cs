using HemaFlow.Application.Dto;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace HemaFlow.Api.Http;

public sealed class ETagFilter : IResultFilter
{
    public void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is ObjectResult { Value: IVersionedResponse response })
            context.HttpContext.Response.Headers.ETag = ETags.Format(response.Version);
    }

    public void OnResultExecuted(ResultExecutedContext context) { }
}