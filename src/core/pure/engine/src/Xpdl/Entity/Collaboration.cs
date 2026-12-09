using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace sailflow.xml
{
    /// <summary>
    /// 协作
    /// </summary>
    public class Collaboration
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Code { get; set; }
        public string CollaborationId { get; set; }
        public List<Participant> ParticipantList { get; set; }
    }
}
