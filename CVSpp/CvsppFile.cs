namespace CVSpp
{
    public class CvsppFile : IFieldsGroup
    {
        public const char Quote = '"';

        public string Name => "CVS++ File";

        public Header Header { get; private set; }

        public bool IsValid { get; private set; } = false;

        public string EndOfLine { get; private set; }

        public char? Delimiter { get; private set; }

        List<IField> IFieldsGroup.Fields => new List<IField>();

        List<IFieldsGroup> IFieldsGroup.Groups => new List<IFieldsGroup>();

        private FileStream? _fileStream;

        public CvsppFile(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                throw new ArgumentException("File name cannot be null or whitespace.", nameof(fileName));
            }

            _fileStream = new FileStream(fileName, FileMode.Open, FileAccess.Read);
            if (_fileStream == null)
            {
                throw new IOException($"Could not open file: {fileName}");
            }

            _fileStream.Position = 0;
            EndOfLine = Utilities.FileUtilities.DetectEndOfLine( _fileStream ) ??
                        throw new FormatException($"Could not detect End-of-Line sequence in {fileName}");

            _fileStream.Position = 0;
            string? headerLine = Utilities.FileUtilities.ReadLine(_fileStream, EndOfLine);
            if (headerLine == null)
            {
                throw new FormatException($"Mal-formed header for file {fileName}");
            }

            Header = new Header(headerLine);
        }

        public bool Load(string data, bool? hasHeader = null)
        {
#if false
            // No data to parse, so we consider it as invalid
            if (String.IsNullOrWhiteSpace(data))
            {
                IsValid = false;
                return IsValid;
            }

            string[] splitData = data.Split([Environment.NewLine], StringSplitOptions.RemoveEmptyEntries);
            int maxIndex = splitData.Length - 1;

            int lineIndex = 0;
            string? firstLine = GetFullLine(splitData, ref lineIndex);

            // Error parsing the first line, so we consider the data as invalid
            if (firstLine == null)
            {
                IsValid = false;
                return IsValid;
            }

            // TODO: hasHeader = null means that we should try to guess if the first line is a header or not, for example
            // by checking if it contains only text or if it contains numbers;
            // if it has a header, set hasHeader to true
            // if it doesn't have a header, set hasHeader to false
            // In both cases, we'll use the following code.

            // TODO: hasHeader = true means that we should extract the headers from the first line and remove it from the data

            if (hasHeader == true)
            {
                var test = firstLine.Split(EndOfLine);
                Headers.AddRange(firstLine.Split(EndOfLine)); // ??? Why is Headers empty if test (above) is not?
                lineIndex++;
            }

            // TODO: Use firstLine as the first line of data if hasHeader is false
            // TODO: Parse the rest of the lines and extract the fields and groups, for example by splitting the lines by the
            // delimiter and creating fields for each value, and creating groups for each line if necessary
            for ( ; lineIndex < maxIndex; lineIndex++)
            {
                string? line = GetFullLine(splitData, ref lineIndex);
                // Error parsing the line, so we consider the data as invalid
                if (line == null)
                {
                    IsValid = false;
                    return IsValid;
                }
            }

#endif
            IsValid = true;
            return IsValid;
        }

        /// <summary>
        /// Retrieves a complete logical line from the specified array, starting at the given index, combining
        /// subsequent lines if the line is split across multiple entries due to unmatched quotation marks.
        /// </summary>
        /// <remarks>
        /// A logical line is considered complete when it contains an even number of quotation
        /// marks. If the starting line has an unmatched quote, subsequent lines are appended until the quotes are
        /// balanced or the end of the array is reached.
        /// </remarks>
        /// <param name="data">An array of strings representing the lines of text to process. Each element is treated as a separate line.</param>
        /// <param name="lineIndex">The zero-based index of the line to start reading from. Defaults to 0.</param>
        /// <returns>
        /// A string containing the full logical line, including any concatenated lines if necessary; or null if the
        /// index is out of range or a complete line cannot be formed.
        /// </returns>
        private static string? GetFullLine(string[] data, ref int lineIndex)
        {
            int maxIndex = data.Length - 1;

            if (lineIndex < 0 || lineIndex > maxIndex)
            {
                return null;
            }

            string line = data[lineIndex];
            int quotesCount = line.Count(c => c == Quote);

            // If the number of quotes is odd, it means that the line is not complete and we need to read the next line(s)
            // until we find the closing quote.
            while (quotesCount % 2 != 0)
            {
                lineIndex++;
                if (lineIndex > maxIndex)
                {
                    return null;
                }

                // Append the next line to the current line and update the quotes count.
                line += Environment.NewLine + data[lineIndex];
                quotesCount = line.Count(c => c == Quote);
            }

            return line;
        }

        public bool Parse()
        {
            IsValid = true;
            return IsValid;
        }
    }
}