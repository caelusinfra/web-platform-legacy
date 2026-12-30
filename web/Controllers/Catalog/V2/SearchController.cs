using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Assets;
using Aisaka.Models;
using Aisaka.Models.Assets;
using MultiGetEntry = Aisaka.Dto.Assets.MultiGetEntry;

namespace Aisaka.Web.Controllers.Catalog
{
    [ApiController]
    [Route("/v2/search")]
    [Host("catalog.caelus.lol")]
    public class SearchControllerV2 : ControllerBase
    {
        [HttpGet("items/details")]
        public async Task<RobloxCollectionPaginated<MultiGetEntry>> SearchItemDetails(
            [FromQuery(Name = "model.assetTypeIds")] IEnumerable<int>? assetTypeIds,
            [FromQuery(Name = "model.bundleTypeIds")] IEnumerable<int>? bundleTypeIds,
            [FromQuery(Name = "model.categoryFilter")] string? categoryFilter,
            [FromQuery(Name = "model.sortType")] string? sortType,
            [FromQuery(Name = "model.creatorType")] CreatorType? creatorType,
            [FromQuery(Name = "model.creatorTargetId")] long? creatorTargetId,
            [FromQuery(Name = "model.keyword")] string? keyword,
            [FromQuery(Name = "model.minPrice")] int? minPrice,
            [FromQuery(Name = "model.maxPrice")] int? maxPrice,
            [FromQuery(Name = "model.includeNotForSale")] bool includeNotForSale = false,
            [FromQuery(Name = "model.genres")] IEnumerable<string>? genres = null,
            [FromQuery(Name = "model.sortCurrency")] string? sortCurrency = null,
            string? cursor = null,
            int limit = 10)
        {
            if (limit is not (10 or 28 or 30)) limit = 10;

            var category = categoryFilter?.ToLower() switch
            {
                "featured" => "Featured",
                "collectibles" => "Collectibles",
                "communitycreations" => "CommunityCreations",
                _ => null,
            };

            string? subcategory = null;
            var typeIdList = assetTypeIds?.ToList();
            if (typeIdList?.Count > 0)
            {
                subcategory = ((Models.Assets.Type)typeIdList[0]).ToString();
            }
            else if (bundleTypeIds?.Any() == true)
            {
                subcategory = "packages";
            }

            if (sortCurrency?.ToLower() == "free")
            {
                minPrice = 0;
                maxPrice = 0;
            }

            var parsedGenres = genres?
                .Select(g => Enum.TryParse<Genre>(g, true, out var genre) ? (Genre?)genre : null)
                .Where(g => g.HasValue)
                .Select(g => g!.Value);

            var request = new CatalogSearchRequest
            {
                category = category,
                subcategory = subcategory,
                sortType = normalizeSorts(sortType),
                keyword = keyword,
                cursor = cursor,
                limit = limit,
                creatorType = creatorType,
                creatorTargetId = creatorTargetId,
                includeNotForSale = includeNotForSale,
                minPrice = minPrice,
                maxPrice = maxPrice,
                genres = parsedGenres,
            };

            var searchResp = await services.assets.SearchCatalog(request);
            if (searchResp?.data == null || !searchResp.data.Any())
            {
                return new RobloxCollectionPaginated<MultiGetEntry>
                {
                    data = [],
                };
            }

            var ids = searchResp.data.Select(c => c.id).ToList();
            var details = (await services.assets.MultiGetInfoById(ids)).ToList();
            var detailsById = details.ToDictionary(d => d.id);
            var ordered = ids.Where(detailsById.ContainsKey).Select(id => detailsById[id]).ToList();

            return new RobloxCollectionPaginated<MultiGetEntry>
            {
                data = ordered,
                nextPageCursor = searchResp.nextPageCursor,
                previousPageCursor = searchResp.previousPageCursor,
            };
        }

        private static string normalizeSorts(string? sortType)
        {
            if (string.IsNullOrEmpty(sortType)) return "3";
            return sortType.Trim().ToLowerInvariant() switch
            {
                "relevance" => "0",
                "favorited" => "100",
                "sales" => "3",
                "updated" => "3",
                "priceasc" => "4",
                "pricedesc" => "5",
                _ => "3",
            };
        }
    }
}
