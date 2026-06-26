using Microsoft.EntityFrameworkCore;
using SportInsight.Core.Entities;
using SportInsight.Core.Interfaces.Repositories;
using SportInsight.Repository.Data;

namespace SportInsight.Repository.Repositories;

public class RefreshTokenRepository : Repository<RefreshToken>, IRefreshTokenRepository
{
    public RefreshTokenRepository(AppDbContext db)
        : base(db) { }

    public async Task<RefreshToken?> GetByTokenAsync(
        string token,
        CancellationToken cancellationToken = default
    ) =>
        await Set.Include(r => r.User)
            .FirstOrDefaultAsync(r => r.Token == token, cancellationToken);
}
