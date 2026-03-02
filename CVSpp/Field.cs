namespace CVSpp
{
    internal class Field : IField
    {
        public string Name { get; init; }

        public Field(string name) => Name = name;
    }
}
