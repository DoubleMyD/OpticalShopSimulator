namespace OpticalShop.Application.Ports
{
    /// <summary>
    /// Decoupled serializer port to serialize/deserialize game state DTOs.
    /// Can be backed by System.Text.Json, Newtonsoft.Json, or Unity JsonUtility.
    /// Pure C# interface.
    /// </summary>
    public interface IJsonSerializerPort
    {
        string Serialize<T>(T obj);
        T Deserialize<T>(string json);
    }
}
