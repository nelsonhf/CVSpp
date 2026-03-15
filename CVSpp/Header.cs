using CVSpp.Interfaces;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

[assembly: InternalsVisibleTo("UnitTests")]

// TODO: Use updated RFC (version 2, 2026-02-25) to implement the header parsing, especially the restriction on the use of
// the escape character (backslash).
namespace CVSpp
{
    public class Header : IComposition
    {
        public const char Comma = ',';
        public const char Tab = '\t';
        public const char Pipe = '|';
        public const char Semicolon = ';';
        public const char OpenRepetition = '[';
        public const char CloseRepetition = ']';
        public const char OpenGroup = '(';
        public const char CloseGroup = ')';

        public static readonly char[] PossibleTopDelimiters = [Comma, Tab, Pipe, Semicolon];
        public static readonly char[] PossibleDelimiters =
            [Comma, Tab, Pipe, Semicolon, '~', '^', '!', '@', '#', '$', '%',
             '&','*', '-', '_', '+', '=', '/', '?', '<', '>', ':', '\'', '`'];
        // Matches a position that is not preceded by a backslash or is preceded by pairs of backslashes (i.e., an escaped backslashes)
        public static readonly string NotEscapedCharacterRegex = @"(?:\\\\)*(?<!\\)";

        public bool IsValid { get; init; } = false;

        public string Name => "CVS++ Header";

        public char? Delimiter { get; private set; }

        public List<IField> Fields { get; private set; }

        private string _headerLine;

        [Obsolete("New strategy is to detect the delimiter first, then split the header line by the delimiter and process each field separately.")]
        internal List<StructureBlock> _structureBlocks = new List<StructureBlock>();

        [Obsolete("New strategy is to detect the delimiter first, then split the header line by the delimiter and process each field separately.")]
        internal record StructureBlock
        {
            public int Position { get; init; }
            public string? Value { get; init; }
        }

        public Header(string headerLine)
        {
            _headerLine = headerLine;
            Fields = new List<IField>();

            IsValid = Parse();
        }

        private delegate FinderResult DelimiterFinder(ref string headerLine);
        static internal char? DetectDelimiter(string headerline)
        {
            char? detectedDelimiter = null;
            bool syntaxError = false;

            // We will try different techniques to detect the delimiter, in the following order:
            DelimiterFinder[] techniques =
            [
                FindDelimiterAfterGroups,
                FindDelimiterAfterRepetitions,
                FindDelimiterInSimpleHeader
            ];

            // Try each technique in order, until one of them detects a delimiter or returns a syntax error,
            // in either case we return the result.
            // If none of the techniques detects a delimiter or returns a syntax error, we return null (no delimiter detected).
            foreach ( var technique in techniques )
            {
                (syntaxError, detectedDelimiter) = technique(ref headerline);
                if (syntaxError)
                {
                    return null; // Syntax error in the header line, we cannot detect a delimiter
                }
                if (detectedDelimiter != null)
                {
                    return detectedDelimiter; // Delimiter found
                }
            }

            return null;
        }

        // An unescaped repetition (open repetition followed by an optional character and a close repetition)
        // "[]" or "[~]", etc., but not "\[]" or "\[~]", etc.
        private static readonly string UnescapedRepetitionRegex = NotEscapedCharacterRegex + Regex.Escape(OpenRepetition.ToString()) + ".?" + NotEscapedCharacterRegex + Regex.Escape(CloseRepetition.ToString());

