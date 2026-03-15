using CVSpp.Interfaces;

namespace CVSpp
{
    public record struct Repetition : IRepetition
    {
        public Repetition() { }
        public Repetition(char repetitionDelimiter) => RepetitionDelimiter = repetitionDelimiter;
        public char RepetitionDelimiter { get; init; } = IRepetition.DefaultRepetitionDelimiter;
    }
}
