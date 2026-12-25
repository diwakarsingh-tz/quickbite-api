using FluentValidation;
using QuickBite.Application.Common;
using QuickBite.Domain.Common;
using QuickBite.Domain.Customers;

namespace QuickBite.Application.Customers;

/// <summary>US-09 · Sign up as a customer.</summary>
public sealed record RegisterCustomerRequest(string? FullName, string? Email, string? PhoneNumber);

public sealed class RegisterCustomerValidator : AbstractValidator<RegisterCustomerRequest>
{
    public RegisterCustomerValidator()
    {
        RuleFor(r => r.FullName).NotEmpty();
        RuleFor(r => r.Email)
            .NotEmpty()
            .Must(Email.IsValid).WithMessage("'{PropertyName}' must be a valid email address.")
            .When(r => !string.IsNullOrWhiteSpace(r.Email), ApplyConditionTo.CurrentValidator);
        RuleFor(r => r.PhoneNumber)
            .NotEmpty()
            .Must(p => Customer.IsValidPhoneNumber(p?.Trim())).WithMessage("'{PropertyName}' must be exactly 10 digits.")
            .When(r => !string.IsNullOrWhiteSpace(r.PhoneNumber), ApplyConditionTo.CurrentValidator);
    }
}

public sealed class RegisterCustomerHandler(ICustomerRepository customers, IUnitOfWork unitOfWork, TimeProvider clock)
{
    public async Task<CustomerResponse> HandleAsync(RegisterCustomerRequest request, CancellationToken cancellationToken)
    {
        var email = Email.Create(request.Email!);

        // Friendly 409 here; the unique index turns a concurrent duplicate into the same 409 (UnitOfWork).
        if (await customers.IsEmailTakenAsync(email, cancellationToken))
        {
            throw new ConflictException("A customer with this email address already exists.");
        }

        var customer = Customer.Register(request.FullName!, email, request.PhoneNumber!, clock.GetUtcNow());

        customers.Add(customer);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return CustomerResponse.From(customer);
    }
}
