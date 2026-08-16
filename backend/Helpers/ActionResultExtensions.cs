using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace asp.Helpers;

public static class ActionResultExtensions
{
    public static IResult ToResult(this IActionResult actionResult)
    {
        if (actionResult is OkObjectResult okObj)
            return Results.Ok(okObj.Value);
        
        if (actionResult is OkResult)
            return Results.Ok();
        
        if (actionResult is BadRequestObjectResult badObj)
            return Results.BadRequest(badObj.Value);
        
        if (actionResult is BadRequestResult)
            return Results.BadRequest();
        
        if (actionResult is NotFoundObjectResult nfObj)
            return Results.NotFound(nfObj.Value);
        
        if (actionResult is NotFoundResult)
            return Results.NotFound();
        
        if (actionResult is UnauthorizedObjectResult unauthObj)
            return Results.Json(unauthObj.Value, statusCode: 401);
        
        if (actionResult is UnauthorizedResult)
            return Results.Unauthorized();
        
        if (actionResult is ObjectResult obj)
            return Results.Json(obj.Value, statusCode: obj.StatusCode ?? 200);
            
        return Results.Ok(actionResult);
    }
}
