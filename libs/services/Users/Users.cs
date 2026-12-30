using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using Dapper;
using Aisaka.Dto;
using Aisaka.Dto.Assets;
using Aisaka.Dto.Economy;
using Aisaka.Dto.Users;
using Aisaka.Exceptions.Services.Users;
using Aisaka.Libraries;
using Aisaka.Libraries.Password;
using Aisaka.Logging;
using Aisaka.Metrics;
using Aisaka.Models.Assets;
using Aisaka.Models.Db;
using Aisaka.Models.Economy;
using Aisaka.Models.Staff;
using Aisaka.Models.Users;
using Aisaka.Services.DbModels;
using Aisaka.Services.Exceptions;
using Aisaka.Services.App.FeatureFlags;
using MultiGetEntry = Aisaka.Dto.Users.MultiGetEntry;
using Type = Aisaka.Models.Assets.Type;

namespace Aisaka.Services;

public partial class UsersService : ServiceBase, IService
{
    public async Task<bool> IsNameAvailableForNameChange(long contextUserId, string username)
    {
        var alreadyInUse = await db.QuerySingleOrDefaultAsync("SELECT username FROM \"user\" WHERE lower(username) = lower(:name)",
            new { name = username });
        if (alreadyInUse != null) return false;

        var usedByAnyoneExcludingContextUser =
            await db.QueryAsync<PreviousUsernameEntries>(
                "SELECT username, user_id as userId from user_previous_username WHERE username ilike :name AND user_id <> :contextUserId",
                new { name = username, contextUserId });
        if (usedByAnyoneExcludingContextUser.Any()) return false; // Someone else already used it.

        return true;
    }

    public async Task<bool> IsNameAvailableForSignup(string username)
    {
        return await IsNameAvailableForNameChange(0, username);
    }

    public async Task<IAsyncDisposable> AcquireEconomyLock(long userId)
    {
        var result = await Cache.redLock.CreateLockAsync("EconomyLockV2:User:" + userId, TimeSpan.FromSeconds(5));
        if (!result.IsAcquired)
            throw new LockNotAcquiredException();
        return result;
    }

    public async Task<IAsyncDisposable> AcquireUserAssetLock(long userAssetId)
    {
        var result = await Cache.redLock.CreateLockAsync("EconomyLockUserAssetV1:UserAssetId:" + userAssetId, TimeSpan.FromSeconds(5));
        if (!result.IsAcquired)
            throw new LockNotAcquiredException();
        return result;
    }

    /// <summary>
    /// Acquire multiple locks and return a CombinedAsyncDisposable (which disposes all locks when disposed).
    /// </summary>
    /// <param name="arrayLength">The amount of times to call cb</param>
    /// <param name="cb">The function to call for each iteration of arrayLength. Must return a disposable lock.</param>
    /// <returns>A <see cref="CombinedAsyncDisposable"/> containing the locks</returns>
    private async Task<CombinedAsyncDisposable> MultiAcquireLock(int arrayLength, Func<int, Task<IAsyncDisposable>> cb)
    {
        var result = new CombinedAsyncDisposable();
        var pendingLocks = new List<Task<IAsyncDisposable>>();
        try
        {
            for (var i = 0; i < arrayLength; i++)
            {
                pendingLocks.Add(cb(i));
            }

            var finished = await Task.WhenAll(pendingLocks);
            result.AddChildren(finished);
            return result;
        }
        catch (Exception)
        {
            foreach (var item in pendingLocks)
            {
                if (!item.IsCompletedSuccessfully || item.Exception != null) continue;
                // This function needs to be very durable, so ignore dispose errors
                try
                {
                    await item.Result.DisposeAsync();
                }
                catch (Exception e)
                {
                    Writer.Info(LogGroup.DistributedLock, "Error releasing distributed lock for MultiAcquireLock after failure. error={0}\n{1}", e.Message, e.StackTrace);
                }
            }
            throw;
        }
    }

    public async Task<CombinedAsyncDisposable> MultiAcquireUserAssetLock(IEnumerable<long> userAssetIds)
    {
        var idsArray = userAssetIds.ToArray();
        return await MultiAcquireLock(idsArray.Length, i => AcquireUserAssetLock(idsArray[i]));
    }

    /// <summary>
    /// VerifyPassword will return true if the password specified matches the password stored in the database for the userId.
    /// </summary>
    /// <param name="userId"></param>
    /// <param name="password"></param>
    /// <returns>True if valid, otherwise false</returns>
    public async Task<bool> VerifyPassword(long userId, string password)
    {
        var dbPass = await db.QuerySingleOrDefaultAsync<PasswordEntry>("SELECT password FROM \"user\" WHERE id = :id", new
        {
            id = userId,
        });
        if (dbPass == null || string.IsNullOrEmpty(dbPass.password)) throw new RecordNotFoundException();
        var hasher = new PasswordHasher();
        return hasher.Verify(dbPass.password, password);
    }

    public async Task UpdatePassword(long userId, string newPassword)
    {
        var hasher = new PasswordHasher();
        var hash = hasher.Hash(newPassword);
        await UpdateAsync("user", userId, new
        {
            password = hash,
        });
    }

    public async Task UnlockAccount(long userId)
    {
        await db.ExecuteAsync("UPDATE \"user\" SET status = :status WHERE id = :id", new
        {
            id = userId,
            status = AccountStatus.Ok,
        });
    }

    public async Task DeleteUser(long userId, bool skipOnlineCheck)
    {
        var p = (await MultiGetPresence(new[] { userId })).First();
        var maxLastOnline = DateTime.UtcNow.Subtract(TimeSpan.FromDays(7));
        if (p.lastOnline > maxLastOnline && !skipOnlineCheck)
        {
            throw new AccountLastOnlineTooRecentlyException();
        }
        var newUsername = "caelus_user_" + userId;
        var transferId = await GetUserIdFromUsername("BadDecisions");
        await InTransaction(async _ =>
        {
            // Delete user
            // todo: is creation date technically private info? should we be deleting that too?
            await db.ExecuteAsync(
                "UPDATE \"user\" SET username = :name, password = '', status = :status, description = '[ Content Deleted ]', online_at = created_at WHERE id = :id",
                new
                {
                    id = userId,
                    name = newUsername,
                    status = AccountStatus.Forgotten,
                });
            // comments
            await db.ExecuteAsync("DELETE FROM asset_comment WHERE user_id = :id", new { id = userId });
            // favorites
            await db.ExecuteAsync("DELETE FROM asset_favorite WHERE user_id = :id", new { id = userId });
            // game votes
            await db.ExecuteAsync("DELETE FROM asset_vote WHERE user_id = :id", new { id = userId });
            // chat messages
            await db.ExecuteAsync("DELETE FROM user_conversation_message WHERE user_id = :id", new { id = userId });
            // chat read receipts
            await db.ExecuteAsync("DELETE FROM user_conversation_message_read WHERE user_id = :id", new { id = userId });
            // statuses
            await db.ExecuteAsync("DELETE FROM user_status WHERE user_id = :id", new { id = userId });
            // messages
            // we have to do both "to" and "from" since "to" messages might contain quote replies
            await db.ExecuteAsync(
                "UPDATE user_message SET subject = '[ Content Deleted ]', body = '[ Content Deleted ]' WHERE user_id_to = :id OR user_id_from = :id",
                new { id = userId });
            // move items to baddecisions
            await db.ExecuteAsync("UPDATE user_asset SET user_id = :id, price = 0 WHERE user_id = :user_id", new
            {
                id = transferId,
                user_id = userId,
            });
            // delete group stuff
            await db.ExecuteAsync("UPDATE group_wall SET content = '[ Content Deleted ]' where user_id = :user_id", new
            {
                user_id = userId,
            });
            await db.ExecuteAsync("UPDATE group_status SET status = '[ Content Deleted ]' WHERE user_id = :user_id", new
            {
                user_id = userId,
            });
            // TODO: Should we be deleting assets, games, and play history?
            // todo: should we delete/lock groups?
            // todo: should we delete transaction? not the entire data, but like clear the user_id or something?
            return 0;
        });
    }

