using BuyKo.Data.DbServices;
using BuyKo.Data.Entities;
using BuyKo.Services.Optimization;
using BuyKo.Services.SavedCarts;
using BuyKo.Tests.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;
using static BuyKo.Tests.TestData;

namespace BuyKo.Tests.Services;

[Collection(DatabaseCollection.Name)]
public sealed class SavedCartServiceTests
{
    private readonly DatabaseFixture _database;
    private readonly FakeTimeProvider _time = new(Now);
    private readonly SavedCartService _service;
    private readonly int _userId;
    private readonly int _otherUserId;

    public SavedCartServiceTests(DatabaseFixture database)
    {
        _database = database;
        var db = database.Seed(
            Product(1, "Brit Care, 2 кг"),
            Product(2, "Acana, 1 кг", categoryId: 2),
            Product(3, "Йорк, 1 кг"));

        _userId = AddUser(db, "a@example.com");
        _otherUserId = AddUser(db, "b@example.com");

        var product2 = db.Products.Single(p => p.Id == 2);
        product2.ImageUrl = "/images/2/2.webp";
        db.SaveChanges();

        _service = new SavedCartService(new SavedCartDbService(db), _time);
    }

    [Fact]
    public async Task Save_StoresTheCart_ItemsByUkrainianName_WithPhotoOrCategoryPicture()
    {
        var result = await _service.SaveAsync(_userId, [new CartLine(3, 1), new CartLine(1, 2), new CartLine(2, 5)]);

        Assert.Null(result.Error);
        var cart = result.Cart!;
        Assert.Equal(Now, cart.CreatedAt);
        Assert.Equal(
            [
                new SavedCartItemDto(3, "Йорк, 1 кг", "/images/categories/cat-food.svg", 1),
                new SavedCartItemDto(2, "Acana, 1 кг", "/images/2/2.webp", 5),
                new SavedCartItemDto(1, "Brit Care, 2 кг", "/images/categories/cat-food.svg", 2),
            ],
            cart.Items);
    }

    [Fact]
    public async Task Save_SkipsProductsMissingFromTheCatalog()
    {
        var result = await _service.SaveAsync(_userId, [new CartLine(1, 1), new CartLine(999, 3)]);

        Assert.Equal([1], result.Cart!.Items.Select(i => i.ProductId));
    }

    [Fact]
    public async Task Save_OnlyUnknownProducts_IsRejected()
    {
        var result = await _service.SaveAsync(_userId, [new CartLine(999, 1)]);

        Assert.Equal(SaveCartError.NoKnownProducts, result.Error);
        Assert.Empty(await _service.ListAsync(_userId));
    }

    [Fact]
    public async Task Save_OverTheLimit_IsRejected()
    {
        for (var i = 0; i < ISavedCartService.MaxSavedCarts; i++)
        {
            Assert.Null((await _service.SaveAsync(_userId, [new CartLine(1, 1)])).Error);
        }

        var result = await _service.SaveAsync(_userId, [new CartLine(1, 1)]);

        Assert.Equal(SaveCartError.LimitReached, result.Error);
        Assert.Null((await _service.SaveAsync(_otherUserId, [new CartLine(1, 1)])).Error); // the limit is per user
    }

    [Fact]
    public async Task List_NewestFirst_OnlyTheUsersOwn()
    {
        var first = (await _service.SaveAsync(_userId, [new CartLine(1, 1)])).Cart!;
        _time.Advance(TimeSpan.FromMinutes(5));
        var second = (await _service.SaveAsync(_userId, [new CartLine(2, 1)])).Cart!;
        await _service.SaveAsync(_otherUserId, [new CartLine(3, 1)]);

        var carts = await _service.ListAsync(_userId);

        Assert.Equal([second.Id, first.Id], carts.Select(c => c.Id));
        Assert.Equal(Now.AddMinutes(5), carts[0].CreatedAt);
    }

    [Fact]
    public async Task Delete_RemovesOwnCart_NotSomeoneElses()
    {
        var mine = (await _service.SaveAsync(_userId, [new CartLine(1, 1)])).Cart!;
        var theirs = (await _service.SaveAsync(_otherUserId, [new CartLine(1, 1)])).Cart!;

        Assert.False(await _service.DeleteAsync(_userId, theirs.Id));
        Assert.True(await _service.DeleteAsync(_userId, mine.Id));
        Assert.False(await _service.DeleteAsync(_userId, mine.Id));

        Assert.Empty(await _service.ListAsync(_userId));
        Assert.Single(await _service.ListAsync(_otherUserId));
    }

    [Fact]
    public async Task DeletedProduct_DisappearsFromSavedCarts()
    {
        var saved = (await _service.SaveAsync(_userId, [new CartLine(1, 1), new CartLine(3, 2)])).Cart!;

        await using (var db = _database.NewContext())
        {
            await db.Products.Where(p => p.Id == 1).ExecuteDeleteAsync(); // e.g. merged into a duplicate by the worker
        }

        var cart = Assert.Single(await _service.ListAsync(_userId));
        Assert.Equal(saved.Id, cart.Id);
        Assert.Equal([3], cart.Items.Select(i => i.ProductId));
    }

    private static int AddUser(Data.Database.BuyKoDbContext db, string email)
    {
        var user = new UserEntity { Email = email, Name = "Тест", PasswordHash = "x", CreatedAt = Now };
        db.Users.Add(user);
        db.SaveChanges();
        return user.Id;
    }
}
