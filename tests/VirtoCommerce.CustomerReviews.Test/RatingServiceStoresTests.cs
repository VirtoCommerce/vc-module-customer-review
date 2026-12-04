using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Moq;
using VirtoCommerce.CustomerReviews.Core.Services;
using VirtoCommerce.CustomerReviews.Data.Models;
using VirtoCommerce.CustomerReviews.Data.Repositories;
using VirtoCommerce.CustomerReviews.Data.Services;
using VirtoCommerce.Platform.Core.Settings;
using VirtoCommerce.StoreModule.Core.Model;
using VirtoCommerce.StoreModule.Core.Model.Search;
using VirtoCommerce.StoreModule.Core.Services;
using Xunit;

namespace VirtoCommerce.CustomerReviews.Test;

public class RatingServiceStoresTests
{
    private const string EntityType = "Product";
    private const string EntityId = "product";

    [Fact]
    public async Task GetRatingsAsync_ReturnsRatingsOfStoresFromAllPages()
    {
        var stores = Enumerable.Range(0, 250).Select(x => new Store { Id = $"store-{x}", Name = $"Store {x}" }).ToList();
        List<int> takes = [];
        var storeSearchService = new Mock<IStoreSearchService>();
        storeSearchService
            .Setup(x => x.SearchAsync(It.IsAny<StoreSearchCriteria>(), It.IsAny<bool>()))
            .ReturnsAsync((StoreSearchCriteria criteria, bool _) =>
            {
                takes.Add(criteria.Take);
                return new StoreSearchResult { TotalCount = stores.Count, Results = [.. stores.Skip(criteria.Skip).Take(criteria.Take)] };
            });

        var repository = new Mock<ICustomerReviewRepository>();
        repository
            .Setup(x => x.GetAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), EntityType))
            .ReturnsAsync((string storeId, IEnumerable<string> _, string _) =>
                storeId == "store-249" ? [new RatingEntity { StoreId = storeId, EntityId = EntityId, EntityType = EntityType, Value = 4 }] : []);

        var service = new RatingService(() => repository.Object, [], new Mock<IStoreService>().Object, storeSearchService.Object, new Mock<ISettingsManager>().Object);

        var result = await service.GetRatingsAsync([EntityId], EntityType);

        var rating = Assert.Single(result);
        Assert.Equal("store-249", rating.StoreId);
        Assert.Equal("Store 249", rating.StoreName);
        Assert.True(takes.Count > 1);
        Assert.All(takes, x => Assert.NotEqual(int.MaxValue, x));
    }
}
