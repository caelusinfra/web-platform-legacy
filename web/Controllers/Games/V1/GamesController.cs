using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Aisaka.Dto.Games;
using Aisaka.WebCore.Exceptions;
using Aisaka.Models;
using Aisaka.Models.Assets;
using Aisaka.Models.Db;
using Aisaka.Services.Exceptions;
using Type = Aisaka.Models.Assets.Type;
using Aisaka.Services.App.FeatureFlags;

namespace Aisaka.Web.Controllers.Games
{
    [ApiController]
    [Route("/v1/games")]
    [Host("games.caelus.lol")]
    public class GamesControllerV1 : ControllerBase
    {
        [HttpGet]
        public async Task<dynamic> MultiGetUniverseInfo(string universeIds)
        {
            var sp = universeIds.Split(",").Select(long.Parse);
            var result = await services.games.MultiGetUniverseInfo(sp);
            return new
            {
                data = result,
            };
        }

        [HttpGet("sorts")]
        public async Task<dynamic> GetGameSorts(string? gameSortsContext)
        {
            var sorts = new Dictionary<string, dynamic>()
            {
                {
                    "popular", new
                    {
                        token = "popular",
                        name = "popular",
                        displayName = "Popular",
                    }
                },
                {
                    "recent", new
                    {
                        token = "recent",
                        name = "Recent",
                        displayName = "Recent",
                    }
                },
                {
                    "mostFavorited", new
                    {
                        token = "mostFavorited",
                        name = "Most Favorited",
                        displayName = "Most Favorited",
                    }
                },
                {
                    "recentlyUpdated", new
                    {
                        token = "recentlyUpdated",
                        name = "Recently Updated",
                        displayName = "Recently Updated",
                    }
                },
                {
                    "recentlyCreated", new
                    {
                        token = "recentlyCreated",
                        name = "Recently Created",
                        displayName = "Recently Created",
                    }
                },
            };

            var results = new List<dynamic>();
            if (gameSortsContext == "HomeSorts")
            {
                if (userSession == null)
                    throw new ForbiddenException();
                // we need to check if player actually has anything recent before showing recent sort
                var recent = await services.games.GetRecentGames(userSession.userId, 1);
                if (recent.Any())
                {
                    results.Add(sorts["recent"]);
                    results.Add(sorts["popular"]);
                    // results.Add(sorts["mostFavorited"]);
                }
            }
            else
            {
                results.Add(sorts["popular"]);
                results.Add(sorts["mostFavorited"]);
                results.Add(sorts["recentlyUpdated"]);
                // results.Add(sorts["recentlyCreated"]);
            }

            return new
            {
                sorts = results.Select(c => new
                {
                    c.token,
                    c.name,
                    c.displayName,
                    getSetTypeId = 0,
                    gameSetTargetId = 0,
                    timeOptionsAvailable = false,
                    genreOptionsAvailable = false,
                    numberOfRows = 1,
                    numberOfGames = 0,
                    isDefaultSort = true,
                    contextUniverseId = (long?)null,
                    contextCountryRegionId = (int?)null,
                    tokenExpiryInSeconds = 86400,
                }),
            };
        }

