using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;

namespace MegaWord_Slash_Model
{
    public class Word
    {
        public int WordID { get; set; }
        public int BookID { get; set; }
        public string English { get; set; }
        public string Chinese { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }


    public class WordItem : INotifyPropertyChanged
    {
        private string _english;
        private string _chinese;

        public int WordID { get; set; }
        public int BookID { get; set; }
        public int Index { get; set; }

        public string English
        {
            get => _english;
            set
            {
                _english = value;
                OnPropertyChanged();
            }
        }

        public string Chinese
        {
            get => _chinese;
            set
            {
                _chinese = value;
                OnPropertyChanged();
            }
        }




        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
