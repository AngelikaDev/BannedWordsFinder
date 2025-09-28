using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Xml.Linq;
using BannedWordsFinder.Helpers;
using BannedWordsFinder.Services;

namespace BannedWordsFinder.Services
{
    public class FileProcessor : IFileProcessor
    {

        private int totalFiles;
        private int processedFiles;
        private readonly object lockObject = new object();
        private bool isProcessing;
        private ManualResetEvent pauseEvent = new ManualResetEvent(true);
        public async Task SearchInDrive(string path, List<string> bannedWords, CancellationToken cancellationToken, IProgress<int> progress, Action<string> updateListBox, ManualResetEvent pauseEvent)
        {
            lock (lockObject)
            {
                if (isProcessing)
                {
                    updateListBox("Процесс уже выполняется. Пожалуйста, дождитесь его завершения.");
                    return;
                }
                isProcessing = true;
            }

            var foundFiles = new List<string>();
            var bannedWordCount = new Dictionary<string, int>();
            string[] files;

            try
            {
                files = Directory.GetFiles(path, "*.*", SearchOption.AllDirectories);
            }
            catch (UnauthorizedAccessException)
            {
                updateListBox($"Нет доступа к директории: {path}");
                return;
            }
            catch (DirectoryNotFoundException)
            {
                updateListBox($"Директория не найдена: {path}");
                return;
            }
            catch (Exception ex)
            {
                updateListBox($"Ошибка при получении файлов: {ex.Message}");
                return;
            }

            totalFiles = files.Length;
            processedFiles = 0;

            foreach (var file in files)
            {
                cancellationToken.ThrowIfCancellationRequested();

                pauseEvent.WaitOne();

                string content = string.Empty;

                try
                {
                    content = await FileHelper.ReadLinesAsync(file).ConfigureAwait(false);
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }
                catch (FileNotFoundException)
                {
                    continue;
                }
                catch (Exception ex)
                {
                    updateListBox($"Ошибка доступа к файлу {file}: {ex.Message}");
                    continue;
                }

                int replacements = 0;

                foreach (var word in bannedWords)
                {
                    if (StringHelper.ContainsBannedWords(ref content, word))
                    {
                        replacements += Regex.Matches(content, Regex.Escape(word), RegexOptions.IgnoreCase).Count;
                        foundFiles.Add(file);
                        updateListBox(file); 
                        if (bannedWordCount.ContainsKey(word))
                        {
                            bannedWordCount[word]++;
                        }
                        else
                        {
                            bannedWordCount[word] = 1;
                        }
                    }
                }

                if (replacements > 0)
                {
                    string originalFileName = Path.Combine("ProcessedFiles", Path.GetFileName(file));
                    File.Copy(file, originalFileName, true);

                    string modifiedFileName = Path.Combine("ProcessedFiles", "Modified_" + Path.GetFileName(file));
                    await WriteTextAsync(modifiedFileName, content).ConfigureAwait(false);
                }

                processedFiles++;
                progress.Report((int)((double)processedFiles / totalFiles * 100));
            }

            CreateReport("report.txt", foundFiles, bannedWordCount);

            lock (lockObject)
            {
                isProcessing = false;
            }
        }

        private async Task WriteTextAsync(string filePath, string content)
        {
            using (var writer = new StreamWriter(filePath, false, Encoding.UTF8))
            {
                await writer.WriteAsync(content).ConfigureAwait(false);
            }
        }

        public void CreateReport(string reportPath, List<string> foundFiles, Dictionary<string, int> bannedWordCount)
        {
            using (var writer = new StreamWriter(reportPath))
            {
                writer.WriteLine("Найденные файлы:");
                foreach (var file in foundFiles)
                {
                    writer.WriteLine(file);
                }

                writer.WriteLine("\nТоп-10 запрещённых слов:");
                var topWords = bannedWordCount.OrderByDescending(x => x.Value).Take(10);
                foreach (var word in topWords)
                {
                    writer.WriteLine($"{word.Key}: {word.Value}");
                }
            }
        }

        public void Pause()
        {
            pauseEvent.Reset(); 
        }
        public void Resume()
        {
            pauseEvent.Set(); 
        }
    }
}












    



