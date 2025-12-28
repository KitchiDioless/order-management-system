using Confluent.Kafka;
using Google.Protobuf;

namespace Kafka.Implementation;

internal sealed class ProtobufDeserializer<T> : IDeserializer<T>
    where T : IMessage<T>, new()
{
    public T Deserialize(
        ReadOnlySpan<byte> data,
        bool isNull,
        SerializationContext context)
    {
        if (isNull || data.IsEmpty)
        {
            throw new InvalidOperationException(
                $"Cannot deserialize null or empty Kafka message into {typeof(T).Name}");
        }

        var parser = new MessageParser<T>(() => new T());
        return parser.ParseFrom(data.ToArray());
    }
}