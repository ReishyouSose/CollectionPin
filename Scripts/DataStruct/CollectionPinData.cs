using Newtonsoft.Json;
using System;

namespace CollectionPin.Scripts.DataStruct
{
    [Serializable]
    public class CollectionPinData
    {
        [JsonProperty("Type")]
        [JsonConverter(typeof(PinTypeRef.Converter))]
        public PinTypeRef PinType { get; set; } = new PinTypeRef();
        public float X { get; set; }
        public float Y { get; set; }
        public int Ability { get; set; }
        public string GetBool { get; set; } = string.Empty;

        /// <summary>额外条件；zone 归属使用独立的 Zone 字段</summary>
        [JsonProperty("Extra", NullValueHandling = NullValueHandling.Ignore)]
        public string? Extra { get; set; }

        /// <summary>点位所属的岛屿地图；为空表示不限制岛屿</summary>
        [JsonProperty("Zone", NullValueHandling = NullValueHandling.Ignore)]
        public string? Zone { get; set; }

        /// <summary>
        /// 图标覆盖：
        /// 数字 = 图集格号（Type=Red/Blue/Yellow/WhiteTool 且开启 Explicit.Tool 时索引 Tool.png，
        /// Type=Fish 且开启 Explicit.Fish 时索引 Fish.png，其余索引 Pin.png）；
        /// 字符串 = 另一个 PinType 的名字（如 "Fish"、"NewIsland"），取那个类型的编号当格号。
        /// null/缺省/解析不出来/越界 = 不覆盖，用 Type 的默认图标。
        /// </summary>
        [JsonProperty("Icon", NullValueHandling = NullValueHandling.Ignore)]
        [JsonConverter(typeof(PinTypeRef.Converter))]
        public PinTypeRef? Icon { get; set; }

        [JsonIgnore]
        public int Index { get; set; }
    }
}
