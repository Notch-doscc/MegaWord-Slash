using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MegaWord_Slash_Model
{
    public class UserSubscriptions
    {
        public int SubscriptionID { get; set; }
        public int UserID { get; set; }
        public int BookID { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
