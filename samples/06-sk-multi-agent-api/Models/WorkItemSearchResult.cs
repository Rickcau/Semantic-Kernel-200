using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace gen_ai_api_agents.Models
{
    public class WorkItemSearchResult
    {
        public bool ItemFound { get; set; }
        public string WorkItem { get; set; } = string.Empty;
        public string Comments { get; set; } = string.Empty;
        public string Explanation { get; set; } = string.Empty;
    }
}
