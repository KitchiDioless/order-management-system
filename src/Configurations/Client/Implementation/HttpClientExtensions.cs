namespace Client.Implementation;

public static class HttpClientExtensions
{
    public static async Task<T> ReadAsJsonAsync<T>(this HttpContent content)
    {
        string dataAsString = await content.ReadAsStringAsync();

        T? data = Newtonsoft.Json.JsonConvert.DeserializeObject<T>(dataAsString);

        if (data == null)
        {
            throw new InvalidOperationException("Failed to deserialize response");
        }

        return data;
    }
}