using Newtonsoft.Json;
using System;
using System.Globalization;

namespace CollectionPin.Scripts.DataStruct
{
    /// <summary>
    /// PinType 的 JSON 表示：既可写旧格式数字（"Type": 16），也可写枚举名（"Type": "MaskShard"）。
    /// 名字查不到时原样保留，由 CollectionPinManager.ResolvePinType 统一落到 Unknown。
    /// </summary>
    [Serializable]
    public class PinTypeRef
    {
        [JsonProperty("Value")]
        public string Value { get; set; } = string.Empty;

        /// <summary>写入用：优先使用的数字编号，&lt;0 表示没有</summary>
        [JsonIgnore]
        public int ResolvedIndex { get; set; } = -1;

        public static implicit operator PinTypeRef(int value) => new PinTypeRef { Value = value.ToString(CultureInfo.InvariantCulture), ResolvedIndex = value };
        public static implicit operator PinTypeRef(string value) => new PinTypeRef { Value = value };
        public static implicit operator string(PinTypeRef value) => value.Value;

        public override string ToString() => Value;

        public static PinTypeRef FromJson(JsonReader reader)
        {
            switch (reader.TokenType)
            {
                case JsonToken.Integer:
                case JsonToken.String:
                    string text = Convert.ToString(reader.Value, CultureInfo.InvariantCulture) ?? string.Empty;
                    int index = int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number) ? number : -1;
                    return new PinTypeRef { Value = text, ResolvedIndex = index };
                case JsonToken.Float:
                    long truncated = Convert.ToInt64(reader.Value, CultureInfo.InvariantCulture);
                    return new PinTypeRef { Value = truncated.ToString(CultureInfo.InvariantCulture), ResolvedIndex = (int)truncated };
                case JsonToken.Null:
                    return new PinTypeRef { Value = string.Empty };
            }
            throw new JsonSerializationException($"PinType 只接受数字或字符串，遇到 {reader.TokenType}");
        }

        /// <summary>写出时保持和旧格式一致：纯数字写数字，否则写字符串</summary>
        public static void WriteJson(JsonWriter writer, PinTypeRef? value)
        {
            string text = value?.Value ?? string.Empty;
            if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                writer.WriteValue(number);
            else
                writer.WriteValue(text);
        }

        public class Converter : JsonConverter<PinTypeRef>
        {
            public override PinTypeRef ReadJson(JsonReader reader, Type objectType, PinTypeRef? existingValue, bool hasExistingValue, JsonSerializer serializer)
                => FromJson(reader);

            public override void WriteJson(JsonWriter writer, PinTypeRef? value, JsonSerializer serializer)
                => PinTypeRef.WriteJson(writer, value);
        }
    }
}
