using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace BannedWordsFinder.Services
{
    public interface IFileProcessor
    {

        Task SearchInDrive(string path, List<string> bannedWords, CancellationToken cancellationToken, IProgress<int> progress, Action<string> updateListBox, ManualResetEvent pauseEvent);
        void CreateReport(string reportPath, List<string> foundFiles, Dictionary<string, int> bannedWordCount);
    }
}

