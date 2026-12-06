using SportsStore.Core.Entities;
using SportsStore.Services.Reviews;

namespace SportsStore.Tests;

public class ReviewServiceTests
{
    [Fact]
    public async Task Add_rejects_a_rating_or_comment_outside_the_limits()
    {
        await using var db = Store.InMemory();
        var reviews = new ReviewService(db);

        var low = await reviews.AddAsync(1, "buyer-1", 0, "Fine");
        var high = await reviews.AddAsync(1, "buyer-1", 6, "Fine");
        var blank = await reviews.AddAsync(1, "buyer-1", 4, "   ");
        var longComment = await reviews.AddAsync(1, "buyer-1", 4, new string('a', 1001));

        Assert.Equal("Choose a rating from 1 to 5 and write a review of at most 1000 characters.", low);
        Assert.Equal(low, high);
        Assert.Equal(low, blank);
        Assert.Equal(low, longComment);
        Assert.Equal(0, db.ProductReviews.Count());
    }

    [Fact]
    public async Task Add_rejects_a_product_that_is_not_for_sale()
    {
        await using var db = Store.InMemory();
        db.Products.Add(Store.Product(900, "Withdrawn Boot", active: false));
        await db.SaveChangesAsync();
        var reviews = new ReviewService(db);

        var missing = await reviews.AddAsync(999, "buyer-1", 5, "Great");
        var inactive = await reviews.AddAsync(900, "buyer-1", 5, "Great");

        Assert.Equal("That product is not for sale.", missing);
        Assert.Equal(missing, inactive);
        Assert.False(await reviews.HasReviewedAsync(900, "buyer-1"));
    }

    [Fact]
    public async Task Add_saves_one_review_per_customer_and_lists_the_newest_first()
    {
        await using var db = Store.InMemory();
        db.Users.Add(User("buyer-1", "Mila", "Petrova"));
        db.Users.Add(User("buyer-2", "Ivan", "Stoyanov"));
        await db.SaveChangesAsync();
        var reviews = new ReviewService(db);

        var saved = await reviews.AddAsync(1, "buyer-1", 5, "  Firm grip on wet grass.  ");
        var again = await reviews.AddAsync(1, "buyer-1", 2, "Changed my mind.");
        db.ProductReviews.Add(new ProductReview
        {
            ProductId = 1,
            UserId = "buyer-2",
            Rating = 4,
            Comment = "Good for training.",
            CreatedOn = DateTime.UtcNow.AddMinutes(1)
        });
        await db.SaveChangesAsync();

        var listed = await reviews.ListAsync(1);

        Assert.Null(saved);
        Assert.Equal("You have already reviewed this product.", again);
        Assert.True(await reviews.HasReviewedAsync(1, "buyer-1"));
        Assert.Equal(new[] { "Ivan Stoyanov", "Mila Petrova" }, listed.Select(review => review.Author));
        Assert.Equal(5, listed[1].Rating);
        Assert.Equal("Firm grip on wet grass.", listed[1].Comment);
    }

    private static ApplicationUser User(string id, string firstName, string lastName)
    {
        return new ApplicationUser
        {
            Id = id,
            UserName = id + "@sportsstore.local",
            Email = id + "@sportsstore.local",
            FirstName = firstName,
            LastName = lastName
        };
    }
}
