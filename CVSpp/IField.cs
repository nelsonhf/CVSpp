namespace CVSpp
{
    public interface IField
    {
        const char DefaultRepetitionDelimiter = '~';
        public string Name { get; }
        public bool IsRepeatable { get; }
    }
}
