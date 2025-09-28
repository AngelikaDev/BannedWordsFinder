using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using BannedWordsFinder.Services;

namespace BannedWordsFinder.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        private List<string> _foundFiles;
        private IFileProcessor _fileProcessor;

        public List<string> FoundFiles
        {
            get => _foundFiles;
            set
            {
                _foundFiles = value;
                OnPropertyChanged();
            }
        }
        public MainViewModel()
        {
            _fileProcessor = new FileProcessor(); 
            FoundFiles = new List<string>();
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}




