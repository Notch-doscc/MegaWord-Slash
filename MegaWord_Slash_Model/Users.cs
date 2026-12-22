using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MegaWord_Slash_Model
{
    public class User
    {
        public int UserID { get; set; }
        public string Username { get; set; }
        public string PasswordHash { get; set; }
        public int DailyGoal { get; set; } = 20;
        public int ReviewGoal { get; set; } = 10;
        public int Score { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
