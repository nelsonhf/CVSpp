using CVSpp.Interfaces;

namespace CVSpp
{
    public class Field : IField
    {
        public string Name { get; init; }
        public IRepetition? Repetition { get; init; } = null;
        public IComposition? Components { get; init; } = null;
        public Field(string name) => Name = name;
    }
}
