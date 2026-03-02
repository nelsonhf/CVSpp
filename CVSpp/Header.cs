namespace CVSpp
{
    public class Header : IFieldsGroup
    {
        public const char Comma = ',';
        public const char Tab = '\t';
        public const char Pipe = '|';
        public const char Semicolon = ';';

        public bool IsValid { get; init; } = false;

        public string Name => "CVS++ Header";

        public char? Delimiter { get; private set; }

        public List<IField> Fields { get; private set; }

        public List<IFieldsGroup> Groups { get; private set; }

        private string _headerLine;

        public Header(string headerLine)
        {
            _headerLine = headerLine;
            Fields = new List<IField>();
            Groups = new List<IFieldsGroup>();

            IsValid = Parse();
        }

        private bool Parse()
        {
            Delimiter = DetectDelimiter();

            // If no delimiter is detected, treat the entire header line as a single field
            if (Delimiter == null)
            {
                if (string.IsNullOrWhiteSpace(_headerLine))
                {
                    return false;
                }

                Fields.Add(new Field(_headerLine));
                return true;
            }

            var fieldNames = _headerLine.Split((char)Delimiter);
            foreach (var field in fieldNames)
            {
                // Field names cannot be empty
                if (field.Length == 0)
                {
                    return false;
                }

                Fields.Add(new Field(field));
            }

            return true;
        }

        private char? DetectDelimiter()
        {
            int delimiterIndex = _headerLine.IndexOfAny([Comma, Tab, Pipe, Semicolon]);
            if (delimiterIndex < 0)
            {
                return null; 
            }

            return _headerLine[delimiterIndex];
        }
    }
}