using Diplomna.Core.Common;
using Microsoft.AspNetCore.Mvc;

namespace Diplomna.API.Extensions
{
    public static class ServiceResultExtensions
    {
        /// <summary>
        /// Turns a failed service result into the matching HTTP response
        /// (404, 403, or 400 with the error under the right field).
        /// </summary>
        public static ActionResult ToErrorResult(this ServiceResult result, ControllerBase controller)
        {
            switch (result.ErrorType)
            {
                case ServiceErrorType.NotFound:
                    return controller.Problem(result.Error, statusCode: StatusCodes.Status404NotFound);

                case ServiceErrorType.Forbidden:
                    return controller.Problem(result.Error, statusCode: StatusCodes.Status403Forbidden);

                case ServiceErrorType.Invalid when result.Field != null:
                    controller.ModelState.AddModelError(result.Field, result.Error!);
                    return controller.ValidationProblem(controller.ModelState);

                case ServiceErrorType.Invalid:
                    return controller.Problem(result.Error, statusCode: StatusCodes.Status400BadRequest);

                default:
                    throw new InvalidOperationException("ToErrorResult was called on a successful result.");
            }
        }
    }
}
