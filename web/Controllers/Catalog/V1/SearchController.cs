using Microsoft.AspNetCore.Mvc;
using Aisaka.Dto.Assets;
using Aisaka.Models;
using Aisaka.Models.Assets;
using MultiGetEntry = Aisaka.Dto.Assets.MultiGetEntry;
#pragma warning disable CS8600

namespace Aisaka.Web.Controllers.Catalog
{
    [ApiController]
    [Route("/v1/search")]
    [Host("catalog.caelus.lol")]
    public class SearchControllerV1 : ControllerBase
    {
        [HttpGet("navigation-menu-items")]
        public dynamic GetSearchNavigationMenuItems()
        {
            return new
            {
                defaultGearSubcategory = 5,
                defaultCategory = 0,
                defaultCategoryIdForRecommendedSearch = 0,
                defaultCreator = 0,
                defaultCurrency = 0,
                defaultSortType = 0,
                defaultSortAggregation = 5,
                categoriesWithCreator = new List<int>() { 1, 3, 13 },
                robloxUserId = 1,
                robloxUserName = "ROBLOX",
                gearSubcategory = 5,
                allCategories = 1,
                freeFilter = 5,
                customRobuxFilter = 3,
                robuxFilter = 1,
                categories = new List<dynamic>()
                {
                    new
                    {
                        category = "All",
                        categoryId = 1,
                        name = "All Categories",
                        orderIndex = 1,
                        subcategories = new List<dynamic>(),
                        isSearchable = true,
                    },
                    new
                    {
                        category = "Featured",
                        categoryId = 0,
                        name = "Featured",
                        orderIndex = 2,
                        subcategories = new List<dynamic>()
                        {
                            new {
                                subcategory = "Featured",
                                subcategoryId = 0,
                                name = "All Featured Items",
                                shortName = "All",
                            },
                            new {
                                subcategory = "Accessories",
                                subcategoryId = 19,
                                name = "Featured Accessories",
                                shortName = "Accessories",
                            },
                            new {
                                subcategory = "AnimationBundles",
                                subcategoryId = 38,
                                name = "Featured Animations",
                                shortName = "Animations",
                            },
                            new {
                                subcategory = "Faces",
                                subcategoryId = 10,
                                name = "Featured Faces",
                                shortName = "Faces",
                            },
                            new {
                                subcategory = "Gear",
                                subcategoryId = 5,
                                name = "Featured Gear",
                                shortName = "Gear",
                            },
                            new {
                                subcategory = "Bundles",
                                subcategoryId = 37,
                                name = "Featured Bundles",
                                shortName = "Bundles",
                            },
                            new {
                                subcategory = "EmoteAnimations",
                                subcategoryId = 39,
                                name = "Featured Emotes",
                                shortName = "Emotes",
                            },
                        },
                        isSearchable = true,
                    },
                    new
                    {
                        category = "CommunityCreations",
                        categoryId = 13,
                        name = "Community Creations",
                        orderIndex = 3,
                        subCategories = new List<dynamic>()
                        {
                            new {
                                subcategory = "CommunityCreations",
                                subcategoryId = 40,
                                name = "All Creations",
                                shortName = (string)null,
                            },
                            new {
                                subcategory = "Hats",
                                subcategoryId = 9,
                                name = "Hats",
                                shortName = (string)null,
                            },
                            new {
                                subcategory = "HairAccessories",
                                subcategoryId = 20,
                                name = "Hair",
                                shortName = (string)null,
                            },
                            new {
                                subcategory = "FaceAccessories",
                                subcategoryId = 21,
                                name = "Face",
                                shortName = (string)null,
                            },
                            new {
                                subcategory = "NeckAccessories",
                                subcategoryId = 22,
                                name = "Neck",
                                shortName = (string)null,
                            },
                            new {
                                subcategory = "ShoulderAccessories",
                                subcategoryId = 23,
                                name = "Shoulder",
                                shortName = (string)null,
                            },
                            new {
                                subcategory = "FrontAccessories",
                                subcategoryId = 24,
                                name = "Front",
                                shortName = (string)null,
                            },
                            new {
                                subcategory = "BackAccessories",
                                subcategoryId = 25,
                                name = "Back",
                                shortName = (string)null,
                            },
                            new {
                                subcategory = "WaistAccessories",
                                subcategoryId = 26,
                                name = "Waist",
                                shortName = (string)null,
                            },
                        },
                        isSearchable = true,
                    },
                    new
                    {
                        category = "Collectibles",
                        categoryId = 2,
                        name = "Collectibles",
                        orderIndex = 5,
                        subcategories = new List<dynamic>()
                        {
                            new {
                                subcategory = "Collectibles",
                                subcategoryId = 2,
                                name = "All Collectibles",
                                shortName = "All",
                            },
                            new {
                                subcategory = "Accessories",
                                subcategoryId = 19,
                                name = "Collectible Accessories",
                                shortName = "Accessories",
                            },
                            new {
                                subcategory = "Faces",
                                subcategoryId = 10,
                                name = "Collectible Faces",
                                shortName = "Faces",
                            },
                            new {
                                subcategory = "Gear",
                                subcategoryId = 5,
                                name = "Collectible Gear",
                                shortName = "Gear",
                            },
                        },
                        isSearchable = true,
                    },
                    new {
                        category = "Clothing",
                        categoryId = 3,
                        name = "Clothing",
                        orderIndex = 6,
                        subcategories = new List<dynamic>()
                        {
                            new {
                                subcategory = "Clothing",
                                subcategoryId = 3,
                                name = "All Clothing",
                                shortName = "All",
                            },
                            new {
                                subcategory = "Shirts",
                                subcategoryId = 12,
                                name = "Shirts",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "Tshirts",
                                subcategoryId = 13,
                                name = "T-Shirts",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "Pants",
                                subcategoryId = 14,
                                name = "Pants",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "Bundles",
                                subcategoryId = 37,
                                name = "Bundles",
                                shortName = (string?)null,
                            },
                        },
                        isSearchable = true,
                    },
                    new {
                        category = "BodyParts",
                        categoryId = 4,
                        name = "Body Parts",
                        orderIndex = 7,
                        subcategories = new List<dynamic>()
                        {
                            new {
                                subcategory = "BodyParts",
                                subcategoryId = 4,
                                name = "All Body Parts",
                                shortName = "All",
                            },
                            new {
                                subcategory = "Heads",
                                subcategoryId = 15,
                                name = "Heads",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "Faces",
                                subcategoryId = 10,
                                name = "Faces",
                                shortName = (string?)null,
                            },
                            new{
                                subcategory = "Bundles",
                                subcategoryId = 37,
                                name = "Bundles",
                                shortName = (string?)null,
                            },
                        },
                        isSearchable = true,
                    },
                    new {
                        category = "Gear",
                        categoryId = 5,
                        name = "Gear",
                        orderIndex = 8,
                        subcategories = new List<dynamic>()
                        {
                            new {
                                subcategory = "Gear",
                                subcategoryId = 0,
                                name = "All Gear",
                                shortName = "All",
                            },
                            new {
                                subcategory = "Building",
                                subcategoryId = 8,
                                name = "Building",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "Explosive",
                                subcategoryId = 3,
                                name = "Explosive",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "Melee",
                                subcategoryId = 1,
                                name = "Melee",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "Musical",
                                subcategoryId = 6,
                                name = "Musical",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "Navigation",
                                subcategoryId = 5,
                                name = "Navigation",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "PowerUp",
                                subcategoryId = 4,
                                name = "Power Up",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "Ranged",
                                subcategoryId = 2,
                                name = "Ranged",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "Social",
                                subcategoryId = 7,
                                name = "Social",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "Transport",
                                subcategoryId = 9,
                                name = "Transport",
                                shortName = (string?)null,
                            },
                        },
                        isSearchable = true,
                    },
                    new
                    {
                        category = "Accessories",
                        categoryId = 11,
                        name = "Accessories",
                        orderIndex = 9,
                        subcategories = new List<dynamic>()
                        {
                            new {
                                subcategory = "Accessories",
                                subcategoryId = 19,
                                name = "All Accessories",
                                shortName = "All",
                            },
                            new {
                                subcategory = "Hats",
                                subcategoryId = 9,
                                name = "Hats",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "HairAccessories",
                                subcategoryId = 20,
                                name = "Hair",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "FaceAccessories",
                                subcategoryId = 21,
                                name = "Face",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "NeckAccessories",
                                subcategoryId = 22,
                                name = "Neck",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "ShoulderAccessories",
                                subcategoryId = 23,
                                name = "Shoulder",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "FrontAccessories",
                                subcategoryId = 24,
                                name = "Front",
                                shortName = (string?)null,
                            },
                            new {
                                subcategory = "BackAccessories",
                                subcategoryId = 25,
                                name = "Back",
                                shortName = (string?)null,
                            },
                            new{
                                subcategory = "WaistAccessories",
                                subcategoryId = 26,
                                name = "Waist",
                                shortName = (string?)null,
                            },
                        },
                        isSearchable = true,
                    },
                    new
                    {
                        category = "AvatarAnimations",
                        categoryId = 12,
                        name = "Avatar Animations",
                        orderIndex = 10,
                        subcategories = new[]
                        {
                            new
                            {
                                subcategory = "AnimationBundles",
                                subcategoryId = 38,
                                name = "Bundles",
                                shortName = (string?)null
                            },
                            new
                            {
                                subcategory = "EmoteAnimations",
                                subcategoryId = 39,
                                name = "Emotes",
                                shortName = (string?)null
                            }
                        },
                        isSearchable = true
                    }
                },
                genres = new List<dynamic>()
                {
                    new { genre = 13, name = "Building", isSelected = false },
                    new { genre = 5, name = "Horror", isSelected = false },
                    new { genre = 1, name = "Town and City", isSelected = false },
                    new { genre = 11, name = "Military", isSelected = false },
                    new { genre = 9, name = "Comedy", isSelected = false },
                    new { genre = 2, name = "Medieval", isSelected = false },
                    new { genre = 7, name = "Adventure", isSelected = false },
                    new { genre = 3, name = "Sci-Fi", isSelected = false },
                    new { genre = 6, name = "Naval", isSelected = false },
                    new { genre = 14, name = "FPS", isSelected = false },
                    new { genre = 15, name = "RPG", isSelected = false },
                    new { genre = 8, name = "Sports", isSelected = false },
                    new { genre = 4, name = "Fighting", isSelected = false },
                    new { genre = 10, name = "Western", isSelected = false },
                },
                sortMenu = new
                {
                    sortOptions = new List<dynamic>()
                    {
                        new
                        {
                            sortType = 0,
                            sortOrder = 2,
                            name = "Relevance",
                            isSelected = false,
                            hasSubMenu = false,
                            isPriceRelated = false,
                        },
                        /*
                        {
                            sortType = 1,
                            sortOrder = 2,
                            name = "Most Favorited",
                            isSelected = false,
                            hasSubMenu = true,
                            isPriceRelated = false,
                        },
                        {
                            sortType = 2,
                            sortOrder = 2,
                            name = "Bestselling",
                            isSelected = false,
                            hasSubMenu = true,
                            isPriceRelated = false,
                        },
                        */
                        new {
                            sortType = 3,
                            sortOrder = 2,
                            name = "Recently Updated",
                            isSelected = false,
                            hasSubMenu = false,
                            isPriceRelated = false,
                        },
                        new {
                            sortType = 5,
                            sortOrder = 2,
                            name = "Price (High to Low)",
                            isSelected = false,
                            hasSubMenu = false,
                            isPriceRelated = true,
                        },
                        new {
                            sortType = 4,
                            sortOrder = 1,
                            name = "Price (Low to High)",
                            isSelected = false,
                            hasSubMenu = false,
                            isPriceRelated = true,
                        },
                    },
                    sortAggregations = new List<dynamic>(){
                        new {
                            sortAggregation = 5,
                            name = "All Time",
                            isSelected = false,
                            hasSubMenu = false,
                            isPriceRelated = false,
                        },
                        new {
                            sortAggregation = 3,
                            name = "Past Week",
                            isSelected = false,
                            hasSubMenu = false,
                            isPriceRelated = false,
                        },
                        new {
                            sortAggregation = 1,
                            name = "Past Day",
                            isSelected = false,
                            hasSubMenu = false,
                            isPriceRelated = false,
                        },
                    },
                },
                creatorFilters = new List<dynamic>() {
                    new { userId = 0, name = "All Creators", isSelected = false },
                    new { userId = 1, name = "Roblox", isSelected = false },
                },
                priceFilters = new List<dynamic>() {
                    new {
                        currencyType = 0,
                        name = "Any Price",
                        excludePriceSorts = false,
                    },
                    new { currencyType = 3, name = "R$?", excludePriceSorts = false },
                    new { currencyType = 5, name = "Free", excludePriceSorts = true },
                },
            };
        }

