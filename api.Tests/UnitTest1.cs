using FluentValidation.TestHelper;
using ListingsApi.Contracts;
using ListingsApi.Data;
using ListingsApi.Validation;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace api.Tests;

public class CreateListingRequestValidatorTests : IAsyncDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly CreateListingRequestValidator _validator;

    public CreateListingRequestValidatorTests()
    {
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;
        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
        _validator = new CreateListingRequestValidator(_db);
    }

    [Fact]
    public async Task EmptyTitle_ShouldHaveValidationError()
    {
        var request = new CreateListingRequest("", 10000, 2, 1, null);

        var result = await _validator.TestValidateAsync(request);

        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public async Task ElevenRooms_ShouldHaveValidationError()
    {
        var request = new CreateListingRequest("Квартира", 10000, 11, 1, null);

        var result = await _validator.TestValidateAsync(request);

        result.ShouldHaveValidationErrorFor(x => x.Rooms);
    }

    [Fact]
    public async Task ValidRequest_ShouldHaveNoErrors()
    {
        var request = new CreateListingRequest("Уникальная квартира", 10000, 2, 1, null);

        var result = await _validator.TestValidateAsync(request);

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Fact]
    public async Task DuplicateTitleInSameDistrict_ShouldHaveValidationErrorOnTitle()
    {
        _db.Listings.Add(new ListingsApi.Data.Entities.Listing
        {
            Id = 100,
            Title = "Одинаковый заголовок",
            Price = 10000,
            Rooms = 2,
            DistrictId = 1,
        });
        await _db.SaveChangesAsync();
        var request = new CreateListingRequest("Одинаковый заголовок", 12000, 3, 1, null);

        var result = await _validator.TestValidateAsync(request);

        Assert.True(result.Errors.Count > 0, string.Join(" | ", result.Errors.Select(error => $"{error.PropertyName}: {error.ErrorMessage}")));
        Assert.Contains(result.Errors, error => error.PropertyName == "title");
    }

    [Fact]
    public async Task UpdatingOwnListing_ShouldNotConsiderItDuplicate()
    {
        _db.Listings.Add(new ListingsApi.Data.Entities.Listing
        {
            Id = 10,
            Title = "Моё объявление",
            Price = 10000,
            Rooms = 2,
            DistrictId = 1,
        });
        await _db.SaveChangesAsync();
        var validator = new UpdateListingRequestValidator(_db);
        var request = new UpdateListingRequest(10, "Моё объявление", 12000, 2, 1, null);

        var result = await validator.TestValidateAsync(request);

        result.ShouldNotHaveValidationErrorFor("title");
    }

    public async ValueTask DisposeAsync()
    {
        await _db.DisposeAsync();
        await _connection.DisposeAsync();
    }
}
