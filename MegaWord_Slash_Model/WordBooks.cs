using System;

namespace MegaWord_Slash_Model
{
    public class WordBook
    {
        public int BookID { get; set; }
        public string BookName { get; set; }
        public string Description { get; set; }
        public bool IsPublic { get; set; } = true;
        public int CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string CreatedByName { get; set; } // 用户名
        public bool IsActive { get; set; } // 订阅状态

    }
}