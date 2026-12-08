using Ats.Api.Logic.DTO;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ats.Api.Logic.Abstractions
{
    public interface IScrenningCalling
    {
        Task<List<ScreeningResponseDto>> GetScrenningDetailsAsync(int? requisitionId, int? recruiterUserId, CancellationToken ct);

        Task<bool> UpdateScrenningAsync(UpdateScreeningRequestDto request, CancellationToken ct);
    }
}
