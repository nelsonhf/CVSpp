namespace CVSpp
{
    public interface IFieldsGroup
    {
        public string Name { get; }
        // Temporarily removed
#if false
        public bool IsValid { get;  }
#endif
        public char? Delimiter { get; }
        public List<IField> Fields { get; }
        public List<IFieldsGroup> Groups { get; }

        //public bool Parse();
    }
}
