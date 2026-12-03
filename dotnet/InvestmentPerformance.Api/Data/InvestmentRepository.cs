using InvestmentPerformance.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace InvestmentPerformance.Api.Data;

public class InvestmentRepository(InvestmentDbContext db) : IInvestmentRepository
{
    public async Task<IReadOnlyList<Investment>> GetCurrentByUserAsync(long userId, CancellationToken cancellationToken) =>
        await db.Investments
            .AsNoTracking()
            .Where(i => i.UserId == userId && i.Purchases.Any())
            .OrderBy(i => i.Id)
            .ToListAsync(cancellationToken);

    public Task<Investment?> GetByIdAndUserAsync(long id, long userId, CancellationToken cancellationToken) =>
        db.Investments
            .AsNoTracking()
            .Include(i => i.Purchases)
            .FirstOrDefaultAsync(i => i.Id == id && i.UserId == userId, cancellationToken);
}
