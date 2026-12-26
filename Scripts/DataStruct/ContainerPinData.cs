using CollectionPin.Scripts.MonoBehaviours;
using Newtonsoft.Json;
using System;

namespace CollectionPin.Scripts.DataStruct
{
    [Serializable]
    public class ContainerPinData
    {
        [JsonProperty("Type")]
        [JsonConverter(typeof(PinTypeRef.Converter))]
        public PinTypeRef PinType { get; set; } = new PinTypeRef();
        public bool Act3 { get; set; }
        public string GetBool { get; set; } = string.Empty;
        public string? Extra { get; set; }
        /// <summary>图标覆盖：数字=图集格号，字符串=PinType 名；null 时不写进 JSON</summary>
        [JsonProperty("Icon", NullValueHandling = NullValueHandling.Ignore)]
        [JsonConverter(typeof(PinTypeRef.Converter))]
        public PinTypeRef? Icon { get; set; }

    }
}