        [HttpGet("items")]
        public async Task<SearchResponse> SearchItems(string? category, string? subcategory, string? sortType, string? keyword, string? cursor, int limit = 10, CreatorType? creatorType = null, long? creatorTargetId = null, bool includeNotForSale = false, string? _genreFilterCsv = null)
        {
            var request = new CatalogSearchRequest()
            {
                category = category,
                keyword = keyword,
                subcategory = subcategory,
                sortType = sortType,
                cursor = cursor,
                limit = limit,
                creatorType = creatorType,
                creatorTargetId = creatorTargetId,
                includeNotForSale = includeNotForSale,
                genres = _genreFilterCsv?.Split(",").Select(Enum.Parse<Genre>),
            };
            if (request.limit is > 100 or < 1) request.limit = 10;
            return await services.assets.SearchCatalog(request);
        }

        [HttpGet("items/details")]
        public async Task<RobloxCollection<MultiGetEntry>> SearchItemsDetails([FromQuery(Name = "model.category")] string? category, [FromQuery(Name = "model.subcategory")] string? subcategory, [FromQuery(Name = "model.sortType")] string? sortType, [FromQuery(Name = "model.maxPrice")] int? maxPrice, [FromQuery(Name = "model.minPrice")] int? minPrice, string? keyword = null, string? cursor = null, int limit = 10, CreatorType? creatorType = null, long? creatorTargetId = null, bool includeNotForSale = false, string? _genreFilterCsv = null)
        {
            var subcatRedir = subcategoryRedirect(subcategory);
            var normSorts = normalizeSorts(sortType);
            var request = new CatalogSearchRequest()
            {
                category = category,
                keyword = keyword,
                subcategory = subcatRedir,
                sortType = normSorts,
                cursor = cursor,
                limit = 1000, // force high num since client keeps requesting only 30?
                creatorType = creatorType,
                creatorTargetId = creatorTargetId,
                includeNotForSale = includeNotForSale,
                maxPrice = maxPrice,
                minPrice = minPrice,
                genres = _genreFilterCsv?.Split(",").Select(Enum.Parse<Genre>),
            };
            if (request.limit < 1) request.limit = 10;
            if (request.limit > 1000) request.limit = 1000;
            var searchResp = await services.assets.SearchCatalog(request);
            if (searchResp?.data == null || !searchResp.data.Any())
            {
                return new RobloxCollection<MultiGetEntry>()
                {
                    data = Array.Empty<MultiGetEntry>()
                };
            }

            var ids = searchResp.data.Select(c => c.id).ToList();
            var details = (await services.assets.MultiGetInfoById(ids)).ToList();
            var detailsById = details.ToDictionary(d => d.id);
            var ordered = ids.Where(id => detailsById.ContainsKey(id)).Select(id => detailsById[id]).ToList();

            return new RobloxCollection<MultiGetEntry>()
            {
                data = ordered,
            };
        }

        private static string? subcategoryRedirect(string? subcategory)
        {
            if (string.IsNullOrEmpty(subcategory)) return subcategory;
            switch (subcategory.Trim().ToLowerInvariant())
            {
                case "bundles":
                    return "packages";
                 default:
                     return subcategory;
             }
         }

        private static string? normalizeSorts(string? sortType)
        {
            if (string.IsNullOrEmpty(sortType)) return "3";
            var s = sortType.Trim().ToLowerInvariant();
            if (s == "0" || s == "3" || s == "4" || s == "5" || s == "100")
                return s;

            return s switch
            {
                "pricedesc" => "5",
                "priceasc" => "4",
                "updated" => "3",
                "favorited" => "100",
                "relevance" => "0",
                _ => s
            };
        }
    }
}