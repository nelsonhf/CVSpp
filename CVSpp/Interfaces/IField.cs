using System.ComponentModel;

namespace CVSpp.Interfaces
{
    public interface IField
    {
        public string Name { get; }
        public IRepetition? Repetition { get; }
        public IComposition? Components { get; }
    }
}
