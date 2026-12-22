using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MegaWord_Slash_Model
{
    public class ClientWord
    {
        // 基础信息
        public int WordID { get; set; }
        public int DictionaryID { get; set; }
        public string English { get; set; } = string.Empty;
        public string Chinese { get; set; } = string.Empty;
        public string Phonetic { get; set; } = string.Empty;
        public string PartOfSpeech { get; set; } = string.Empty;
        public string ExampleSentence { get; set; } = string.Empty;

        // 用户学习记录
        public int RecordID { get; set; }
        public int UserID { get; set; }
        public int MasteryLevel { get; set; }
        public DateTime LastReviewed { get; set; }
        public int ReviewCount { get; set; }
        public int CorrectCount { get; set; }
        public int WrongCount { get; set; }
        public DateTime NextReviewDate { get; set; }
        public bool IsLearned { get; set; }

        public ClientWord()
        {
            RecordID = 0;
            MasteryLevel = 0;
            LastReviewed = DateTime.MinValue;
            ReviewCount = 0;
            CorrectCount = 0;
            WrongCount = 0;
            NextReviewDate = DateTime.Now;
            IsLearned = false;
        }
    }
}
