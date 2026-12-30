using Aisaka.DataAccess;
using Aisaka.DataAccess.Entities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

// TODO(paranoia) 8/19/2026
// Services project is deprecated 
// and would be eventually replaced when we finish rewritting everything to its separate projects.
using Aisaka.Services;
namespace Aisaka.Economy
{
    public class PromoCodesService : IPromoCodesService
    {
        private readonly IPromoCodesRepository _promoCodesRepository;
        private readonly IPromoCodeRedemptionsRepository _redemptionsRepository;
        private readonly IPromoCodeAwardsRepository _awardsRepository;
        private readonly AisakaDbContext context;

        public PromoCodesService(
            IPromoCodesRepository promoCodesRepository,
            IPromoCodeRedemptionsRepository redemptionsRepository,
            IPromoCodeAwardsRepository awardsRepository,
            AisakaDbContext aisakaDbContext)
        {
            _promoCodesRepository = promoCodesRepository;
            _redemptionsRepository = redemptionsRepository;
            _awardsRepository = awardsRepository;
            context = aisakaDbContext;
        }

        public async Task<PromoCode> CreatePromoCode(string code, DateTime startDate, DateTime endDate, bool isEnabled = true)
        {
            if (string.IsNullOrWhiteSpace(code))
                throw new Exception("'code' cannot be null or whitespace!");

            if (startDate >= endDate)
                throw new Exception("'startDate' must be before 'endDate'!");

            var existing = await _promoCodesRepository.GetByCode(code);
            if (existing != null)
                throw new Exception(string.Format("Promo code '{0}' already exists!", code));

            var promoCode = new PromoCode
            {
                Code = code,
                IsEnabled = isEnabled,
                StartDate = startDate,
                EndDate = endDate,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _promoCodesRepository.Insert(promoCode);
            return promoCode;
        }

        public async Task<PromoCode?> GetPromoCode(long id)
        {
            return await _promoCodesRepository.Get(id);
        }

        public async Task<PromoCode?> GetPromoCodeByCode(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                throw new Exception("'code' cannot be null or whitespace!");

            return await _promoCodesRepository.GetByCode(code);
        }

        public async Task<List<PromoCode>> GetPromoCodes(int page, int pageSize)
        {
            return await _promoCodesRepository.GetAll(page, pageSize);
        }

        public async Task<long> GetPromoCodeCount()
        {
            return await _promoCodesRepository.GetTotalCount();
        }

        public async Task UpdatePromoCode(long id, string? code, DateTime? startDate, DateTime? endDate, bool? isEnabled)
        {
            var promoCode = await _promoCodesRepository.Get(id);
            if (promoCode == null)
                throw new Exception(string.Format("Promo code with id '{0}' not found!", id));

            if (code != null)
            {
                if (string.IsNullOrWhiteSpace(code))
                    throw new Exception("'code' cannot be null or whitespace!");

                var existing = await _promoCodesRepository.GetByCode(code);
                if (existing != null && existing.Id != id)
                    throw new Exception(string.Format("Promo code '{0}' already exists!", code));

                promoCode.Code = code;
            }

            if (startDate.HasValue)
                promoCode.StartDate = startDate.Value;

            if (endDate.HasValue)
                promoCode.EndDate = endDate.Value;

            if (isEnabled.HasValue)
                promoCode.IsEnabled = isEnabled.Value;

            if (startDate.HasValue || endDate.HasValue)
            {
                if (promoCode.StartDate >= promoCode.EndDate)
                    throw new Exception("'startDate' must be before 'endDate'!");
            }

            promoCode.UpdatedAt = DateTime.UtcNow;
            await _promoCodesRepository.Update(promoCode);
        }

        public async Task DeletePromoCode(long id)
        {
            var promoCode = await _promoCodesRepository.Get(id);
            if (promoCode == null)
                throw new Exception(string.Format("Promo code with id '{0}' not found!", id));

            await _promoCodesRepository.Delete(id);
        }

        public async Task<PromoCodeRedemption?> RedeemPromoCode(string code, long userId)
        {
            if (string.IsNullOrWhiteSpace(code))
                throw new Exception("'code' cannot be null or whitespace!");

            var promoCode = await _promoCodesRepository.GetByCode(code);
            if (promoCode == null)
                throw new Exception("Invalid promocode");

            if (!promoCode.IsEnabled)
                throw new Exception("Invalid promocode");

            var now = DateTime.UtcNow;
            if (now < promoCode.StartDate)
                throw new Exception("Invalid promocode");

            if (now > promoCode.EndDate)
               throw new Exception("Invalid promocode");

            var alreadyRedeemed = await _redemptionsRepository.HasUserRedeemed(promoCode.Id, userId);
            if (alreadyRedeemed)
                throw new Exception("You have already redeemed promocode");

            using var transaction = await context.Database.BeginTransactionAsync();
            try
            {
                var redemption = new PromoCodeRedemption
                {
                    PromoCodeID = promoCode.Id,
                    UserID = userId,
                    CreatedAt = DateTime.UtcNow,
                    UpdatedAt = DateTime.UtcNow
                };

                await _redemptionsRepository.Insert(redemption);

                await AwardPrizes(promoCode.Id, userId);

                await transaction.CommitAsync();
                return redemption;
            }
            catch (DbUpdateException ex) when (ex.InnerException is NpgsqlException { SqlState: "23505" })
            {
                await transaction.RollbackAsync();
                throw new Exception("You have already redeemed promocode");
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<List<PromoCodeRedemption>> GetRedemptions(long promoCodeId)
        {
            return await _redemptionsRepository.GetByPromoCodeId(promoCodeId);
        }

        public async Task<List<PromoCodeRedemption>> GetUserRedemptions(long userId)
        {
            return await _redemptionsRepository.GetByUserId(userId);
        }

        public async Task<long> GetRedemptionCount(long promoCodeId)
        {
            return await _redemptionsRepository.GetCountByPromoCodeId(promoCodeId);
        }

        public async Task<bool> HasUserRedeemed(long promoCodeId, long userId)
        {
            return await _redemptionsRepository.HasUserRedeemed(promoCodeId, userId);
        }

        public async Task AddAward(long promoCodeId, int awardType, long awardValue)
        {
            var promoCode = await _promoCodesRepository.Get(promoCodeId);
            if (promoCode == null)
                throw new Exception(string.Format("Promo code with id '{0}' not found!", promoCodeId));

            var award = new PromoCodeAward
            {
                PromoCodeID = promoCodeId,
                AwardType = awardType,
                AwardValue = awardValue,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            await _awardsRepository.Insert(award);
        }

        public async Task<List<PromoCodeAward>> GetAwards(long promoCodeId)
        {
            return await _awardsRepository.GetByPromoCodeId(promoCodeId);
        }

        public async Task RemoveAward(long awardId)
        {
            await _awardsRepository.Delete(awardId);
        }

        private async Task AwardPrizes(long promoCodeId, long userId)
        {
            List<PromoCodeAward> awards = await _awardsRepository.GetByPromoCodeId(promoCodeId);
            foreach (var award in awards)
            {
                if (award.AwardType == (int)AwardType.Robux)
                {
                    EconomyService economyService = ServiceProvider.GetOrCreate<EconomyService>();
                    await economyService.IncrementCurrency(Models.Assets.CreatorType.User, userId, Models.Economy.CurrencyType.Robux, award.AwardValue);
                }
                else if (award.AwardType == (int)AwardType.Asset)
                {
                    await context.UserAssets.AddAsync(new UserAsset()
                    {
                        UserId = userId,
                        AssetId = award.AwardValue,
                        Serial = 0
                    });

                }
            }
        }
    }
}
