using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace BannedWordsFinder.Helpers
{
    public static class StringHelper
    {
        public static bool ContainsBannedWords(ref string input, string bannedWord)
        {
            var regex = new Regex(Regex.Escape(bannedWord), RegexOptions.IgnoreCase);
            if (regex.IsMatch(input))
            {
                input = regex.Replace(input, "*******");
                return true;
            }
            return false;
        }

        public static int CountBannedWordOccurrences(string input, string bannedWord)
        {
            var regex = new Regex(Regex.Escape(bannedWord), RegexOptions.IgnoreCase);
            return regex.Matches(input).Count;
        }

        public static Dictionary<string, int> CountAllBannedWords(string content, List<string> bannedWords)
        {
            var bannedWordCount = new Dictionary<string, int>();

            foreach (var word in bannedWords)
            {
                var count = CountBannedWordOccurrences(content, word);
                if (count > 0)
                {
                    bannedWordCount[word] = count;
                }
            }

            return bannedWordCount;
        }
    }
}