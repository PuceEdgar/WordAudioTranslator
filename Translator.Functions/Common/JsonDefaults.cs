using System.Text.Json;
using System.Text.Json.Serialization;

namespace Translator.Functions.Common
{
	public static class JsonDefaults
	{
		public static readonly JsonSerializerOptions Options = new()
		{
			PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
			WriteIndented = true,
			DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
		};
	}
}