    public async Task<long> GetUserIdFromUsername(string username)
    {
        username = username.Replace("%", "");

        var result = await db.QueryFirstOrDefaultAsync<UserId>(
            @"SELECT id as userId
            FROM ""user""
            WHERE lower(username) = lower(@username)
            ORDER BY id ASC
            LIMIT 1",
            new { username }
        );

        if (result == null || result.userId == 0)
            throw new RecordNotFoundException();

        return result.userId;
    }

    public async Task<bool> IsBadUsername(string usernameToCheck)
    {
        var result = await db.QuerySingleOrDefaultAsync<Total>(
            "SELECT COUNT(*) AS total FROM moderation_bad_username WHERE username ILIKE :name", new
            {
                name = usernameToCheck,
            });
        return result.total != 0;
    }

    public async Task AddBadUsername(string usernameToAdd)
    {
        if (await IsBadUsername(usernameToAdd))
            return;

        await db.ExecuteAsync("INSERT INTO moderation_bad_username (username) VALUES (:name)", new
        {
            name = usernameToAdd,
        });
    }

    public async Task ResetUsername(long userId, long requesterUserId)
    {
        var newName = "caelus_user_" + userId;
        await db.ExecuteAsync(
            "INSERT INTO moderation_bad_username_log (username, user_id, author_id) VALUES (:name, :id, :author)", new
            {
                name = newName,
                id = userId,
                author = requesterUserId,
            });
        await db.ExecuteAsync("UPDATE \"user\" SET username = :name WHERE id = :id", new
        {
            id = userId,
            name = newName,
        });
    }

    private static readonly string[] UsernameCannotStartOrEndWith = {
        "_",
    };

    private static readonly Regex UsernameValidationRegex = new Regex("^[a-zA-Z0-9_]+$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    public async Task<bool> IsUsernameValid(string nameToCheck)
    {
        if (string.IsNullOrEmpty(nameToCheck) || string.IsNullOrWhiteSpace(nameToCheck)) return false;
        if (nameToCheck.Length >= 21 || nameToCheck.Length < 3) return false;
        foreach (var badCharacter in UsernameCannotStartOrEndWith)
        {
            if (nameToCheck.StartsWith(badCharacter) || nameToCheck.EndsWith(badCharacter)) return false;
        }

        if (!UsernameValidationRegex.IsMatch(nameToCheck)) return false;

        if (nameToCheck.Count(c => c == '_') > 1) return false;

        // world filter, removing spaces and other words
        var lowerName = string.Join("", nameToCheck.ToLower().Split(" "));
        if (lowerName.Contains("nigg") || lowerName.Contains("n1gg") || lowerName.Contains("niigg") || lowerName.Contains("n11gg"))
            return false;
        if (lowerName.Contains("porn") || lowerName.Contains("p0rn"))
            return false;
        if (lowerName.Contains("kike") || lowerName.Contains("goy"))
            return false;
        if (lowerName.Contains("tranny") || lowerName.Contains("fag") || lowerName.Contains("goblina") || lowerName.Contains("dyke") || lowerName.Contains("dick") || lowerName.Contains("cock") || lowerName.Contains("c0ck") || lowerName.Contains("d1ck") || lowerName.Contains("hitler") || lowerName.Contains("hitier"))
            return false;

        // mod blocked
        var blocked = await IsBadUsername(nameToCheck);
        if (blocked)
            return false;

        return true;
    }

    public bool IsPasswordValid(string passwordToValidate)
    {
        if (string.IsNullOrEmpty(passwordToValidate) || string.IsNullOrWhiteSpace(passwordToValidate)) return false;
        if (passwordToValidate.Length < 3) return false;
        return true;
    }

    public async Task<IEnumerable<PreviousUsernameEntry>> GetPreviousUsernames(long userId)
    {
        return await db.QueryAsync<PreviousUsernameEntry>(
            "SELECT username as username, created_at as createdAt FROM user_previous_username WHERE user_id = :id", new
            {
                id = userId,
            });

    }

    /// <summary>
    /// Charge the user username price, and change the user's username
    /// </summary>
    /// <param name="userId">The userId to update</param>
    /// <param name="newUsername">The players new username</param>
    /// <param name="oldUsername">The players previous username</param>
    /// <exception cref="NotEnoughRobuxForPurchaseException">User does not have enough Robux to purchase a username change</exception>
    public async Task ChangeUsername(long userId, string newUsername, string oldUsername)
    {
        await InTransaction(async _ =>
        {
            using var ec = ServiceProvider.GetOrCreate<EconomyService>(this);
            var balance = await ec.GetUserBalance(userId);
            if (balance.robux < 1000)
                throw new NotEnoughRobuxForPurchaseException();

            // subtract from balance
            await ec.DecrementCurrency(userId, CurrencyType.Robux, 1000);

            // trans
            await InsertAsync("user_transaction", new
            {
                type = PurchaseType.Purchase,
                currency_type = 1,
                amount = 1000,
                // details
                old_username = oldUsername,
                new_username = newUsername,
                sub_type = TransactionSubType.UsernameChange,
                // user data
                user_id_one = userId,
                user_id_two = 1,
            });
            // insert current username
            await InsertAsync("user_previous_username", new
            {
                username = oldUsername,
                user_id = userId,
            });
            // update user table
            await UpdateAsync("user", userId, new
            {
                username = newUsername,
            });

            return 0;
        });
    }

    public async Task<IEnumerable<UserId>> SearchUsers(string? keyword, int limit, int offset)
    {
        if (string.IsNullOrWhiteSpace(keyword))
            keyword = null;

        if (keyword == null)
        {
            // Just get online users
            return await db.QueryAsync<UserId>(
                "SELECT u.id AS userId from \"user\" u WHERE u.status = :status ORDER BY u.online_at DESC LIMIT :limit OFFSET :offset ", new
                {
                    status = AccountStatus.Ok,
                    limit,
                    offset,
                });
        }

        keyword = "%" + keyword + "%";

        var result =
            await db.QueryAsync<UserId>(
                "SELECT DISTINCT(t.userId) AS userId FROM (SELECT DISTINCT(u.id) as userId FROM \"user\" u WHERE u.username ILIKE :keyword AND u.status = :status UNION SELECT DISTINCT(p.user_id) as userId FROM user_previous_username p INNER JOIN \"user\" u2 ON u2.id = p.user_id WHERE p.username ILIKE :keyword AND u2.status = :status) as t", new
                {
                    status = AccountStatus.Ok,
                    keyword,
                    limit,
                    offset,
                });
        return result;
    }

    public async Task<UserInfo> GetUserById(long userId)
    {
        using var userInfoCache = ServiceProvider.GetOrCreate<GetUserByIdCache>();
        var (exists, cached) = userInfoCache.Get(userId);
        if (exists && cached != null)
            return cached;

        var res = await db.QuerySingleOrDefaultAsync<UserInfo>("SELECT id as userId, username, status as accountStatus, created_at as created, display_name as displayName, description FROM \"user\" WHERE id = :id", new { id = userId });
        if (res == null)
        {
            Aisaka.Logging.Writer.Info(Aisaka.Logging.LogGroup.UsersService, $"GetUserById: {userId} does not exist or is not valid");
            
            userInfoCache.Set(userId, res);
            return res;
        }
        if (userId == 12)
        {
            res.isAdmin = true;
            res.isModerator = true;
        }

        userInfoCache.Set(userId, res);
        return res;
    }

    public async Task<IEnumerable<MultiGetAccountStatusEntry>> MultiGetAccountStatus(IEnumerable<long> userIds)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return Array.Empty<MultiGetAccountStatusEntry>();

        var sql = new SqlBuilder();
        var t = sql.AddTemplate("SELECT id as userId, u.status as accountStatus FROM \"user\" u /**where**/");
        sql.OrWhereMulti("u.id = $1", ids);
        return await db.QueryAsync<MultiGetAccountStatusEntry>(t.RawSql, t.Parameters);
    }

