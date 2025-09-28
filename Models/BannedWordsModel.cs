using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace BannedWordsFinder.Models
{
    public class BannedWordsModel
    {
        public List<string> Words { get; set; }
        public BannedWordsModel()
        {
            Words = new List<string>();
        }
        public void LoadWordsFromFile(string filePath)
        {
            try
            {
                Words = File.ReadAllLines(filePath).ToList();
            }
            catch (Exception ex)
            {

                Console.WriteLine($"Ошибка при загрузке слов из файла: {ex.Message}");
            }
        }
    }
}

