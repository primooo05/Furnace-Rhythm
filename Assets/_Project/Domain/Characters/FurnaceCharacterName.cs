using System.Text;

namespace FurnaceRhythm.Domain
{
    /// <summary>Validates and cleans character names typed by players or read from saves.</summary>
    public static class FurnaceCharacterName
    {
        /// <summary>Shortest allowed name.</summary>
        public const int MinLength = 2;
        /// <summary>Longest allowed name.</summary>
        public const int MaxLength = 16;
        /// <summary>Name used when the player leaves the field empty or invalid.</summary>
        public const string Default = "Apprentice";

        /// <summary>Cleans a name: keeps letters, digits, spaces, apostrophes and hyphens, collapses spaces, and trims to length.</summary>
        /// <param name="raw">Untrusted input, possibly null.</param>
        /// <returns>A valid name, or <see cref="Default"/> when too little remains.</returns>
        public static string Sanitize(string raw)
        {
            if (string.IsNullOrEmpty(raw))
                return Default;

            StringBuilder builder = new StringBuilder(MaxLength);
            bool lastWasSpace = true;
            foreach (char character in raw)
            {
                if (builder.Length >= MaxLength)
                    break;

                if (char.IsWhiteSpace(character))
                {
                    if (!lastWasSpace)
                        builder.Append(' ');
                    lastWasSpace = true;
                    continue;
                }

                if (char.IsLetterOrDigit(character) || character == '\'' || character == '-')
                {
                    builder.Append(character);
                    lastWasSpace = false;
                }
            }

            string cleaned = builder.ToString().Trim();
            return cleaned.Length >= MinLength ? cleaned : Default;
        }
    }
}