    public async Task<IEnumerable<MultiGetEntry>> MultiGetUsersById(IEnumerable<long> userIds)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return Array.Empty<MultiGetEntry>();

        var sql = new SqlBuilder();
        var t = sql.AddTemplate("SELECT id, u.username as name, u.username as displayName FROM \"user\" u /**where**/");
        sql.OrWhereMulti("u.id = $1", ids);
        return await db.QueryAsync<MultiGetEntry>(t.RawSql, t.Parameters);
    }

    public async Task<IEnumerable<MultiGetEntry>> MultiGetUsersByUsername(IEnumerable<string> usernames)
    {
        var names = usernames.ToList();
        // This function has to check both current and old names
        // Start with current, since it's probably quicker
        var currentData =
            (await MultiGetAsync<MultiGetDbEntry, string>("user", "username", new[] { "username", "id" },
                names, "ILIKE")).ToList();
        var usersNotInList = names.Where(c =>
        {
            return currentData.Find(v => v.username.ToLower() == c.ToLower()) == null;
        }).ToList();
        if (usersNotInList.Count != 0)
        {
            // Find missing users by previous username, in a single query instead of one per name.
            var prevRows = (await db.QueryAsync(
                "SELECT user_previous_username.username as prevname, \"user\".id, \"user\".username FROM user_previous_username LEFT JOIN \"user\" ON \"user\".id = user_previous_username.user_id WHERE user_previous_username.username ILIKE ANY(:usernames)",
                new
                {
                    usernames = usersNotInList,
                })).ToList();
            foreach (var user in usersNotInList)
            {
                var match = prevRows.FirstOrDefault(r => ((string) r.prevname).Equals(user, StringComparison.OrdinalIgnoreCase));
                if (match != null)
                {
                    currentData.Add(new MultiGetDbEntry
                    {
                        username = match.username,
                        id = match.id,
                        requestedUsername = user,
                    });
                }
            }
        }
        return currentData.Select(c => new MultiGetEntry
        {
            id = c.id,
            name = c.username,
            requestedName = c.requestedUsername ?? c.username,
        });
    }

    public async Task<StatusEntry> GetUserStatus(long userId)
    {
        var result = await db.QuerySingleOrDefaultAsync<StatusEntry>(
            "SELECT status FROM user_status WHERE user_id = :user_id ORDER BY id DESC LIMIT 1", new
            {
                user_id = userId,
            });
        if (result == null) return new StatusEntry();
        return result;
    }

    public async Task SetUserStatus(long userId, string? newStatus)
    {
        var currentStatus = await GetUserStatus(userId);
        if (currentStatus.status == newStatus) return;
        if (string.IsNullOrWhiteSpace(newStatus))
        {
            newStatus = null;
            // If old status is also empty, don't update it
            if (string.IsNullOrWhiteSpace(currentStatus.status)) return;
        }
        else
        {
            // Validation on non-null status
            if (newStatus.Length > 255) throw new StatusTooLongException();
            if (newStatus.Length <= 3) throw new StatusTooLongException();
        }

        await InsertAsync("user_status", new
        {
            user_id = userId,
            status = newStatus,
        });
    }

    public async Task SetUserDescription(long userId, string newDescription)
    {
        await db.ExecuteAsync("UPDATE \"user\" SET description = :description WHERE id = :id", new
        {
            id = userId,
            description = newDescription,
        });
        using (var s = ServiceProvider.GetOrCreate<GetUserByIdCache>())
        {
            s.Remove(userId);
        }
    }

    private static string redisKeyPrefix = "sess:v1:";

    /// <summary>
    /// Create a session for the user. Returns the session id.
    /// </summary>
    /// <param name="userId"></param>
    /// <returns></returns>
    public async Task<string> CreateSession(long userId)
    {
        var sess = new SessionEntry
        {
            userId = userId,
            createdAt = DateTime.UtcNow,
        };
        var serialized = JsonSerializer.Serialize(sess);
        var id = Guid.NewGuid().ToString();
        await redis.StringSetAsync(redisKeyPrefix + id, serialized);
        return id;
    }

    public async Task DeleteSession(string sessionId)
    {
        await redis.KeyDeleteAsync(redisKeyPrefix + sessionId);
        using var sess = ServiceProvider.GetOrCreate<UserSessionsCache>();
        sess.Remove(sessionId);
    }

    public async Task<DateTime?> GetSessionExpiration(long userId)
    {
        var result = await db.QuerySingleOrDefaultAsync<UserSessionExpirationEntry>("SELECT session_expired_at as sessionExpiredAt FROM \"user\" WHERE id = :id", new
        {
            id = userId,
        });
        return result?.sessionExpiredAt;
    }

    public async Task ExpireAllSessions(long userId)
    {
        await db.ExecuteAsync("UPDATE \"user\" SET session_expired_at = :session_expired_at WHERE id = :id", new
        {
            id = userId,
            session_expired_at = DateTime.UtcNow,
        });
    }

    public async Task<SessionEntry> GetSessionById(string sessionId)
    {
        using var sessCache = ServiceProvider.GetOrCreate<UserSessionsCache>();
        SessionEntry? mySess;
        var (exists, cached) = sessCache.Get(sessionId);
        if (exists)
        {
            mySess = cached;
        }
        else
        {
            var result = await redis.StringGetAsync(redisKeyPrefix + sessionId);
            if (result == null)
                throw new RecordNotFoundException();

            mySess = JsonSerializer.Deserialize<SessionEntry>(result);
            sessCache.Set(sessionId, mySess);

            if (mySess != null)
            {
                var expiration = await GetSessionExpiration(mySess.userId);
                if (expiration != null)
                {
                    // if created before expiration time, consider the session invalid
                    if (mySess.createdAt < expiration)
                    {
                        throw new RecordNotFoundException();
                    }
                }
            }
        }
        // If null, or created over a year ago, then force user to login again
        var consideredExpiredOnOrAfter = DateTime.UtcNow.Subtract(TimeSpan.FromDays(365));
        if (mySess == null || mySess.createdAt <= consideredExpiredOnOrAfter)
        {
            throw new RecordNotFoundException();
        }

        return mySess;
    }

    public async Task<bool> IsDiscordUsed(long discordId)
    {
        var result = await db.QuerySingleOrDefaultAsync<Total>("SELECT COUNT(*) AS total FROM user_discord WHERE discord_id = :discord_id", new
        {
            discord_id = discordId,
        });
        return result.total > 0;
    }

    public async Task<bool> IsUserDiscordLinked(long userId)
    {
        var result = await db.QuerySingleOrDefaultAsync<Total>("SELECT COUNT(*) AS total FROM user_discord WHERE user_id = :user_id", new
        {
            user_id = userId,
        });
        return result.total > 0;
    }

    public async Task<bool> LinkDiscord(long userId, long discordId)
    {
        var rows = await db.ExecuteAsync(
            "INSERT INTO user_discord (user_id, discord_id) VALUES (:user_id, :discord_id) ON CONFLICT DO NOTHING", new
        {
            user_id = userId,
            discord_id = discordId,
        });
        return rows > 0;
    }

    public async Task<long> GetDiscordIdByUserId(long userId)
    {
        var result = await db.QuerySingleOrDefaultAsync<UserDiscordStatus>("SELECT discord_id as discordId FROM user_discord WHERE user_id = :user_id", new
        {
            user_id = userId,
        });
        return result?.discordId ?? 0;
    }

    public async Task<long> GetUserIdByDiscordId(long discordId)
    {
        var result = await db.QuerySingleOrDefaultAsync<UserDiscordStatus>("SELECT user_id as userId FROM user_discord WHERE discord_id = :discord_id", new
        {
            discord_id = discordId,
        });
        if (result == null) throw new RecordNotFoundException();
        return result.userId;
    }

    public async Task<UserId> CreateUserWithDiscordLink(string username, string password, Gender gender, long discordId)
    {
        return await InTransaction(async _ =>
        {
            var user = await CreateUser(username, password, gender);
            if (!await LinkDiscord(user.userId, discordId))
                throw new DiscordAlreadyLinkedException();
            return user;
        });
    }

    public async Task<UserId> CreateUser    (string username, string password, Gender gender, long? overrideUserId = null)
    {
        if (!Enum.IsDefined(gender))
            throw new ArgumentException(nameof(gender) + " is invalid: " + gender);

        var result = await InTransaction(async _ =>
        {
            // Confirm still doesn't exist
            var nameTaken = await db.QuerySingleOrDefaultAsync("SELECT id FROM \"user\" WHERE lower(username) = lower(:username)",
                new
                {
                    username,
                });
            if (nameTaken != null)
                throw new Exception("Username was taken");

            var hasher = new PasswordHasher();
            long userId;
            if (overrideUserId != null)
            {
                userId = (long)overrideUserId;
                var exists =
                    await db.QuerySingleOrDefaultAsync("SELECT id FROM \"user\" WHERE id = :id", new { id = userId });
                if (exists != null)
                    throw new Exception("UserID is already taken");

                await InsertAsync("user", new
                {
                    username,
                    password = hasher.Hash(password),
                    id = userId,
                });
            }
            else
            {
                var h = hasher.Hash(password);
                userId = await InsertAsync("user", new
                {
                    username,
                    password = h,
                });
            }

            // Account settings
            await InsertAsync("user_settings", "user_id", new
            {
                user_id = userId,
                theme = 1,
                gender = (int)gender,
                private_message_privacy = GeneralPrivacy.All,
                inventory_privacy = InventoryPrivacy.AllUsers,
                trade_privacy = GeneralPrivacy.All,
            });
            // Balance
            await InsertAsync("user_economy", "user_id", new
            {
                user_id = userId,
                balance_robux = 100,
            });

            // Default avatar
            await InsertAsync("user_avatar", "user_id", new
            {
                user_id = userId,
                avatar_type = 1,
                thumbnail_url = (string?)null,
                headshot_thumbnail_url = (string?)null,
                head_color_id = 194,
                torso_color_id = 23,
                right_arm_color_id = 194,
                left_arm_color_id = 194,
                right_leg_color_id = 102,
                left_leg_color_id = 102,
            });

            foreach (var id in Aisaka.Configuration.SignupAssetIds)
            {
                await CreateUserAsset(userId, id);
            }

            return new UserId
            {
                userId = userId,
            };
        });
        // Render outside transaction to prevent deadlock/unnecessary locks
#if !DEBUG
       // using var av = ServiceProvider.GetOrCreate<AvatarService>();
       // await av.RedrawAvatar(result.userId, Aisaka.Configuration.SignupAvatarAssetIds);
#endif
        return result;
    }

    public async Task<long> CreateUserAsset(long userId, long assetId)
    {
        var result =
            await db.QuerySingleOrDefaultAsync(
                "INSERT INTO user_asset (user_id, asset_id) VALUES (:user_id, :asset_id) RETURNING id", new
                {
                    user_id = userId,
                    asset_id = assetId,
                });
        return (long)result.id;
    }

    public async Task DeleteUserAsset(long userId, long assetId)
    {
        await db.ExecuteAsync("DELETE FROM user_asset WHERE user_id = :user_id AND asset_id = :asset_id", new
        {
            user_id = userId,
            asset_id = assetId,
        });
    }

    public async Task<IEnumerable<CollectibleUserAssetEntry>> GetUserAssets(long userId, long assetId)
    {
        var result = await db.QueryAsync<CollectibleUserAssetEntry>(
            "SELECT id as userAssetId, user_id as userId, asset_id as assetId, price, serial, created_at as createdAt, updated_at as updatedAt FROM user_asset WHERE user_id = :user_id AND asset_id = :asset_id",
            new
            {
                user_id = userId,
                asset_id = assetId,
            });
        return result;
    }

    public async Task<int> CountUserAssetsForAsset(long assetId)
    {
        var result = await db.QuerySingleOrDefaultAsync<Total>(
            "SELECT count(*) AS total FROM user_asset WHERE asset_id = :asset_id",
            new
            {
                asset_id = assetId,
            });
        return result.total;
    }

    public async Task<int> CountSoldCopiesForAsset(long assetId)
    {
        var result = await db.QuerySingleOrDefaultAsync<Total>(
            "SELECT COUNT(*) as total FROM user_transaction ut WHERE ut.asset_id = :asset_id AND ut.type = :sale_type AND ut.sub_type = :sub_sale_type",
            new
            {
                asset_id = assetId,
                sale_type = PurchaseType.Purchase,
                sub_sale_type = TransactionSubType.ItemPurchase,
            });
        return result.total;
    }

    public async Task<CollectibleUserAssetEntry> GetUserAssetById(long userAssetId)
    {
        var result = await db.QuerySingleOrDefaultAsync<CollectibleUserAssetEntry>(
            "SELECT id as userAssetId, user_id as userId, asset_id as assetId, price, serial, created_at as createdAt, updated_at as updatedAt FROM user_asset WHERE id = :id",
            new
            {
                id = userAssetId,
            });
        if (result == null) throw new RecordNotFoundException();
        return result;
    }

    public async Task SetPriceOfUserAsset(long userAssetId, long userId, long newPrice)
    {
        if (newPrice < 1 && newPrice != 0)
            throw new ArgumentException("Price must be at least 1 Robux or 0");

        await InTransaction(async _ =>
        {
            await using var userAssetLock = await AcquireUserAssetLock(userAssetId);

            var currentOwner = await GetUserAssetById(userAssetId);
            if (currentOwner.userId != userId)
                throw new RobloxException(401, 0, "Cannot change the price of this item");

            await UpdateAsync("user_asset", userAssetId, new
            {
                price = newPrice,
            });
            return 0;
        });
    }

    public async Task<EconomySummary> GetTransactionSummary(long userId, DateTime minCreationDate)
    {
        var allTransactions = await db.QueryAsync<SummaryEntryDb>(
            "SELECT type, amount, currency_type as currency FROM user_transaction WHERE user_id_one = :user_id AND created_at >= :date", new
            {
                user_id = userId,
                date = minCreationDate,
            });
        var response = new EconomySummary();
        foreach (var item in allTransactions)
        {
            if (item.currency != CurrencyType.Robux)
                continue;
            if (item.type == PurchaseType.Sale)
            {
                response.itemSaleRobux += item.amount;
            }
            else if (item.type == PurchaseType.BuildersClubStipend)
            {
                response.recurringRobuxStipend += item.amount;
            }
            else if (item.type == PurchaseType.GroupPayouts)
            {
                response.groupPayoutRobux += item.amount;
            }
        }

        return response;
    }

    //TODO: make it so users that have once owned an item but no longer do can repurchase
    public async Task<bool> HasUserPurchasedAssetBefore(long userId, long assetId)
    {
        return (await db.QuerySingleOrDefaultAsync<Dto.Total>("SELECT COUNT(*) AS total FROM user_transaction WHERE user_id_one = :user_id AND asset_id = :asset_id AND type = :type AND sub_type = :sub_type", new
        {
            user_id = userId,
            asset_id = assetId,
            type = PurchaseType.Purchase,
            sub_type = TransactionSubType.ItemPurchase,
        })).total > 0;
    }

    private async Task<PurchaseAbuseFailureReason> CanAssetBePurchased(long assetId, long buyerUserId, CurrencyType currency)
    {
        // basic heuristics to detect abusive activity.
        // this function is only for normal purchases. not to be used with uaid purchases.
        // for a similar function, see TradesService.CanTradeBeCompeted()
        // list of things we currently try to detect:
        //  - people alt hoarding newly released collectible items
        using var assets = ServiceProvider.GetOrCreate<AssetsService>(this);
        var details = await assets.GetAssetCatalogInfo(assetId);
        var restrictions = details.itemRestrictions.ToArray();
        var isLimited = restrictions.Contains("Limited") || restrictions.Contains("LimitedUnique");

        // don't check free items
        if (details.isForSale && details.price == 0 && currency == CurrencyType.Robux)
            return PurchaseAbuseFailureReason.Ok;

        var sellerId = details.creatorTargetId;
        // don't check Roblox or UGC items
        if ((sellerId is 1 or 2) && details.creatorType == CreatorType.User && !isLimited)
            return PurchaseAbuseFailureReason.Ok;

        if (details.creatorType == CreatorType.Group)
        {
            // just check group creator for now
            using var groups = ServiceProvider.GetOrCreate<GroupsService>();
            var groupData = await groups.GetGroupById(details.creatorTargetId);
            if (groupData.owner == null)
                return PurchaseAbuseFailureReason.Ok; // TODO
            sellerId = groupData.owner.userId;
        }

        return PurchaseAbuseFailureReason.Ok;
    }

    private async Task BeforePurchase(long userIdBuyer, long assetId)
    {
        // the purpose of this function is so i can be a mini version of zlib.
        const long ownerUserId = 12; // todo: get from appsettings
        if (userIdBuyer == ownerUserId) return;
#if RELEASE
        using var assetService = ServiceProvider.GetOrCreate<AssetsService>(this);
        var info = await assetService.GetAssetCatalogInfo(assetId);
        if (info.itemRestrictions.Contains("Limited") || info.itemRestrictions.Contains("LimitedUnique"))
        {
            var owned = await GetUserAssets(ownerUserId, assetId);
            if (!owned.Any())
            {
                try
                {
                    await PurchaseNormalItem(ownerUserId, assetId, CurrencyType.Robux);
                }
                catch (Exception e)
                {
                    // ignore but log
                    Writer.Info(LogGroup.ItemPurchase, "attempt to buy for admin failed: {0}", e.Message);
                }
            }
        }
#endif
    }

    public async Task PurchaseNormalItem(long userIdBuyer, long assetId, CurrencyType expectedCurrency)
    {
        using var log = Writer.CreateWithId(LogGroup.ItemPurchase);
        log.Info($"PurchaseNormalItem start. buyer={userIdBuyer} assetId={assetId}");
        await BeforePurchase(userIdBuyer, assetId);

        var canPurchase = await CanAssetBePurchased(assetId, userIdBuyer, expectedCurrency);
        if (canPurchase != PurchaseAbuseFailureReason.Ok)
        {
            log.Info("cannot purchase asset. CanAssetBePurchased returned {0}", canPurchase.ToString());
            throw new RobloxException(400, 0, "Cannot purchase asset at this time. Try again later.");
        }
        // Acquire a lock on the assetId before starting
        await using var redLock = await Cache.redLock.CreateLockAsync("PurchaseAsset:" + assetId, TimeSpan.FromSeconds(10));
        if (!redLock.IsAcquired)
            throw new RobloxException(429, 0, "TooManyRequests");
        log.Info($"got PurchaseAsset lock");

        await InTransaction(async _ =>
        {
            // Double check that user still doesn't own item yet
            var ownedCopies = (await GetUserAssets(userIdBuyer, assetId)).ToList();
            if (ownedCopies.Count != 0)
            {
                EconomyMetrics.ReportUserAlreadyOwnsItemDuringPurchase(log.GetLoggedStrings(), userIdBuyer, assetId);
                throw new InternalPurchaseFailureException(InternalPurchaseFailReason.UserAlreadyOwnsBeforePurchase);
            }
            log.Info("owned copies len = {0}", ownedCopies.Count);
            // This is ugly but I can't think of another way
            var assetDetails = await db.QuerySingleOrDefaultAsync<MinimalCatalogEntry>("SELECT id as assetId, is_for_sale as isForSale, price_robux as priceRobux, is_limited as isLimited, is_limited_unique as isLimitedUnique, sale_count as saleCount, serial_count as serialCount, creator_id as creatorId, creator_type as creatorType, offsale_at as offsaleAt, asset_type as assetType FROM asset WHERE id = :id", new
            {
                id = assetId,
            });
            if (assetDetails == null)
                throw new InternalPurchaseFailureException(InternalPurchaseFailReason.AssetDoesNotExist);

            var isExpired = assetDetails.offsaleAt != null && assetDetails.offsaleAt <= DateTime.UtcNow;
            if (!assetDetails.isForSale)
            {
                EconomyMetrics.ReportItemNoLongerForSaleDuringPurchase(log.GetLoggedStrings(), userIdBuyer, assetDetails.assetId);
                throw new InternalPurchaseFailureException(InternalPurchaseFailReason.AssetNotForSale);
            }

            if (isExpired)
                throw new InternalPurchaseFailureException(InternalPurchaseFailReason.AssetExpired);

            using var ec = ServiceProvider.GetOrCreate<EconomyService>(this);
            await using var buyerLock = await ec.AcquireEconomyLock(CreatorType.User, userIdBuyer);

            if (expectedCurrency != CurrencyType.Robux)
            {
                log.Info("tickets gone byebye so i'll treat this purchase as robux");
                expectedCurrency = CurrencyType.Robux;
            }

            // Check balance
            var userBalance = await ec.GetUserBalance(userIdBuyer);
            var balance = userBalance.robux;
            var realPrice = assetDetails.priceRobux;

            // Null means not for sale
            if (realPrice == null)
                throw new InternalPurchaseFailureException(InternalPurchaseFailReason.AssetPriceIsNull);

            if (realPrice is < 0)
                throw new InternalPurchaseFailureException(InternalPurchaseFailReason.AssetPriceLessThanZero);

            if (balance < realPrice)
            {
                EconomyMetrics.ReportUserDoesNotHaveEnoughRobuxDuringPurchase(log.GetLoggedStrings(), userIdBuyer, assetId, balance, assetDetails.priceRobux ?? 0);
                throw new InternalPurchaseFailureException(InternalPurchaseFailReason.BalanceLessThanPrice);
            }
            log.Info("buyer balance = {0} item price = {1}", balance, assetDetails.priceRobux);

            // Not all groups have an economy yet. Create if required.
            if (assetDetails.creatorType == CreatorType.Group)
            {
                await ec.CreateGroupBalanceIfRequired(assetDetails.creatorId);
                log.Info("seller is group, created balance if required");
            }

            // This is the serialNumber the user will get
            int? serialNumber = null;
            if (assetDetails.isLimitedUnique)
            {
                log.Info("item has a serial");

                // If item has a specific copy count that can be sold, confirm it hasn't run out
                var saleCount = await CountSoldCopiesForAsset(assetId);
                if (assetDetails.serialCount != 0 && saleCount >= assetDetails.serialCount)
                {
                    EconomyMetrics.ReportItemStockExhaustedDuringPurchase(log.GetLoggedStrings(), userIdBuyer,
                        assetId, assetDetails.serialCount, saleCount);
                    throw new InternalPurchaseFailureException(InternalPurchaseFailReason.AssetStockExhausted); // Unlikely to be hit
                }
                // User gets saleCount+1 serial number
                serialNumber = saleCount + 1;
                log.Info("give buyer serial = {0} (saleCount = {1})", serialNumber, saleCount);
                // If this would make the asset the final sale, mark as no longer for sale
                if (assetDetails.serialCount != 0 && saleCount + 1 >= assetDetails.serialCount)
                {
                    log.Info("marking item as no longer for sale. serialCount = {0} saleCount = {1}", assetDetails.serialCount, saleCount + 1);
                    await db.ExecuteAsync("UPDATE asset SET is_for_sale = false WHERE id = :id", new
                    {
                        id = assetId,
                    });
                }
            }
            // Create user asset
            var userAssetId = await InsertAsync("user_asset", new
            {
                user_id = userIdBuyer,
                asset_id = assetDetails.assetId,
                serial = serialNumber,
            });
            log.Info("created userAsset id = {0}", userAssetId);
            // If this is a package, we have to grant assetIds
            if (assetDetails.assetType == Type.Package)
            {
                log.Info("this is a package. adding package assets.");
                using var assets = ServiceProvider.GetOrCreate<AssetsService>(this);
                foreach (var id in await assets.GetPackageAssets(assetId))
                {
                    var owned = await GetUserAssets(userIdBuyer, id);
                    if (!owned.Any())
                    {
                        var packageUserAssetId = await InsertAsync("user_asset", new
                        {
                            user_id = userIdBuyer,
                            asset_id = id,
                            serial = (int?)null,
                        });
                        log.Info("added assetId {0} to user: {1}", id, packageUserAssetId);
                    }
                    else
                    {
                        log.Info("user already owns an asset from this package: {0}", id);
                    }
                }
            }
            // Only do economy changes on non-free items
            long amountToSeller = 0;
            if (realPrice != 0)
            {
                // Subtract price from buyer
                Debug.Assert(realPrice != null);
                await ec.DecrementCurrency(CreatorType.User, userIdBuyer, CurrencyType.Robux, realPrice.Value);
                log.Info("currency is Robux");
                log.Info("subtracted amount from buyer. price = {0}", assetDetails.priceRobux);

                amountToSeller = (long)(0.7 * realPrice);
                log.Info("item is not free. amount to seller = {0}", amountToSeller);

                if (amountToSeller <= 0)
                    amountToSeller = 0;

                if (amountToSeller != 0)
                {
                    // Increment seller balance
                    await ec.IncrementCurrency(assetDetails.creatorType, assetDetails.creatorId, CurrencyType.Robux, amountToSeller);
                }
            }

            // Create buyer transaction (Robux)
            var buyerTransaction = await ec.InsertTransaction(new AssetPurchaseTransaction(userIdBuyer, assetDetails.creatorType,
                assetDetails.creatorId, CurrencyType.Robux, realPrice ?? 0, assetDetails.assetId, userAssetId));
            log.Info("created buyerTransaction {0}", buyerTransaction);
            // Create transaction for seller (Robux)
            var sellerTransaction = await ec.InsertTransaction(new AssetSaleTransaction(userIdBuyer, assetDetails.creatorType,
                assetDetails.creatorId, CurrencyType.Robux, amountToSeller, assetDetails.assetId, userAssetId));
            log.Info("created sellerTransaction {0}", sellerTransaction);
            // Increment sales count. Reliability isn't super important here since this is just used for cache.
            using var assetsService = ServiceProvider.GetOrCreate<AssetsService>(this);
            await assetsService.IncrementSaleCount(assetId);
            log.Info("PurchaseItem success");
            // Finally, metrics
            if (assetDetails.priceRobux > 0)
                EconomyMetrics.ReportRobuxVolumeChange(assetDetails.priceRobux.Value);

            return 0;
        });
    }

    private async Task BeforeResalePurchase(long userIdBuyer, long userAssetId)
    {
        // the purpose of this function is so i can be a snipe botter without ddosing my own site >:D
        const long ownerUserId = 12; // todo: get from appsettings
        if (userIdBuyer == ownerUserId) return;
        var data = await GetUserAssetById(userAssetId);
        if (data.userId != ownerUserId && data.price <= 10)
        {
            try
            {
                await PurchaseResellableItem(ownerUserId, userAssetId);
            }
            catch (Exception e)
            {
                // ignore but log
                Writer.Info(LogGroup.ItemPurchase, "attempt to buy for admin failed: {0}", e.Message);
            }
        }
    }

    public async Task<long> GetMaximumCopyCount(long assetId)
    {
        var totalResult = await db.QuerySingleOrDefaultAsync<Dto.Total>("SELECT COUNT(*) as total FROM user_asset WHERE asset_id = :assetId", new
        {
            assetId = assetId,
        });
        var totalInExistence = totalResult.total;
        var maxCopies = (long)Math.Truncate(totalInExistence * 0.1);
        return Math.Clamp(maxCopies, 2, 100);
    }

    public async Task PurchaseResellableItem(long userIdBuyer, long userAssetId)
    {
        var log = Writer.CreateWithId(LogGroup.ItemPurchaseResale);
        log.Info("PurchaseResellableItem start. buyer = {0} userAssetId = {1}", userIdBuyer, userAssetId);
        // UserAsset lock
        await using var userAssetLock = await AcquireUserAssetLock(userAssetId);
        // Buyer lock
        await using var buyerLock = await AcquireEconomyLock(userIdBuyer);

        await InTransaction(async _ =>
        {
            // Double check that everything is still valid
            var userAsset = await GetUserAssetById(userAssetId);
            if (userAsset.price == 0)
                throw new InternalPurchaseFailureException(InternalPurchaseFailReason.UserAssetPriceIsZero);
            if (userAsset.userId == userIdBuyer)
                throw new InternalPurchaseFailureException(InternalPurchaseFailReason.UserAssetBuyerAndSellerAreSame);
            if (userAsset.price < 1)
                throw new InternalPurchaseFailureException(InternalPurchaseFailReason.UserAssetPriceIsLessThanOne);
            log.Info("price = {0} sellerId = {1}", userAsset.price, userAsset.userId);
            var copies = await GetUserAssets(userIdBuyer, userAsset.assetId);
            var maxPossibleCopies = await GetMaximumCopyCount(userAsset.assetId);
            if (copies.Count() >= maxPossibleCopies)
                throw new InternalPurchaseFailureException(InternalPurchaseFailReason
                    .UserWouldExceedMaximumCopiesIfPurchased);

            // Check balance
            using var ec = ServiceProvider.GetOrCreate<EconomyService>(this);
            var buyerBalanceOriginal = await ec.GetUserRobux(userIdBuyer);
            if (buyerBalanceOriginal < userAsset.price)
                throw new InternalPurchaseFailureException(InternalPurchaseFailReason.BalanceLessThanPrice);
            var expectedBuyerBalanceAfterSale = buyerBalanceOriginal - userAsset.price;
            if (expectedBuyerBalanceAfterSale < 0)
                throw new InternalPurchaseFailureException(InternalPurchaseFailReason.BalanceWouldBeLessThanZeroAfterSale);
            var transactionStartTime = DateTime.UtcNow;
            // Transfer the item
            await UpdateAsync("user_asset", userAsset.userAssetId, new
            {
                price = 0,
                user_id = userIdBuyer,
                updated_at = transactionStartTime,
            });
            log.Info("userAsset marked as no longer for sale");
            // Subtract balance from buyer
            await ec.DecrementCurrency(CreatorType.User, userIdBuyer, CurrencyType.Robux, userAsset.price);
            log.Info("subtracted {0} from buyer", userAsset.price);
            // Triple check
            var newBalance = await ec.GetUserRobux(userIdBuyer); ;
            log.Info("buyer new balance = {0}", newBalance);
            if (newBalance != expectedBuyerBalanceAfterSale)
                throw new Exception("Branch 4 (Critical) - Somebody REALLY broke a lock!");
            // Add amount to seller
            var amountToAdd = (long)Math.Floor(0.7 * userAsset.price);
            log.Info("add {0} to seller", amountToAdd);
            if (amountToAdd != 0)
            {
                await ec.IncrementCurrency(CreatorType.User, userAsset.userId, CurrencyType.Robux, amountToAdd);
            }
            log.Info("added {0} to seller", amountToAdd);
            // Update item RAP
            var itemRap = await db.QuerySingleOrDefaultAsync<RecentAveragePrice>("SELECT recent_average_price as recentAveragePrice FROM asset WHERE id = :id",
                new
                {
                    id = userAsset.assetId,
                });
            var nullableRap = itemRap.recentAveragePrice;
            var rap = nullableRap ?? 0;
            log.Info("item old RAP was {0}", rap);
            // From TS: "Math.trunc" is used instead of "Math.floor" since it's what Roblox+ uses, and I'm sure webgl3d knows what the actual Roblox code looks like to calculate RAP
            // let newRap = Math.trunc(currentRap - (currentRap - price) / 10);
            var newRap = rap - (rap - userAsset.price) / 10;
            if (rap == 0)
            {
                // apparently this is what roblox does. Rolimons, Roblox+, etc, all do this
                newRap = userAsset.price;
                log.Info("item had RAP of zero, so new rap = {0}", newRap);
            }
            log.Info("new itemRap = {0}", newRap);
            // Update the RAP
            await db.ExecuteAsync("UPDATE asset SET recent_average_price = :rap WHERE id = :id", new
            {
                id = userAsset.assetId,
                rap = newRap,
            });
            log.Info("item RAP successfully updated");
            // Create history entry for chart
            var id = await InsertAsync("collectible_sale_logs", new
            {
                asset_id = userAsset.assetId,
                amount = userAsset.price,
            });
            log.Info("inserted collectible_sale_logs id = {0}", id);
            // Create transaction for buyer
            var buyerTransaction = await ec.InsertTransaction(new AssetResalePurchaseTransaction(userIdBuyer,
                userAsset.userId, CurrencyType.Robux, userAsset.price, userAsset.assetId, userAsset.userAssetId));
            log.Info("created buyerTransaction id = {0}", buyerTransaction);
            // Create transaction for seller
            var sellerTransaction = await ec.InsertTransaction(new AssetReSaleTransaction(userIdBuyer, userAsset.userId,
                CurrencyType.Robux, amountToAdd, userAsset.assetId, userAsset.userAssetId));
            log.Info("created sellerTransaction id = {0}", sellerTransaction);
            log.Info("purchase success");
            // Finally, metrics
            EconomyMetrics.ReportRobuxVolumeChange(userAsset.price);
            return 0;
        });
    }

    public async Task<IEnumerable<UserAssetForSaleEntry>> GetResellers(long assetId)
    {
        return await db.QueryAsync<UserAssetForSaleEntry>(
             "SELECT user_asset.id as userAssetId, user_asset.user_id as userId, serial as serialNumber, price, asset_id as assetId, \"user\".username FROM user_asset INNER JOIN \"user\" ON \"user\".id = user_asset.user_id WHERE user_asset.price > 0 AND asset_id = :asset_id ORDER BY user_asset.price", new
             {
                 asset_id = assetId,
             });
    }

    private static readonly TimeSpan PresenceCacheTtl = TimeSpan.FromSeconds(15);
    private static string PresenceCacheKey(long userId) => "Presence:V1:User:" + userId;

    private static PresenceEntry BuildPresenceEntry(DbPresenceEntry item)
    {
        var isOnline = item.onlineAt >= DateTime.UtcNow.Subtract(TimeSpan.FromMinutes(5));
        var placeId = item.currentPlaceId;
        var universeId = item.currentUniverseId;

        return new PresenceEntry
        {
            userId = item.userId,
            userPresenceType = placeId != null ? PresenceType.InGame : isOnline ? PresenceType.Online : PresenceType.Offline,
            lastLocation = placeId != null ? "Playing" : "Website",
            rootPlaceId = placeId,
            gameId = universeId, // ? looks to be some kind of guid in roblox, ref https://devforum.roblox.com/t/presence-api-doesnt-return-all-values/3760427
            universeId = universeId,
            placeId = placeId,
            lastOnline = placeId != null ? DateTime.UtcNow : item.onlineAt,
        };
    }

    public async Task<IEnumerable<PresenceEntry>> MultiGetPresence(IEnumerable<long> userIds)
    {
        var ids = userIds.Distinct().ToList();
        if (ids.Count == 0) return Array.Empty<PresenceEntry>();

        var cached = await Task.WhenAll(ids.Select(async id => (id, cachedValue: await redis.StringGetAsync(PresenceCacheKey(id)))));

        var results = new List<PresenceEntry>();
        var missingIds = new List<long>();
        foreach (var (id, cachedValue) in cached)
        {
            if (cachedValue != null)
                results.Add(JsonSerializer.Deserialize<PresenceEntry>(cachedValue)!);
            else
                missingIds.Add(id);
        }

        if (missingIds.Count > 0)
        {
            var sql = new SqlBuilder();
            var t = sql.AddTemplate("SELECT id as userId, online_at as onlineAt, asset_server_player.asset_id as currentPlaceId, ua.universe_id as currentUniverseId FROM \"user\" LEFT JOIN asset_server_player ON asset_server_player.user_id = \"user\".id LEFT JOIN universe_asset ua on asset_server_player.asset_id = ua.asset_id /**where**/ LIMIT 1000");
            sql.OrWhereMulti("\"user\".id = $1", missingIds);

            var data = await db.QueryAsync<DbPresenceEntry>(t.RawSql, t.Parameters);
            var fresh = new Dictionary<long, PresenceEntry>();
            foreach (var item in data)
            {
                fresh[item.userId] = BuildPresenceEntry(item);
            }

            foreach (var entry in fresh.Values)
            {
                results.Add(entry);
                await redis.StringSetAsync(PresenceCacheKey(entry.userId), JsonSerializer.Serialize(entry), PresenceCacheTtl);
            }
        }

        return results;
    }

    public async Task GrantDailyStipendIfDue(long userId)
    {
        var membershipType = await GetUserMembership(userId);
        var metadata = membershipType != null ? MembershipMetadata.GetMetadata(membershipType.membershipType) : MembershipMetadata.GetMetadata(MembershipType.None);
        var robux = metadata.robux;
        
        if (robux == 0)
            return;

        var stipendTimespan =  TimeSpan.FromHours(23).Add(TimeSpan.FromMinutes(55));

        var redisKey = "robux:v2:" + userId;
        if ((await redis.StringGetAsync(redisKey)) != null)
        {
            return;
        }

        // WEB-36
        var l = "BuildersClubStipendLockV2:" + userId;
        await using var robuxLock = await Cache.redLock.CreateLockAsync(l, TimeSpan.FromSeconds(5));
        if (!robuxLock.IsAcquired) return;

        await InTransaction(async trx =>
        {
            var time = DateTime.UtcNow;
            var lastTransaction = await db.QuerySingleOrDefaultAsync<Total>(
                "SELECT COUNT(*) AS total FROM user_transaction WHERE user_id_one = :id AND type = :type AND created_at >= :time", new
                {
                    id = userId,
                    type = PurchaseType.BuildersClubStipend,
                    time = time.Subtract(stipendTimespan),
                }, trx);

            if (lastTransaction.total == 0)
            {
                // increment balance, create transaction
                await db.ExecuteAsync(
                    "UPDATE user_economy SET balance_robux = balance_robux + :amt WHERE user_id = :id", new
                    {
                        id = userId,
                        amt = robux,
                    });
                await InsertAsync("user_transaction", new
                {
                    type = PurchaseType.BuildersClubStipend,
                    user_id_one = userId,
                    user_id_two = 1,
                    currency_type = 1,
                    amount = robux,
                });
                // redis
                await redis.StringSetAsync(redisKey, "{}", stipendTimespan);
            }

            return 0;
        });
    }

    private static readonly TimeSpan OnlineStatusThrottle = TimeSpan.FromSeconds(5);
    private static readonly ConcurrentDictionary<long, DateTime> OnlineStatusUpdatedList = new();

    public bool TrySetOnlineTimeUpdated(long userId)
    {
        var now = DateTime.UtcNow;
        var prev = OnlineStatusUpdatedList.GetOrAdd(userId, now);
        if (prev == now)
            return true;

        if (now - prev < OnlineStatusThrottle)
            return false;
        return OnlineStatusUpdatedList.TryUpdate(userId, now, prev);
    }

    public async Task UpdateOnlineStatus(long userId)
    {
        await db.ExecuteAsync("UPDATE \"user\" SET online_at = :t WHERE id = :id ", new
        {
            t = DateTime.UtcNow,
            id = userId,
        });
        await redis.KeyDeleteAsync(PresenceCacheKey(userId));
    }

    public async Task<IEnumerable<FeedEntry>> MultiGetLatestStatus(IEnumerable<long> userIds, int limit)
    {
        var ids = userIds.ToList();
        if (ids.Count == 0) return Array.Empty<FeedEntry>();
        var q = new SqlBuilder();
        var t = q.AddTemplate("SELECT user_status.id as feedId, user_status.user_id as userId, user_status.status as content, user_status.created_at as createdAt, u.username FROM user_status INNER JOIN \"user\" AS u ON u.id = user_status.user_id /**where**/ order by user_status.created_at DESC LIMIT :limit", new
        {
            limit,
        });
        q.OrWhereMulti("(user_status.user_id = $1 AND user_status.status IS NOT NULL)", ids);

        return (await db.QueryAsync<UserFeedEntryDb>(t.RawSql, t.Parameters)).Select(c => new FeedEntry
        {
            feedId = c.feedId,
            type = CreatorType.User,
            content = c.content,
            created = c.createdAt,
            user = new()
            {
                id = c.userId,
                name = c.username,
            }
        });
    }

    public async Task<UserBanEntry> GetBanData(long userId)
    {
        var result =
            await db.QuerySingleOrDefaultAsync<UserBanEntry>(
                "SELECT created_at as createdAt, expired_at as expiredAt, reason FROM user_ban WHERE user_id = :id ORDER BY id DESC LIMIT 1", new { id = userId });
        if (result is null) throw new RecordNotFoundException();
        return result;
    }

    public async Task DeleteBan(long userId)
    {
        await db.ExecuteAsync("DELETE FROM user_ban WHERE user_id = :user_id", new
        {
            user_id = userId,
        });
        await db.ExecuteAsync("UPDATE \"user\" SET status = :s WHERE id = :id", new
        {
            id = userId,
            s = AccountStatus.Ok,
        });
    }

    private string GetAlertKey()
    {
        return "GlobalAlert:v2";
    }

    public async Task<Alert?> GetGlobalAlert()
    {
        var result = await redis.StringGetAsync(GetAlertKey());
        if (result == null)
            return null;
        return JsonSerializer.Deserialize<Alert>(result);
    }
