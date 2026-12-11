using FluentValidation;
using ListingsApi.Contracts;
using ListingsApi.Data;
using Microsoft.EntityFrameworkCore;

namespace ListingsApi.Validation;

public class CreateListingRequestValidator : AbstractValidator<CreateListingRequest>
{
    public CreateListingRequestValidator(AppDbContext db)
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Поле title обязательно")
            .MaximumLength(200).WithMessage("Название не должно быть длиннее 200 символов");

        RuleFor(x => x.Price).GreaterThan(0).WithMessage("Поле price должно быть больше 0");
        RuleFor(x => x.Rooms).InclusiveBetween(1, 10).WithMessage("Поле rooms — от 1 до 10");
        RuleFor(x => x.DistrictId).GreaterThan(0).WithMessage("Район обязателен");

        RuleFor(x => x).MustAsync(async (request, cancellation) =>
        {
            var title = request.Title?.Trim();
            if (string.IsNullOrEmpty(title)) return true;
            return !await db.Listings.AsNoTracking().AnyAsync(
                listing => listing.DistrictId == request.DistrictId
                    && listing.Title == title, cancellation);
        }).OverridePropertyName("title");
    }
}

public class UpdateListingRequestValidator : AbstractValidator<UpdateListingRequest>
{
    public UpdateListingRequestValidator(AppDbContext db)
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Поле title обязательно")
            .MaximumLength(200).WithMessage("Название не должно быть длиннее 200 символов");

        RuleFor(x => x.Price).GreaterThan(0).WithMessage("Поле price должно быть больше 0");
        RuleFor(x => x.Rooms).InclusiveBetween(1, 10).WithMessage("Поле rooms — от 1 до 10");
        RuleFor(x => x.DistrictId).GreaterThan(0).WithMessage("Район обязателен");
        RuleFor(x => x.Address).MaximumLength(300).WithMessage("Адрес не должен быть длиннее 300 символов");

        RuleFor(x => x).MustAsync(async (request, cancellation) =>
        {
            var title = request.Title?.Trim();
            if (string.IsNullOrEmpty(title)) return true;
            return !await db.Listings.AsNoTracking().AnyAsync(
                listing => listing.DistrictId == request.DistrictId
                    && listing.Id != request.Id
                    && listing.Title == title, cancellation);
        }).OverridePropertyName("title");
    }
}