        [HttpGet("list"), EnableRateLimiting(Aisaka.WebCore.Middleware.RateLimitPolicies.Strict)]
        public async Task<dynamic> GetGamesList(string? sortToken, int maxRows = 10, Genre? genre = null, string? keyword = null)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.GamesEnabled);
            if (maxRows is > 100 or < 1) maxRows = 10;
            var result = await services.games.GetGamesList(userSession?.userId, sortToken, maxRows, genre, keyword);
            return new
            {
                games = result,
            };
        }

        private static Regex numberRegex { get; } = new("([0-9]+)");

        [HttpGet("multiget-playability-status")]
        public dynamic MultiGetPlayabilityStatus()
        {
            var ids = HttpContext.Request.QueryString.Value;
            return numberRegex.Matches(ids).Select(c => long.Parse(c.Value)).Distinct().Select(c => new
            {
                playabilityStatus = "Playable",
                isPlayable = true,
                universeId = c,
            });
        }

        //idgaf
        [HttpGet("{universeId:long}/social-links/list")]
        public dynamic GetSocialLinks()
        {
            return new
            {
                data = new List<int>(),
            };
        }

        [HttpGet("recommendations/game/{universeId:long}")]
        public async Task<dynamic> GetRecommendedGames(long universeId, int maxRows = 6)
        {
            FeatureFlags.FeatureCheck(FeatureFlag.GamesEnabled);
            if (maxRows is > 100 or < 1) maxRows = 10;
            // todo: actually add recommendeds
            var result = await services.games.GetGamesList(safeUserSession.userId, "popular", maxRows, null, null);
            return new
            {
                games = result,
            };
        }

        [HttpGet("multiget-place-details")]
        public async Task<IEnumerable<PlaceEntry>> MultiGetPlaceDetails(string placeIds)
        {
            return await services.games.MultiGetPlaceDetails(placeIds.Split(",").Select(long.Parse));
        }

        [HttpGet("votes")]
        public async Task<dynamic> GetGameVotes(string universeIds)
        {
            var ids = universeIds.Split(",").Select(long.Parse).Distinct().ToList();
            if (ids.Count is < 1 or > 100)
                throw new RobloxException(400, 0, "BadRequest");
            var uni = (await services.games.MultiGetUniverseInfo(ids)).ToList();
            var votesByPlace = await services.assets.MultiGetVotesForAssets(uni.Select(u => u.rootPlaceId));

            var result = new List<dynamic>();
            foreach (var item in uni)
            {
                votesByPlace.TryGetValue(item.rootPlaceId, out var votes);
                result.Add(new
                {
                    id = item.id,
                    upVotes = votes?.upVotes ?? 0,
                    downVotes = votes?.downVotes ?? 0,
                });
            }

            return new
            {
                data = result,
            };
        }

        [HttpGet("{universeId:long}/votes")]
        public async Task<dynamic> GetUniverseVotes(long universeId)
        {
            var rootPlace = await services.games.GetRootPlaceId(universeId);
            var votes = await services.assets.GetVoteForAsset(rootPlace);
            return new
            {
                id = universeId,
                upVotes = votes.upVotes,
                downVotes = votes.downVotes,
            };
        }

        [HttpPatch("{universeId:long}/user-votes")]
        public async Task VoteOnUniverse(long universeId, [Required, FromBody] VoteRequest request)
        {
            var uni = (await services.games.MultiGetUniverseInfo(new[] { universeId })).FirstOrDefault();
            await services.assets.VoteOnAsset(uni.rootPlaceId, safeUserSession.userId, request.vote);
        }

        [HttpGet("{universeId:long}/votes/user")]
        public async Task<dynamic> GetUniverseVotesForUser(long universeId)
        {
            if (userSession == null)
            {
                return new
                {
                    canVote = false,
                    userVote = (bool?)null,
                    reasonForNotVoteable = "AuthenticationRequired",
                };
            }

            var rootPlace = await services.games.GetRootPlaceId(universeId);

            var details = await services.assets.GetAssetCatalogInfo(rootPlace);
            if (details.assetType != Type.Place)
            {
                return new
                {
                    canVote = false,
                    userVote = (bool?)null,
                    reasonForNotVoteable = "InvalidUniverseId",
                };
            }

            var userId = safeUserSession.userId;

            var hasVisited = await services.assets.HasUserVisitedPlacePublic(userId, rootPlace);
            if (!hasVisited)
            {
                return new
                {
                    canVote = false,
                    userVote = (bool?)null,
                    reasonForNotVoteable = "HasNotVisited",
                };
            }

            if (await services.assets.GetVotesForUser(userId, TimeSpan.FromMinutes(5)) >= 10)
            {
                return new
                {
                    canVote = false,
                    userVote = (bool?)null,
                    reasonForNotVoteable = "Too many attempts to vote. Try again later.",
                };
            }

            if (await services.assets.GetVotesForUser(userId, TimeSpan.FromDays(1)) >= 100)
            {
                return new
                {
                    canVote = false,
                    userVote = (bool?)null,
                    reasonForNotVoteable = "Too many attempts to vote today.",
                };
            }

            if (await services.assets.GetVotesForPlace(rootPlace, TimeSpan.FromDays(1)) >= 100)
            {
                return new
                {
                    canVote = false,
                    userVote = (bool?)null,
                    reasonForNotVoteable = "Too many attempts to vote on this game today.",
                };
            }

            var vote = await services.assets.GetUserVoteForAsset(rootPlace, userId);
            bool? userVote = null;
            if (vote != null)
                userVote = vote == AssetVoteType.Upvote;

            return new
            {
                canVote = true,
                userVote = userVote,
                reasonForNotVoteable = "",
            };
        }

        [HttpGet("{universeId:long}/favorites")]
        public async Task<dynamic> GetUniverseFavorite(long universeId)
        {
            if (userSession == null)
            {
                return new
                {
                    isFavorited = false,
                };
            }

            var rootPlace = await services.games.GetRootPlaceId(universeId);
            var fav = await services.assets.GetFavoriteStatus(safeUserSession.userId, rootPlace);

            return new
            {
                isFavorited = fav != null,
            };
        }

        [HttpGet("{universeId:long}/game-passes")]
        public async Task<RobloxCollectionPaginated<UniverseGamePassEntry>> GetUniverseGamePasses(long universeId, long? unfiltered = 0, SortOrder? sortOrder = SortOrder.Asc, int? limit = 10, string? cursor = null)
        {
            if (limit is > 100 or < 1) limit = 10;
            int offset = int.Parse(cursor ?? "0");
            bool includeNotForSale = unfiltered.GetValueOrDefault() != 0;
            var result = (await services.games.GetGamePassesForUniverse(
                universeId,
                limit ?? 10,
                offset,
                userSession?.userId,
                sortOrder ?? SortOrder.Asc,
                includeNotForSale)).ToList();

            return new RobloxCollectionPaginated<UniverseGamePassEntry>()
            {
                nextPageCursor = result.Count >= limit ? (offset+limit).ToString(): null,
                previousPageCursor = offset >= limit ? (offset-limit).ToString() : null,
                data = result,
            };
        }

        [HttpGet("{universeId:long}/media")]
        public dynamic GetUniverseMedia(long universeId)
        {
            return new { data = new List<object>() };
        }
        
        [HttpGet("game-passes/{assetId:long}")]
        public async Task<GamePassDetails> GetGamePassInfo(long assetId)
        {
            var details = await services.games.GetGamePassDetails(assetId);
            if (details == null)
                throw new RobloxException(404, 0, "Game pass not found");
            return details;
        }
    }
}