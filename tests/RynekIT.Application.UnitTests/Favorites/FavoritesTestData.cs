using RynekIT.Application.Abstractions;
using RynekIT.Domain.Offers;
using RynekIT.Domain.Users;

namespace RynekIT.Application.UnitTests.Favorites;

internal sealed class FakeCurrentUser(string? userId) : ICurrentUser
{
    public string? UserId => userId;

    public bool IsAuthenticated => userId is not null;
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

internal static class FavoritesTestData
{
    public const string UserId = "user-1";
    public const string OtherUserId = "user-2";

    public static async Task<TestDbContext> CreateDbAsync()
    {
        var db = TestDbContext.Create();
        var company = new Company { Name = "DataForge" };

        db.Offers.AddRange(
            CreateOffer(company, 1, "Junior Python Developer"),
            CreateOffer(company, 2, "Senior .NET Developer"),
            CreateOffer(company, 3, "Data Analyst"));

        await db.SaveChangesAsync();
        return db;
    }

    public static async Task AddFavoriteAsync(TestDbContext db, string userId, int offerId, DateTime createdAt)
    {
        db.FavoriteOffers.Add(new FavoriteOffer { UserId = userId, OfferId = offerId, CreatedAt = createdAt });
        await db.SaveChangesAsync();
    }

    private static Offer CreateOffer(Company company, int id, string title) => new()
    {
        Id = id,
        Company = company,
        Title = title,
        Source = "remoteok",
        SourceOfferId = id.ToString(),
        SourceUrl = $"https://example.com/{id}",
    };
}
