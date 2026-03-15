
namespace CVSpp
{
    public record struct FinderResult
    {
        public static FinderResult SyntaxErrorResult => new FinderResult(true, null);
        public static FinderResult SuccessResult(char delimiter) => new FinderResult(false, delimiter);
        public static FinderResult EmptyResult => new FinderResult(false, null);

        public bool SyntaxError { get; init; }
        public char? Delimiter { get; init; }

        public FinderResult(bool syntaxError, char? delimiter)
            {
                SyntaxError = syntaxError;
                Delimiter = delimiter;
        }

        public void Deconstruct(out bool syntaxError, out char? delimiter)
        {
            syntaxError = SyntaxError;
            delimiter = Delimiter;
        }
    }
}