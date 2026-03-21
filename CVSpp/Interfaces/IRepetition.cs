namespace CVSpp.Interfaces
{
    public interface IRepetition
    {
        const char DefaultRepetitionDelimiter = '~';
        public char RepetitionDelimiter { get; }
    }
}
