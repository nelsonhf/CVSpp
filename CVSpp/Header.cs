using System.Runtime.CompilerServices;
using System.Text;

[assembly: InternalsVisibleTo("UnitTests")]

namespace CVSpp
{
    public class Header : IFieldsGroup
    {
        public const char Comma = ',';
        public const char Tab = '\t';
        public const char Pipe = '|';
        public const char Semicolon = ';';
        public const char OpenRepetition = '[';
        public const char CloseRepetition = ']';
        public const char OpenGroup = '(';
        public const char CloseGroup = ')';

        public bool IsValid { get; init; } = false;

        public string Name => "CVS++ Header";

        public char? Delimiter { get; private set; }

        public List<IField> Fields { get; private set; }

        public List<IFieldsGroup> Groups { get; private set; }

        private string _headerLine;

        internal List<DefinitionBlock> _definitionBlocks = new List<DefinitionBlock>();

        internal class DefinitionBlock
        {
            public int Position { get; init; }
            public string? Value { get; init; }
        }

        public Header(string headerLine)
        {
            _headerLine = headerLine;
            Fields = new List<IField>();
            Groups = new List<IFieldsGroup>();

            IsValid = Parse();
        }

        private bool Parse()
        {
            var cleanedHeader = SeparateRepetitionAndGroups(_headerLine);
            if (cleanedHeader == null)
            {
                return false;
            }

            Delimiter = DetectDelimiter(cleanedHeader);

            var nextDefinitionBlockIndex = 0;
            var currentPosition = 0;

            // If no delimiter is detected, treat the entire header line as a single field
            if (Delimiter == null)
            {
                if (string.IsNullOrWhiteSpace(cleanedHeader))
                {
                    return false;
                }

                CreateField(ref nextDefinitionBlockIndex, ref currentPosition, cleanedHeader);
                return true;
            }

            var fieldNames = cleanedHeader.Split((char)Delimiter);
            foreach (var field in fieldNames)
            {
                // Field names cannot be empty
                if (field.Length == 0)
                {
                    return false;
                }

                CreateField(ref nextDefinitionBlockIndex, ref currentPosition, field);
            }

            return true;
        }

        private void CreateField(ref int nextDefinitionBlockIndex, ref int currentPosition, in string field)
        {
            bool isRepeatable = false;
            char repetitionDelimiter = '\0';
            if (_definitionBlocks.Count() > nextDefinitionBlockIndex)
            {
                currentPosition += field.Length;
                var block = _definitionBlocks[nextDefinitionBlockIndex];
                if (block.Position == currentPosition)
                {
                    repetitionDelimiter = block.Value!.Length > 2 ? block.Value![1] : IField.DefaultRepetitionDelimiter;
                    isRepeatable = true;
                    nextDefinitionBlockIndex++;
                }

                currentPosition++; // Add the field separator
            }

            Fields.Add(new Field(field)
            {
                IsRepeatable = isRepeatable,
                RepetitionDelimiter = repetitionDelimiter
            });
        }

        private class DelimiterInHeader
        {
            public char Delimiter { get; init; }
            public int Position { get; init; }
            public int Count { get; init; }
        }

        private char? DetectDelimiter(string headerLine)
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

        private enum State
        {
            Start = 0,
            ReadMaybeStructureDelimiter,
            ReadRepetition,
            ReadStructure,
            End
        }

        internal string? SeparateRepetitionAndGroups(string headerLine)
        {
            if (headerLine.IndexOfAny([OpenRepetition, OpenGroup]) == -1)
            {
                return headerLine; // No structures to separate
            }
            
            var cleanedHeader = new StringBuilder();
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
                        _definitionBlocks.Add(new DefinitionBlock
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
            return cleanedHeader.ToString();
        }
        string SeparateRepetitionAndGroups_auto(string headerLine)
        { 
            var sb = new StringBuilder();
            var currentBlock = new StringBuilder();
            char? currentDelimiter = null;
            for (int i = 0; i < headerLine.Length; i++)
            {
                char c = headerLine[i];
                if (c == OpenRepetition || c == OpenGroup)
                {
                    if (currentDelimiter != null)
                    {
                        sb.Append(currentDelimiter);
                        _definitionBlocks.Add(new DefinitionBlock
                        {
                            Position = sb.Length,
                            Value = currentBlock.ToString()
                        });
                        currentBlock.Clear();
                    }
                    currentDelimiter = c;
                    currentBlock.Append(c);
                }
                else if ((c == CloseRepetition && currentDelimiter == OpenRepetition) ||
                         (c == CloseGroup && currentDelimiter == OpenGroup))
                {
                    if (currentDelimiter != null)
                    {
                        //sb.Append(currentDelimiter);
                        currentBlock.Append(c);
                        _definitionBlocks.Add(new DefinitionBlock
                        {
                            Position = sb.Length,
                            Value = currentBlock.ToString()
                        });
                        currentBlock.Clear();
                    }
                    currentDelimiter = null;
                }
                else
                {
                    if (currentDelimiter != null)
                    {
                        currentBlock.Append(c);
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
            }
            return sb.ToString();
        }
    }
}