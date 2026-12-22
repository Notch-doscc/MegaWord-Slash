using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MegaWord_Slash_Model
{

    public class OperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
    }

    public class LoginResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public User User { get; set; }
    }

    public class WordSearchResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public List<WordItem> Words { get; set; }
        public int Count { get; set; }
        public int BookID { get; set; }
        public string SearchText { get; set; }
    }
    public class RegistrationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int UserId { get; set; }
    }
}
