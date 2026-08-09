using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ZoDream.Shared.Plugins.Rtf
{
    public class RtfLexer(TextReader reader)
    {
        private readonly StringBuilder _builder = new();

        private readonly Queue<RtfToken> NextTokenQueue = new();
        public RtfToken? CurrentToken { get; private set; }
        private int _lastChar = -1;
        // 当前的字符
        private int _currentChar = -1;
        // 指示下一次只获取当前的
        private bool _moveNextStop = false;
        private void MoveBackChar()
        {
            _moveNextStop = true;
        }
        private int ReadChar()
        {
            if (_moveNextStop)
            {
                _moveNextStop = false;
                return _currentChar;
            }
            _lastChar = _currentChar;
            _currentChar = reader.Read();
            if (_currentChar == -1)
            {
                return _currentChar;
            }
            if (_currentChar == '\n' && _lastChar == '\r')
            {
                return ReadChar();
            }
            return _currentChar;
        }
        public RtfToken NextToken()
        {
            RtfToken token;
            if (NextTokenQueue.Count > 0)
            {
                token = NextTokenQueue.Dequeue();
            }
            else
            {
                token = ReadToken();
            }
            CurrentToken = token;
            return token;
        }
        private RtfToken ReadToken()
        {
            while (true)
            {
                var codeInt = ReadChar();
                if (codeInt == -1)
                {
                    return new RtfToken(RtfTokenType.Eof);
                }
                var code = (char)codeInt;
                if (code == '{')
                {
                    return new RtfToken(RtfTokenType.GroupStart);
                }
                else if (code == '}')
                {
                    return new RtfToken(RtfTokenType.GroupEnd);
                }
                else if (code == '\\')
                {
                    var nextInt = ReadChar();
                    if (nextInt == -1)
                    {
                        return new RtfToken(RtfTokenType.Eof);
                    }
                    var next = (char)nextInt;
                    if (next == '*') // 忽略的扩展
                    {
                        return new RtfToken(RtfTokenType.ControlSymbol, "*");
                    }
                    else if (next == '\'') // 十六进制字符
                    {
                        var first = ReadChar();
                        if (first == -1 || !IsHexDigit((char)first))
                        {
                            MoveBackChar();
                            return new RtfToken(RtfTokenType.ControlSymbol, "'");
                        }
                        var second = ReadChar();
                        if (second == -1 || !IsHexDigit((char)second))
                        {
                            MoveBackChar();
                            return new RtfToken(
                                RtfTokenType.ControlSymbol, "'")
                            {
                                Parameter = Convert.ToByte($"{(char)first}", 16)
                            };
                        }
                        
                        return new RtfToken(
                                RtfTokenType.ControlSymbol, "'")
                        {
                            Parameter = Convert.ToByte($"{(char)first}{(char)second}", 16)
                        };
                    }
                    else if (next is '\\' or '{' or '}' or '~' or '-' or '_')
                    {
                        // 转义字符
                        return new RtfToken(RtfTokenType.ControlSymbol, next.ToString());
                    }
                    else if (char.IsLetter(next))
                    {
                        // 控制字
                        _builder.Clear();
                        _builder.Append(next);
                        int lastInt;
                        char last;
                        while (true)
                        {
                            lastInt = ReadChar();
                            if (lastInt == -1)
                            {
                                break;
                            }
                            last = (char)lastInt;
                            if (!char.IsLetter(last))
                            {
                                MoveBackChar();
                                break;
                            }
                            _builder.Append(last);
                        }
                        var controlWord = _builder.ToString();
                        // 检查是否有参数（可能带正负号）
                        _builder.Clear();
                        while (true)
                        {
                            lastInt = ReadChar();
                            if (lastInt == -1)
                            {
                                break;
                            }
                            last = (char)lastInt;
                            if (last != '-' && !char.IsDigit(last))
                            {
                                MoveBackChar();
                                break;
                            }
                            _builder.Append(last);
                        }

                        // 检查是否被空格分隔（需要消耗一个空格）
                        lastInt = ReadChar();
                        if (lastInt != ' ')
                        {
                            MoveBackChar();
                        }

                        return new RtfToken(RtfTokenType.ControlWord, controlWord)
                        {
                            Parameter = int.TryParse(_builder.ToString(), out var param) ? param : null
                        };
                    }
                    else
                    {
                        // 未知控制符号
                        return new RtfToken(RtfTokenType.ControlSymbol, next.ToString());
                    }
                }
                else
                {
                    // 普通文本（跳过 \r\n 换行）
                    _builder.Clear();
                    _builder.Append(code);
                    while(true)
                    {
                        var nextInt = ReadChar();
                        if (nextInt == -1)
                        {
                            break;
                        }
                        var next = (char)nextInt;
                        if (next == '{' || next == '}' || next == '\\')
                        {
                            MoveBackChar();
                            break;
                        }
                        if (next == '\r' || next == '\n')
                        {
                            continue; // 跳过换行符
                        }
                        _builder.Append(next);
                    }

                    if (_builder.Length > 0)
                    {
                        return new RtfToken(RtfTokenType.Text, _builder.ToString());
                    }
                }
            }
        }

        private static bool IsHexDigit(char c)
        {
            return (c >= '0' && c <= '9') || (c >= 'A' && c <= 'F') || (c >= 'a' && c <= 'f');
        }
    }
}
