using System.Text;

namespace Cybertrace.Gameplay
{
    /// <summary>
    /// Caesar cipher: every letter is moved a fixed number of places along the alphabet.
    /// Encrypt with shift 3: A->D, B->E ... X->A. Decrypt by shifting back.
    /// Pure C# (no Unity), so it is easy to explain and test.
    /// </summary>
    public static class CaesarCipher
    {
        public static string Shift(string text, int shift)
        {
            var result = new StringBuilder(text.Length);
            shift = ((shift % 26) + 26) % 26; // keep it 0..25, also for negative shifts
            foreach (char c in text)
            {
                if (c >= 'A' && c <= 'Z') result.Append((char)('A' + (c - 'A' + shift) % 26));
                else if (c >= 'a' && c <= 'z') result.Append((char)('a' + (c - 'a' + shift) % 26));
                else result.Append(c); // spaces and punctuation stay the same
            }
            return result.ToString();
        }

        public static string Decrypt(string cipherText, int shift) => Shift(cipherText, -shift);
    }
}
