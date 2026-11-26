using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using SiteTrack.Data;
using SiteTrack.Models;

namespace SiteTrack.Tests;

public class DatabaseSchemaTests
{
    private static SiteTrackDbContext CreateInMemoryContext(string dbName)
    {
        var options = new DbContextOptionsBuilder<SiteTrackDbContext>()
            .UseInMemoryDatabase(databaseName: dbName)
            .Options;

        return new SiteTrackDbContext(options);
    }

    [Fact]
    public async Task SeedAsync_PopulatesExpectedRecordsAndIsIdempotent()
    {
        await using var context = CreateInMemoryContext(nameof(SeedAsync_PopulatesExpectedRecordsAndIsIdempotent));

        await DbInitializer.SeedAsync(context);
        await DbInitializer.SeedAsync(context);

        Assert.Equal(3, await context.Users.CountAsync());
        Assert.Equal(2, await context.Projects.CountAsync());
        Assert.Equal(4, await context.Materials.CountAsync());
        Assert.Equal(2, await context.Suppliers.CountAsync());
        Assert.Equal(3, await context.SiteWorkers.CountAsync());
        Assert.Equal(5, await context.MaterialStockMovements.CountAsync());
    }

    [Fact]
    public async Task SoftDelete_HidesRecordFromDefaultQueriesWhilePreservingDatabaseRow()
    {
        await using var context = CreateInMemoryContext(nameof(SoftDelete_HidesRecordFromDefaultQueriesWhilePreservingDatabaseRow));
        await DbInitializer.SeedAsync(context);

        var supplier = await context.Suppliers.FirstAsync();
        context.Suppliers.Remove(supplier);
        await context.SaveChangesAsync();

        Assert.Equal(1, await context.Suppliers.CountAsync());
        var rawRow = await context.Suppliers.IgnoreQueryFilters().FirstOrDefaultAsync(s => s.Id == supplier.Id);
        Assert.NotNull(rawRow);
        Assert.True(rawRow.IsDeleted);
        Assert.NotNull(rawRow.DeletedAt);
    }

    [Theory]
    [InlineData(-1, false)]
    [InlineData(0, true)]
    [InlineData(100, true)]
    [InlineData(101, false)]
    public void ProjectActivity_ProgressPercentage_RespectsZeroToHundredAnnotation(int progress, bool expectedValid)
    {
        var activity = new ProjectActivity
        {
            ProjectId = 1,
            ActivityTitle = "Foundation Pour",
            ActivityDate = DateTime.UtcNow.Date,
            ProgressPercentage = progress,
            RecordedById = 1
        };

        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(activity, new ValidationContext(activity), results, validateAllProperties: true);

        Assert.Equal(expectedValid, isValid);
    }
}
