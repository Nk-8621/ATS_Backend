using Ats.Api.Logic.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ats.Api.Logic.Abstractions
{
    public interface IStatusTracker
    {
        Task<List<StatusTrackerDto>> GetStatusProfile(int requisitionId, CancellationToken ct);
    }
}
