// JsonUtility on System.Text.Json: public fields only, like Unity's. Test-only.
using System.Text.Json;
namespace UnityEngine
{
	public static class JsonUtility
	{
		static readonly JsonSerializerOptions Options = new() { IncludeFields = true, IgnoreReadOnlyProperties = true, IgnoreReadOnlyFields = true };
		public static string ToJson(object value) => JsonSerializer.Serialize(value, value.GetType(), Options);
		public static T FromJson<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);
	}
}