        static private FinderResult FindDelimiterAfterGroups(ref string headerline)
        {
            // The group delimiters, unescaped. The group may contain an optional repetition before the open group.
            string UnescapedGroupRegex = 
                "(" +
                    "(" +
                        "(" + UnescapedRepetitionRegex + ")?" +
                        "(" + NotEscapedCharacterRegex + Regex.Escape(OpenGroup.ToString()) + ")" +
                    ")" +
                    "|" +
                    "(" + NotEscapedCharacterRegex + Regex.Escape(CloseGroup.ToString()) + ")" +
                ")";

            // Found a group (with or without a repetition).
            // The delimiter is the character immediately after the group, if any.
            // If the only group is at the end of the line, then remove the group and check for delimiters again,
            // using the other techniques (below).
            var matches = Regex.Matches(headerline, UnescapedGroupRegex);
            if (matches.Count > 0)
            {
                var openGroupIndexes = new Stack<int>();
                var indexAdjustment = 0; // Adjustment to apply to the match indexes after removing groups
                foreach (Match match in matches)
                {
                    switch (match.Value[match.Value.Length - 1])
                    {
                        case OpenGroup:
                            openGroupIndexes.Push(match.Index);
                            break;
                        case CloseGroup:
                            if (openGroupIndexes.Count == 0)
                            {
                                // Syntax error: closing group without an opening group
                                return FinderResult.SyntaxErrorResult;
                            }

                            // Mark the group as closed and save the index of the opening group to remove it
                            // later if it's the top level group
                            var openGroupIndex = openGroupIndexes.Pop();

                            // If there are no more open groups, we can check for delimiters after the group
                            if (openGroupIndexes.Count == 0)
                            {
                                var possibleDelimiterIndex = match.Index + match.Value.Length - indexAdjustment;

                                // Not at the end of the line,
                                if (headerline.Length > possibleDelimiterIndex)
                                {
                                    // The character after the group is a delimiter.
                                    if (PossibleDelimiters.Contains(headerline[possibleDelimiterIndex]))
                                    {
                                        return FinderResult.SuccessResult(headerline[possibleDelimiterIndex]);
                                    }
                                    // If the character after the group is not a delimiter, we have a syntax error 
                                    else
                                    {
                                        return FinderResult.SyntaxErrorResult;
                                    }
                                }

                                // Remove the group so it won't interfere with the next search
                                var groupLength = match.Index + match.Length - openGroupIndex;
                                indexAdjustment += groupLength;
                                headerline = headerline.Remove(openGroupIndex, groupLength);
                            }

                            break;
                    }
                }

                return FinderResult.SyntaxErrorResult;
            }

            // No groups found, return empty result to continue with the next technique
            return FinderResult.EmptyResult;
        }

        static private FinderResult FindDelimiterAfterRepetitions(ref string headerline)
        {
            // Found a repetition without a group (the group may have been removed by the previous step).
            // The delimiter is the character immediately after the repetition, if any.
            // If the only repetition is at the end of the line, then remove the repetition and check for delimiters again,
            // using the other techniques (below).
            var matches = Regex.Matches(headerline, UnescapedRepetitionRegex);
            if (matches.Count > 0)
            {
                foreach (Match match in matches)
                {
                    foreach (int i in new int[] { match.Index + 1, match.Index + 2 })
                    {
                        if (headerline[i] == CloseRepetition)
                        {
                            // Not at the end of the line,
                            if (headerline.Length > i + 1)
                            {
                                // The character after the repetition is a delimiter.
                                if (PossibleDelimiters.Contains(headerline[i + 1]))
                                {
                                    return FinderResult.SuccessResult(headerline[i + 1]);
                                }
                                // If the character after the repetition is not a delimiter, we have a syntax error 
                                else
                                {
                                    return FinderResult.SyntaxErrorResult;
                                }
                            }

                            // Remove the repetition block so it won't interfere with the next search
                            headerline = headerline.Remove(match.Index, i - match.Index + 1);

                            // At the end of the line, nothing else to check
                            return FinderResult.SyntaxErrorResult;
                        }
                    }
                }
            }

            return FinderResult.EmptyResult;
        }

        static private FinderResult FindDelimiterInSimpleHeader(ref string headerline)
        {
            // The group delimiters, unescaped
            string UnescapedTopDelimiterRegex = NotEscapedCharacterRegex + "[" + Regex.Escape(new string(PossibleTopDelimiters)) + "]";

            // Look for unescaped delimiters in the header line.
            // If there are no unescaped delimiters, return that the header doesn't have a delimiter.
            // If there is only one, we consider it as the delimiter.
            // If there are multiple, we consider the most frequent one as the delimiter, and if there is a tie, we consider
            // the first one as the delimiter.
            var matches = Regex.Matches(headerline, UnescapedTopDelimiterRegex);
            switch (matches.Count)
            {
                case 0:
                    return FinderResult.EmptyResult;

                case 1:
                    return FinderResult.SuccessResult(matches[0].Value[^1]);

                default:
                    var detectedDelimiter = matches
                        .Select
                        (m => new
                        {
                            Delimiter = m.Value[^1],
                            Position = m.Index,
                            Count = matches.Count(match => match.Value[^1] == m.Value[^1])
                        })
                        .OrderByDescending(x => x.Count)
                        .ThenBy(x => x.Position)
                        .First()
                        .Delimiter;

                    return FinderResult.SuccessResult(detectedDelimiter);
            }
        }

        private bool Parse()
        {
            Delimiter = DetectDelimiter(_headerLine);

            // TODO: Using the detected delimiter, split the header line and use the fields to populate the Fields list

            var cleanedHeader = SeparateFieldNames(_headerLine);
            if (cleanedHeader == null)
            {
                return false;
            }

            Delimiter = DetectDelimiter_XXX(cleanedHeader);

            var nextStructureBlockIndex = 0;
            var currentPosition = 0;

            // If a delimiter is detected, split the header line by the delimiter and process each field separately
            // If no delimiter is detected, treat the entire header line as a single field
            var fieldNames = Delimiter == null ? [cleanedHeader] : cleanedHeader.Split((char)Delimiter);
            foreach (var fieldName in fieldNames)
            {
                // Field names cannot be empty or whitespace only
                if (string.IsNullOrWhiteSpace(fieldName))
                {
                    return false;
                }

                if (!AddStructureToField(ref nextStructureBlockIndex, ref currentPosition, fieldName))
                {
                    return false;
                }
            }

            return true;
        }

