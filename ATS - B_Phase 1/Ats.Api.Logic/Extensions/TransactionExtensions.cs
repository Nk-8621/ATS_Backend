using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace Ats.Api.Logic.Extensions
{
    public static class TransactionExtensions
    {
        /// <summary>
        /// Starts a transaction unless one is already running (then returns null and the caller's work joins it).
        /// Lets one service call another inside a single transaction, e.g. "create requisition + JD" in one save.
        /// Usage: <c>await using var tx = await db.BeginTransactionIfNoneAsync(ct); ...; if (tx != null) await tx.CommitAsync(ct);</c>
        /// </summary>
        public static async Task<IDbContextTransaction?> BeginTransactionIfNoneAsync(this DatabaseFacade database, CancellationToken ct) =>
            database.CurrentTransaction is null ? await database.BeginTransactionAsync(ct) : null;
    }
}
