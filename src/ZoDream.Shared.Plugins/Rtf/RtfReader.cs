using System;
using System.IO;
using System.Text;
using ZoDream.Shared.Interfaces;
using ZoDream.Shared.Tokenizers;

namespace ZoDream.Shared.Plugins.Rtf
{
    public class RtfReader(RtfLexer lexer)
    {

        public RtfReader(TextReader reader)
            : this(new RtfLexer(reader))
        {
            
        }

        public INovelSection Read()
        {
            var doc = new NovelSection(string.Empty);
            var sb = new StringBuilder();
            var previousToken = new RtfToken(RtfTokenType.None);
            while (true)
            {
                var token = lexer.NextToken();
                if (token.Type == RtfTokenType.Eof)
                {
                    break;
                }
                if (token.Type == RtfTokenType.Text)
                {
                    if (previousToken.Type == RtfTokenType.ControlWord)
                    {
                        if (previousToken.Value == "fonttbl")
                        {
                            break;
                        } else if (previousToken.Value == "pict")
                        {
                            if (sb.Length > 0)
                            {
                                doc.Items.Add(new NovelTextBlock(sb.ToString()));
                                sb.Clear();
                            }
                            doc.Items.Add(new NovelImageBlock(
                                new MemoryStream(Convert.FromHexString(
                                    token.Value.Replace(" ", "")
                                    .Replace("\r", "")
                                    .Replace("\n", "")))    
                            ));
                            break;
                        }
                    }
                    sb.Append(token.Value);
                    continue;
                }
                else if (token.Type == RtfTokenType.ControlWord)
                {
                    switch (token.Value)
                    {
                        case "par": // "\n"
                        case "line": // "\n"
                        case "page": // "\f"; // 分页符
                        case "row":
                            if (sb.Length > 0)
                            {
                                doc.Items.Add(new NovelTextBlock(sb.ToString()));
                                sb.Clear();
                            }
                            break;
                        default:
                            // 其他控制字暂时忽略
                            break;
                    }
                }
                else if (token.Type == RtfTokenType.ControlSymbol)
                {
                    switch (token.Value)
                    {
                        case "'":
                            // 十六进制字符（如 \'e4 表示 ä）
                            if (token.Parameter.HasValue)
                            {
                                sb.Append((char)token.Parameter.Value);
                            }
                            else
                            {
                                // 没有成功解析，尝试后续文本
                                sb.Append(token.Value);
                            }
                            break;

                        case "\\":
                        case "{":
                        case "}":
                        case "~":
                        case "-":
                        case "_":
                        case "|":
                        case ":":
                            sb.Append(token.Value);
                            break;
                        case "\n":
                        case "\r":
                            // 换行
                            if (sb.Length > 0)
                            {
                                doc.Items.Add(new NovelTextBlock(sb.ToString()));
                                sb.Clear();
                            }
                            break;
                        default:
                            break;
                    }
                }
                previousToken = token;
            }
            if (sb.Length > 0)
            {
                doc.Items.Add(new NovelTextBlock(sb.ToString()));
            }
            return doc;
        }




    }
}
