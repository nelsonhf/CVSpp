namespace CVSpp.Interfaces
{
    public interface IComposition
    {
        const char DefaultComponentDelimiter = '^';
        // Temporarily removed
        public char? Delimiter { get; }
        public List<IField> Fields { get; }
    }
}
