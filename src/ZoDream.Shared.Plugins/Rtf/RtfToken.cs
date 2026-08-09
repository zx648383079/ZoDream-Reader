namespace ZoDream.Shared.Plugins.Rtf
{
    public class RtfToken
    {
        public RtfToken(RtfTokenType type, string value)
            : this(type)
        {
            Value = value;
        }

        public RtfToken(RtfTokenType type)
        {
            Type = type;
        }
        public RtfTokenType Type { get; private set; }
        public string Value { get; private set; }
        public int? Parameter { get; set; }
    }

    public enum RtfTokenType
    {
        None,
        ControlSymbol,
        ControlWord,
        Text,
        Eof,
        GroupStart,
        GroupEnd
    }
}
