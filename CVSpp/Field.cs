namespace CVSpp
{
    public class Field : IField
    {
        public string Name { get; init; }

        public bool IsRepeatable { get; init; } = false;

        public char RepetitionDelimiter { get; init; } = IField.DefaultRepetitionDelimiter;

        public Field(string name) => Name = name;
    }
}
