using FluentValidation;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace QuickBite.Api.ErrorHandling;

/// <summary>
/// Runs the FluentValidation validator for every bound action argument before the action runs.
/// Any failure returns 400 ValidationProblemDetails, so an invalid request never reaches a handler
/// or the database (constitution IV).
/// </summary>
internal sealed class ValidationFilter : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var services = context.HttpContext.RequestServices;

        // Model-binding errors (malformed JSON, bad route values) were already answered with 400 by [ApiController].
        var errors = new ModelStateDictionary();

        // A body parameter that allows an empty body (the US-16 cancel endpoint) still needs one: 400, not 415.
        foreach (var parameter in context.ActionDescriptor.Parameters)
        {
            if (parameter.BindingInfo?.BindingSource == BindingSource.Body &&
                (!context.ActionArguments.TryGetValue(parameter.Name, out var body) || body is null))
            {
                errors.AddModelError(parameter.Name, "A JSON request body is required.");
            }
        }

        foreach (var argument in context.ActionArguments.Values)
        {
            if (argument is null ||
                services.GetService(typeof(IValidator<>).MakeGenericType(argument.GetType())) is not IValidator validator)
            {
                continue;
            }

            var result = await validator.ValidateAsync(new ValidationContext<object>(argument), context.HttpContext.RequestAborted);
            foreach (var error in result.Errors)
            {
                errors.AddModelError(error.PropertyName, error.ErrorMessage);
            }
        }

        if (!errors.IsValid)
        {
            var factory = services.GetRequiredService<ProblemDetailsFactory>();
            var problem = factory.CreateValidationProblemDetails(context.HttpContext, errors, StatusCodes.Status400BadRequest);
            context.Result = new BadRequestObjectResult(problem);
            return;
        }

        await next();
    }
}
