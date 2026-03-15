using CVSpp.Interfaces;

namespace CVSpp
{
    public class Composition : IComposition
    {
        public char? Delimiter { get; init; }

        public List<IField> Fields { get; init; } = new List<IField>();
    }
}
