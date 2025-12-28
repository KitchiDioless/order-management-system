using Confluent.Kafka;
using Google.Protobuf;

namespace Kafka.Implementation;

internal class ProtobufSerializer<T> : ISerializer<T>
    where T : IMessage<T>
{
    public byte[] Serialize(T data, SerializationContext context)
    {
        return data.ToByteArray();
    }
}