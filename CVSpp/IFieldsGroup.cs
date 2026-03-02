namespace CVSpp
{
    public interface IFieldsGroup
    {
        public string Name { get; }
        public bool IsValid { get;  }
        public char? Delimiter { get; }
        public List<IField> Fields { get; }
        public List<IFieldsGroup> Groups { get; }
    }
}
