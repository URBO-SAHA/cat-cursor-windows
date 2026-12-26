using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

/// The JSON calls the shared code makes, on top of .NET's own.
namespace System.Web.Script.Serialization
{
    sealed class JavaScriptSerializer
    {
        static readonly JsonSerializerOptions how = new JsonSerializerOptions { IncludeFields = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        public string Serialize(object o) => JsonSerializer.Serialize(o, how);
        public T Deserialize<T>(string s)
        {
            try
            {
                object o = JsonSerializer.Deserialize<T>(s, how);
                if (o is Dictionary<string, object> d) Plain(d); else if (o is List<Dictionary<string, object>> l) l.ForEach(Plain);
                return (T)o;
            }
            catch (JsonException e) { throw new ArgumentException(e.Message, e); }
        }
        static void Plain(Dictionary<string, object> d)
        {
            foreach (var k in d.Keys.ToArray()) if (d[k] is JsonElement e)
                    d[k] = e.ValueKind switch { JsonValueKind.String => e.GetString(), JsonValueKind.True => true, JsonValueKind.False => false, JsonValueKind.Null => null, JsonValueKind.Number => e.TryGetInt32(out int i) ? i : (object)e.GetDouble(), _ => throw new ArgumentException("Unexpected value for " + k) };
        }
    }
}