        private bool AddStructureToField(ref int nextStructureBlockIndex, ref int currentPosition, in string name)
        {
            var repetitionData = string.Empty;

            // Any more blocks to process?
            if (_structureBlocks.Count() > nextStructureBlockIndex)
            {
                currentPosition += name.Length;
                var block = _structureBlocks[nextStructureBlockIndex];
                if (block.Position == currentPosition)
                {
                    nextStructureBlockIndex++;

                    // Block without a value? This should not happen, it's an error.
                    if (block.Value == null)
                    {
                        return false;
                    }

                    // Found a repetition without a group ([] or [~], etc.).
                    if (block.Value[0] == OpenRepetition && block.Value.Length <= 3)
                    {
                        repetitionData = block.Value;
                    }
                    // Found a group
                    else
                    {
                        // TODO: process the group
                        return false;
                    }
                }

                currentPosition++; // Add the field separator
            }

            CreateField(name, repetitionData);
            return true;
        }

        private void CreateField(in string name, in string repetitionData)
        {
            bool isRepeatable = false;
            char repetitionDelimiter = '\0';
            if (repetitionData.Length > 0 && repetitionData[0] == OpenRepetition)
            {
                isRepeatable = true;
                repetitionDelimiter = repetitionData.Length > 2 ? repetitionData[1] : IRepetition.DefaultRepetitionDelimiter;
            }

            Fields.Add(new Field(name)
            {
                Repetition = isRepeatable ? new Repetition(repetitionDelimiter) : null
            });
        }

        [Obsolete("New strategy is to detect the delimiter first, then split the header line by the delimiter and process each field separately.")]
        private class DelimiterInHeader
        {
            public char Delimiter { get; init; }
            public int Position { get; init; }
            public int Count { get; init; }
        }

        [Obsolete("New strategy is to detect the delimiter first, then split the header line by the delimiter and process each field separately.")]
        private char? DetectDelimiter_XXX(string headerLine)
        {
            var dih = new List<DelimiterInHeader>();
            char[] possibleDelimiters = [Comma, Tab, Pipe, Semicolon];
            foreach (char delim in possibleDelimiters)
            {
                var pos = headerLine.IndexOf(delim);
                if (pos >= 0)
                {
                    dih.Add(new DelimiterInHeader
                    {
                        Delimiter = delim,
                        Position = pos,
                        Count = headerLine.Count(c => c == delim)
                    });
                }
            }

            // No delimiters found; return null
            switch (dih.Count())
            {
                case 0:
                    return null;
                case 1:
                    return dih[0].Delimiter;
                default:
                    return dih.OrderByDescending(d => d.Count)
                              .ThenBy(d => d.Position)
                              .First().Delimiter;
            }
        }

        [Obsolete("New strategy is to detect the delimiter first, then split the header line by the delimiter and process each field separately.")]
        private enum State
        {
            Start = 0,
            ReadMaybeStructureDelimiter,
            ReadRepetition,
            ReadStructure,
            End
        }

