using Ats.Api.Logic.Responses;
using Ats.Api.Repository.Models;

namespace Ats.Api.Logic.Extensions
{
    public static class RequisitionQueryExtensions
    {
        /// <summary>
        /// Requisitions the user may see: not deleted; recruiters only their own, the HR Manager all.
        /// Use for every screen built on requisitions (JD, Profiles, ...).
        /// </summary>
        public static IQueryable<Requisition> VisibleTo(this IQueryable<Requisition> query, UserDetail me)
        {
            query = query.Where(r => !r.IsDeleted);
            return me.IsHrManager ? query : query.Where(r => r.RecruiterUserId == me.UserId);
        }
    }
}
