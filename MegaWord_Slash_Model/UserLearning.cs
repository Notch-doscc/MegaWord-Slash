using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MegaWord_Slash_Model
{
    internal class UserLearning
    {
        public int RecordID { get; set; }
        public int UserID { get; set; }
        public int WordID { get; set; }
        public int BookID { get; set; }
        public int MasteryLevel { get; set; } = 0;
        public DateTime LastReviewed { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
