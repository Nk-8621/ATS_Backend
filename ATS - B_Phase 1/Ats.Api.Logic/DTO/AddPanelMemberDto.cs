using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Ats.Api.Logic.DTO
{
    public class AddPanelMemberDto
    {
        public string FullName { get; set; } = string.Empty;
        public string? Title { get; set; }
        public string? Department { get; set; }
        public string? Email { get; set; }
    }
}