        [Obsolete("New strategy is to detect the delimiter first, then split the header line by the delimiter and process each field separately.")]
        internal string? SeparateFieldNames(string headerLine)
        {
            if (headerLine.IndexOfAny([OpenRepetition, OpenGroup]) == -1)
            {
                return headerLine; // No structures to separate
            }

            var cleanedHeader = new StringBuilder();

            string DelimiterRegex = string.Empty;
            DelimiterRegex += "[";
            foreach (char c in PossibleDelimiters)
            {
                DelimiterRegex += Regex.Escape(c.ToString());
            }
            DelimiterRegex += "]";

            string NamesRegEx = ".*?";
            string RepetitionRegEx = Regex.Escape(OpenRepetition.ToString()) + DelimiterRegex + "?" + Regex.Escape(CloseRepetition.ToString());
            // Group regex ends with an open group, to allow for nested groups. The closing group will be found separately.
            string GroupRegEx = $"({RepetitionRegEx})?{DelimiterRegex}?" + Regex.Escape(OpenGroup.ToString());
            string AnyStructureRegEx = $"({GroupRegEx})|({RepetitionRegEx})";
            string FinalRegEx = $"({NamesRegEx})({AnyStructureRegEx})";

            const int fullMatchIndex = 0;
            const int namesIndex = 1;
            const int groupIndex = 3;
            const int repetitionIndex = 5;

            // Group[0] is the complete match
            // Group[1] is Names and field delimiters before the structure
            // Group[2] is Any Structure (if found)
            // TODO: Account for nested groups
            // Group[3] is Group Regex (if found)
            // Group[4] is the Repetition in the Group Regex (if found)
            // Group[5] is the Repetition without a group (if found)


            int position = 0;
            while (true)
            {
                var match = Regex.Match(headerLine, FinalRegEx);
                if (match.Success)
                {
                    if (match.Groups[namesIndex].Length == 0)
                    {
                        return null; // Error: structure without a name
                    }

                    cleanedHeader.Append(match.Groups[namesIndex].Value);

                    position += match.Groups[namesIndex].Length;
                    var groupValue = string.Empty;
                    foreach (int index in (int[])[groupIndex, repetitionIndex])
                    {
                        if (match.Groups[index].Length > 0)
                        {
                            if (index == groupIndex)
                            {
                                groupValue = FindClosingGroup(headerLine, match.Groups[fullMatchIndex].Length);
                            }

                            _structureBlocks.Add(new StructureBlock
                            {
                                Position = position,
                                Value = match.Groups[index].Value + groupValue
                            });
                        }
                    }
#if false
                    if (match.Groups[3].Length != 0)
                    {
                        // TODO: Account for nested groups
                        _structureBlocks.Add(new StructureBlock
                        {
                            Position = match.Groups[1].Length,
                            Value = match.Groups[3].Value
                        });
                    }

                    // Found a Repetition without a group. Save it in a block.
                    if (match.Groups[5].Length != 0)
                    {
                        _structureBlocks.Add(new StructureBlock
                        {
                            Position = match.Groups[1].Length,
                            Value = match.Groups[5].Value
                        });
                    }
#endif

                    // Skip everything that was found
                    headerLine = headerLine.Substring(match.Groups[0].Length + groupValue.Length);
                }
                else
                {
                    cleanedHeader.Append(headerLine);
                    break;
                }
            }
#if false
            var currentBlock = new StringBuilder();
            var delimiters = new Stack<char>();
//            char? lastDelimiter = null;
            char? lastChar = null;
            bool readingSpaces = false;

            State state = State.Start;

            for (int i = 0; i < headerLine.Length; i++)
            {
                char c = headerLine[i];
                switch(state)
                {
                    case State.Start:
                        lastChar = c;
                        if (c == ' ')
                        {
                            readingSpaces = true;
                        }

                        state = State.ReadMaybeStructureDelimiter;
                        break;

                    case State.ReadMaybeStructureDelimiter:
                        if (c == OpenRepetition)
                        {
                            if (readingSpaces)
                            {
                                return null; // non-whitespace name is mandatory before repetition
                            }

                            cleanedHeader.Append(lastChar);
                            lastChar = c;
                            state = State.ReadRepetition;
                            break;
                        }
                        if (c == OpenGroup)
                        {
                            if (readingSpaces)
                            {
                                return null; // non-whitespace name is mandatory before group
                            }

                            lastChar = c;
                            state = State.ReadStructure;
                            break;
                        }

                        cleanedHeader.Append(lastChar);
                        lastChar = c;
                        if (c != ' ')
                        {
                            readingSpaces = false;
                        }

                        break;

                    case State.ReadRepetition:
                        currentBlock.Append(lastChar);
                        if (c != CloseRepetition)
                        {
                            lastChar = c;
                            break;
                        }

                        currentBlock.Append(c);
                        _structureBlocks.Add(new StructureBlock
                        {
                            Position = cleanedHeader.Length,
                            Value = currentBlock.ToString()
                        });

                        currentBlock.Clear();
                        readingSpaces = true;
                        state = State.ReadMaybeStructureDelimiter;
                        lastChar = null;
                        break;

                    case State.ReadStructure:
                        throw new NotImplementedException();
                        break;

                    case State.End:
                        break;
                }
            }

            cleanedHeader.Append(lastChar);

#endif

            return cleanedHeader.ToString();
        }

        // TODO: Account for escaped groups, e.g. \( and \) (see UnEscapeCharacterRegex)
        private string FindClosingGroup(string headerLine, int startPosition)
        {
            int openGroups = 1;
            var groupValue = new StringBuilder();
            for (int i = startPosition; i < headerLine.Length; i++)
            {
                char c = headerLine[i];
                if (c == OpenGroup)
                {
                    openGroups++;
                }
                else if (c == CloseGroup)
                {
                    openGroups--;
                    if (openGroups == 0)
                    {
                        groupValue.Append(c);
                        return groupValue.ToString();
                    }
                }

                groupValue.Append(c);
            }

            return string.Empty; // Error: no closing group found
        }
    }
}