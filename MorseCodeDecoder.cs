namespace MorseCodeExtractor;

/// <summary>
/// Decodes Morse code sequences to text.
/// </summary>
public static class MorseCodeDecoder
{
    private static readonly Dictionary<string, char> MorseToChar = new()
    {
        // Letters
        { ".-", 'A' },
        { "-...", 'B' },
        { "-.-.", 'C' },
        { "-..", 'D' },
        { ".", 'E' },
        { "..-.", 'F' },
        { "--.", 'G' },
        { "....", 'H' },
        { "..", 'I' },
        { ".---", 'J' },
        { "-.-", 'K' },
        { ".-..", 'L' },
        { "--", 'M' },
        { "-.", 'N' },
        { "---", 'O' },
        { ".--.", 'P' },
        { "--.-", 'Q' },
        { ".-.", 'R' },
        { "...", 'S' },
        { "-", 'T' },
        { "..-", 'U' },
        { "...-", 'V' },
        { ".--", 'W' },
        { "-..-", 'X' },
        { "-.--", 'Y' },
        { "--..", 'Z' },

        // Numbers
        { "-----", '0' },
        { ".----", '1' },
        { "..---", '2' },
        { "...--", '3' },
        { "....-", '4' },
        { ".....", '5' },
        { "-....", '6' },
        { "--...", '7' },
        { "---..", '8' },
        { "----.", '9' },

        // Punctuation
        { ".-.-.-", '.' },
        { "--..--", ',' },
        { "..--..", '?' },
        { ".----.", '\'' },
        { "-.-.--", '!' },
        { "-..-.", '/' },
        { "-.--.", '(' },
        { "-.--.-", ')' },
        { ".-...", '&' },
        { "---...", ':' },
        { "-.-.-.", ';' },
        { "-...-", '=' },
        { ".-.-.", '+' },
        { "-....-", '-' },
        { "..--.-", '_' },
        { ".-..-.", '"' },
        { "...-..-", '$' },
        { ".--.-.", '@' },
    };

    /// <summary>
    /// Decodes a Morse code string to text.
    /// Characters are separated by spaces, words by " / " or multiple spaces.
    /// </summary>
    public static string Decode(string morseCode)
    {
        if (string.IsNullOrWhiteSpace(morseCode))
            return string.Empty;

        var result = new System.Text.StringBuilder();

        // Split by word separator (7 units = " / " or "   ")
        var words = morseCode.Split([" / ", "   "], StringSplitOptions.RemoveEmptyEntries);

        for (int w = 0; w < words.Length; w++)
        {
            if (w > 0)
                result.Append(' ');

            // Split by character separator (3 units = single space)
            var characters = words[w].Split(' ', StringSplitOptions.RemoveEmptyEntries);

            foreach (var morse in characters)
            {
                if (MorseToChar.TryGetValue(morse, out var c))
                {
                    result.Append(c);
                }
                else if (!string.IsNullOrWhiteSpace(morse))
                {
                    // Unknown sequence - mark it
                    result.Append('?');
                }
            }
        }

        return result.ToString();
    }

    /// <summary>
    /// Decodes a single Morse code character.
    /// </summary>
    public static char? DecodeChar(string morse)
    {
        if (MorseToChar.TryGetValue(morse, out var c))
            return c;
        return null;
    }
}
