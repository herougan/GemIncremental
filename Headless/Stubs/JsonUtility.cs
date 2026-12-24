// JsonUtility as Unity's behaves where it matters: public fields only (no properties, no dictionaries), enums as numbers,
// missing fields keep their initialisers, a null list or string comes back empty. Test-only.
using System; using System.Collections; using System.Reflection; using System.Text.Json; using System.Text.Json.Serialization; using System.Text.Json.Serialization.Metadata;
namespace UnityEngine {
 public static class JsonUtility {
  static readonly JsonSerializerOptions O=new(){ IncludeFields=true, NumberHandling=JsonNumberHandling.AllowNamedFloatingPointLiterals, TypeInfoResolver=new DefaultJsonTypeInfoResolver{ Modifiers={ FieldsOnly } } };
  static void FieldsOnly(JsonTypeInfo t){ if(t.Kind!=JsonTypeInfoKind.Object) return; for(int i=t.Properties.Count-1;i>=0;i--){ var p=t.Properties[i]; if(p.AttributeProvider is not FieldInfo f||f.IsInitOnly||typeof(IDictionary).IsAssignableFrom(f.FieldType)){ t.Properties.RemoveAt(i); continue; } var get=p.Get; var type=p.PropertyType; p.Get=o=>get(o)??(type==typeof(string)?"":typeof(IList).IsAssignableFrom(type)&&!type.IsArray?Activator.CreateInstance(type):null); } }
  public static string ToJson(object o,bool pretty=false)=>JsonSerializer.Serialize(o,o.GetType(),O);
  public static T FromJson<T>(string s){ if(string.IsNullOrEmpty(s)) return default; try{ return JsonSerializer.Deserialize<T>(s,O); }catch(JsonException e){ throw new ArgumentException("JSON parse error: "+e.Message); } }
 }
}
