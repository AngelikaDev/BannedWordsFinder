using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BannedWordsFinder.Helpers
{
    public static class FileHelper
    {
        public static async Task<string> ReadLinesAsync(string filePath)
        {
            using (var reader = new StreamReader(filePath))
            {
                return await reader.ReadToEndAsync().ConfigureAwait(false);
            }
        }

        public static void WriteLines(string filePath, string content)
        {
            File.WriteAllText(filePath, content);
        }

        public static List<string> LoadBannedWordsFromFile(string filePath)
        {
            return new List<string>(File.ReadAllLines(filePath));
        }

        public static void CopyFile(string sourceFilePath, string destinationFilePath)
        {
            File.Copy(sourceFilePath, destinationFilePath, true);
        }

        public static long GetFileSize(string filePath)
        {
            return new FileInfo(filePath).Length;
        }
    }
}