//gay sex ni
    public async Task SetGlobalAlert(string? newMessage, string? newUrl)
    {
        if (newMessage == null)
        {
            await redis.KeyDeleteAsync(GetAlertKey());
            return;
        }

        await redis.StringSetAsync(GetAlertKey(), JsonSerializer.Serialize(new Alert()
        {
            url = newUrl,
            message = newMessage,
        }));
    }

    private const int UserCreationAllowedAttemptsPerHour = 100;

    public async Task<bool> ShouldAllowCreation(string hashedIpAddress)
    {
        await using var ipAttemptCountLock =
            await Cache.redLock.CreateLockAsync("SignUpIpAttemptLock:v1:" + hashedIpAddress, TimeSpan.FromMinutes(1));
        if (!ipAttemptCountLock.IsAcquired)
            return false;

        var signUpIpKey = "SignUpIpAttempt:v1:" + hashedIpAddress;
        var currentAttemptCount = await redis.StringGetAsync(signUpIpKey);
        var attempts = currentAttemptCount != null ? int.Parse(currentAttemptCount) : 0;
        if (attempts > UserCreationAllowedAttemptsPerHour)
            return false;
        await redis.StringSetAsync(signUpIpKey, (attempts + 1).ToString(), TimeSpan.FromHours(1));

        return true;
    }

    public async Task<UserMembershipEntry> GetUserMembership(long userId)
    {
        var result = await db.QuerySingleOrDefaultAsync<UserMembershipEntry?>(
            "SELECT user_id as userId, membership_type as membershipType, created_at as createdAt, updated_at as updatedAt FROM user_membership WHERE user_id = :user_id", new
            {
                user_id = userId,
            });

        return result;
    }

    /// <summary>
    /// Batch-loads the stored membership for a set of Discord IDs. Only linked accounts that
    /// actually have a membership row are returned (INNER JOIN), so the result is typically far
    /// smaller than the input — used by the Discord bot to reconcile a whole guild in one query.
    /// </summary>
    public async Task<List<DiscordMembershipEntry>> GetMembershipsByDiscordIds(List<long> discordIds)
    {
        if (discordIds.Count == 0)
            return new List<DiscordMembershipEntry>();

        var result = await db.QueryAsync<DiscordMembershipEntry>(
            "SELECT ud.discord_id as discordId, ud.user_id as userId, um.membership_type as membershipType " +
            "FROM user_discord ud " +
            "INNER JOIN user_membership um ON um.user_id = ud.user_id " +
            "WHERE ud.discord_id = ANY(:ids)", new
            {
                ids = discordIds,
            });
        return result.ToList();
    }

    private async Task UpdateMembership(long userId, MembershipType newMembershipType)
    {
        await db.ExecuteAsync(
            "UPDATE user_membership SET membership_type = :type, updated_at = :time WHERE user_id = :user_id", new
            {
                type = newMembershipType,
                time = DateTime.UtcNow,
                user_id = userId,
            });
    }

    private async Task InsertMembership(long userId, MembershipType membershipType)
    {
        await db.ExecuteAsync("INSERT INTO user_membership (user_id, membership_type) VALUES (:user_id, :type)", new
        {
            user_id = userId,
            type = membershipType,
        });
    }

    private async Task<IAsyncDisposable> GetUpdateMembershipLock(long userId)
    {
        var result = await Cache.redLock.CreateLockAsync("UpdateUserMembership:V1:" + userId, TimeSpan.FromSeconds(5));
        if (!result.IsAcquired)
            throw new LockNotAcquiredException();
        return result;
    }

    public async Task InsertOrUpdateMembership(long userId, MembershipType newMembershipType)
    {
        if (!Enum.IsDefined(newMembershipType))
            throw new ArgumentException("Invalid " + nameof(newMembershipType));

        await using var memLock = await GetUpdateMembershipLock(userId);
        await InTransaction(async _ =>
        {
            var exists = await GetUserMembership(userId);
            if (exists != null)
            {
                await UpdateMembership(userId, newMembershipType);
            }
            else
            {
                await InsertMembership(userId, newMembershipType);
            }

            return 0;
        });
    }

    private static Object staffMux { get; } = new();
    private static Dictionary<long, bool> staffDic { get; } = new();

    public async Task<bool> IsUserStaff(long userId)
    {
        lock (staffMux)
        {
            return staffDic.ContainsKey(userId) && staffDic[userId];
        }
    }

    public void SetIsUserStaff(long userId, bool isStaff)
    {
        lock (staffMux)
        {
            if (isStaff)
                staffDic[userId] = true;
            else
                staffDic.Remove(userId);
        }
    }

    public async Task<IEnumerable<UserId>> GetAllStaff()
    {
        return await db.QueryAsync<UserId>(
            "SELECT DISTINCT user_id AS userId FROM user_permission");
    }

    public async Task<IEnumerable<StaffUserPermissionEntry>> GetStaffPermissions(long userId)
    {
        return await db.QueryAsync<StaffUserPermissionEntry>(
            "SELECT user_id as userId, permission FROM user_permission WHERE user_id = :user_id", new
            {
                user_id = userId,
            });
    }

    public async Task AddStaffPermission(long userId, Access permission)
    {
        await db.ExecuteAsync("INSERT INTO user_permission (user_id, permission) VALUES (:user_id, :permission) ON CONFLICT (user_id, permission) DO NOTHING", new
        {
            user_id = userId,
            permission = permission,
        });
    }

    public async Task RemoveStaffPermission(long userId, Access permission)
    {
        await db.ExecuteAsync("DELETE FROM user_permission WHERE user_id = :user_id AND permission = :permission", new
        {
            user_id = userId,
            permission = permission,
        });
    }

    public bool IsThreadSafe()
    {
        return true;
    }

    public bool IsReusable()
    {
        return false;
    }
}
