using CVSpp.Interfaces;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

[assembly: InternalsVisibleTo("UnitTests")]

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
        public const char OpenComposition = '(';
        public const char CloseComposition = ')';

        public static readonly char[] PossibleTopDelimiters = [Comma, Tab, Pipe, Semicolon];
        public static readonly char[] PossibleDelimiters =
            [Comma, Tab, Pipe, Semicolon, '~', '^', '!', '@', '#', '$', '%',
             '&','*', '-', '_', '+', '=', '/', '?', '<', '>', ':', '\'', '`'];

        public bool IsValid { get; init; } = false;

        public string Name => "CVS++ Header";

        public char? Delimiter { get; private set; }

        public List<IField> Fields { get; private set; }

        private string _headerLine;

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

        // Open repetition followed by an optional character and a close repetition. For example "[]" or "[~]", etc.
        private static readonly string RepetitionRegex = Regex.Escape(OpenRepetition.ToString()) + ".?" + Regex.Escape(CloseRepetition.ToString());

        private static FinderResult FindDelimiterAfterGroups(ref string headerline)
        {
            // The group delimiters. The group may contain an optional repetition before the open group.
            string CompositionRegex =
                "(" +
                    "(" +
                        "(" + RepetitionRegex + ")?" +
                        "[" + Regex.Escape(new string(PossibleDelimiters)) + "]?" +
                        "(" + Regex.Escape(OpenComposition.ToString()) + ")" +
                    ")" +
                    "|" +
                    "(" + Regex.Escape(CloseComposition.ToString()) + ")" +
                ")";

            // Found a group (with or without a repetition).
            // The delimiter is the character immediately after the group, if any.
            // If the only group is at the end of the line, then remove the group and check for delimiters again,
            // using the other techniques (below).
            var matches = Regex.Matches(headerline, CompositionRegex);
            if (matches.Count > 0)
            {
                var openGroupIndexes = new Stack<int>();
                var indexAdjustment = 0; // Adjustment to apply to the match indexes after removing groups
                foreach (Match match in matches)
                {
                    switch (match.Value[match.Value.Length - 1])
                    {
                        case OpenComposition:
                            openGroupIndexes.Push(match.Index);
                            break;
                        case CloseComposition:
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

        private static FinderResult FindDelimiterAfterRepetitions(ref string headerline)
        {
            // Found a repetition without a group (the group may have been removed by the previous step).
            // The delimiter is the character immediately after the repetition, if any.
            // If the only repetition is at the end of the line, then remove the repetition and check for delimiters again,
            // using the other techniques (below).
            var matches = Regex.Matches(headerline, RepetitionRegex);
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
                            return FinderResult.EmptyResult;
                        }
                    }
                }
            }

            return FinderResult.EmptyResult;
        }

        private static FinderResult FindDelimiterInSimpleHeader(ref string headerline)
        {
            // The group delimiters, unescaped
            string TopDelimiterRegex = "[" + Regex.Escape(new string(PossibleTopDelimiters)) + "]";

            // Look for unescaped delimiters in the header line.
            // If there are no unescaped delimiters, return that the header doesn't have a delimiter.
            // If there is only one, we consider it as the delimiter.
            // If there are multiple, we consider the most frequent one as the delimiter, and if there is a tie, we consider
            // the first one as the delimiter.
            var matches = Regex.Matches(headerline, TopDelimiterRegex);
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
            
            // If no delimiter is detected, split by null character to get the whole line as a single field
            var fields = _headerLine.Split(Delimiter ?? '\0');
            foreach (var fieldData in fields)
            {
                if (string.IsNullOrWhiteSpace(fieldData))
                {
                    return false; // Field names cannot be empty or whitespace only
                }

                if (TryCreateField(fieldData, out IField? field) == false)
                {
                    return false;
                }

                Fields.Add(field!); // field is not null here, because TryCreateField returns false if it fails to create a field
            }

            return true;
        }

        private static readonly string FieldRegex =
            "^" +                                                               // Must check the first character
            "([\\w-]+)" +                                                       // 1: Field name (letters, digits, underscores and hyphens)
            "(" + RepetitionRegex + ")?" +                                      // 2: Optional repetition block
            "(?:" +
                "([" + Regex.Escape(new string(PossibleDelimiters)) + "]?)" +   // 3: Optional composition delimiter (precedes composition)
                Regex.Escape(OpenComposition.ToString()) +                      // Composition start
                "(.*)" +                                                        // 4: Composition content, including nested compositions
                Regex.Escape(CloseComposition.ToString()) +                     // Composition end
            ")?" +                                                              // The composition part is optional and can only happen once
            "$";                                                                // Also check the end of the string
        private bool TryCreateField(in string data, out IField? field)
        {
            field = null;
            var fieldData = Regex.Matches(data, FieldRegex);
            if (fieldData.Count == 0)
            {
                return false; // Syntax error in the field definition
            }

            var fieldName = fieldData[0].Groups[1].Value;
            var repetition = fieldData[0].Groups[2]?.Value ?? string.Empty;
            var delim = fieldData[0].Groups[3]?.Value;
            var composition = fieldData[0].Groups[4]?.Value ?? string.Empty;

            char delimiter = string.IsNullOrEmpty(delim) ? IComposition.DefaultComponentDelimiter : delim[0];

            Composition? components = null;
            if (composition != string.Empty)
            {
                try
                {
                    components = new Composition
                    {
                        Fields = [.. composition
                                        .Split(delimiter)
                                        .Select(componentData =>
                                        {
                                            if (TryCreateField(componentData, out IField? componentField))
                                            {
                                                return componentField!;
                                            }
                                            else
                                            {
                                                throw new FormatException($"Syntax error in component definition: {componentData}");
                                            }
                                        })],
                        Delimiter = delimiter
                    };
                }
                catch (FormatException)
                {
                    return false;
                }
                if (repetition != string.Empty)
                {
                    field = new Field(fieldName)
                    {
                        Repetition = new Repetition(repetition[1] == CloseRepetition ? IRepetition.DefaultRepetitionDelimiter : repetition[1]),
                        Components = components
                    };
                }
                else
                {
                    field = new Field(fieldName)
                    {
                        Components = components
                    };
                }
            }
            else
            {
                if (repetition != string.Empty)
                {
                    field = new Field(fieldName)
                    {
                        Repetition = new Repetition(repetition[1] == CloseRepetition ? IRepetition.DefaultRepetitionDelimiter : repetition[1])
                    };
                }
                else
                {
                    field = new Field(fieldName);
                }
            }

            return true;
        }
    }
}