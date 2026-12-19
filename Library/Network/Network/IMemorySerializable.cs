namespace Network
{
    public interface IMemorySerializable
    {
        public int ByteSize();
        public void Serialize(IWriter writer);
    }
    public interface IMemorySerializable<T> : IMemorySerializable where T : IMemorySerializable<T>, new()
    {
        public void Deserialize(IReader reader, ref T value);
    }
}
