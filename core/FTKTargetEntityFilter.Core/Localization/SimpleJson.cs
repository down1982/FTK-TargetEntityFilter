using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace FTKTargetEntityFilter.Core.Localization
{
    /// <summary>
    /// Minimal zero-dependency JSON reader for flat string maps and string-array maps.
    /// Compatible with .NET 3.5 / Unity 2017 Mono without relying on external JSON assemblies.
    /// </summary>
    public static class LightweightJson
    {
        public static Dictionary<string, string> ParseStringMap(string json)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(json)) return result;

            var p = new Parser(json);
            var obj = p.ParseObject();
            foreach (var kv in obj)
            {
                string s = kv.Value as string;
                if (s != null)
                {
                    result[kv.Key] = s;
                }
            }
            return result;
        }

        public static Dictionary<string, object> ParseObject(string json)
        {
            if (string.IsNullOrEmpty(json))
            {
                return new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
            }
            var p = new Parser(json);
            return p.ParseObject();
        }

        private sealed class Parser
        {
            private readonly string _src;
            private int _pos;

            public Parser(string src)
            {
                _src = src;
                _pos = 0;
            }

            public Dictionary<string, object> ParseObject()
            {
                var dict = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);
                SkipWhitespace();
                if (_pos >= _src.Length || _src[_pos] != '{') return dict;
                _pos++; // '{'

                while (_pos < _src.Length)
                {
                    SkipWhitespace();
                    if (_pos < _src.Length && _src[_pos] == '}')
                    {
                        _pos++;
                        break;
                    }

                    string key = ParseString();
                    SkipWhitespace();
                    if (_pos < _src.Length && _src[_pos] == ':') _pos++;
                    object val = ParseValue();
                    if (!string.IsNullOrEmpty(key))
                    {
                        dict[key] = val;
                    }

                    SkipWhitespace();
                    if (_pos < _src.Length && _src[_pos] == ',')
                    {
                        _pos++;
                    }
                    else if (_pos < _src.Length && _src[_pos] == '}')
                    {
                        _pos++;
                        break;
                    }
                    else
                    {
                        break;
                    }
                }
                return dict;
            }

            private object ParseValue()
            {
                SkipWhitespace();
                if (_pos >= _src.Length) return null;

                char c = _src[_pos];
                if (c == '"') return ParseString();
                if (c == '[') return ParseStringArray();
                if (c == '{') return ParseObject();
                return ParsePrimitive();
            }

            private List<string> ParseStringArray()
            {
                var list = new List<string>();
                if (_pos >= _src.Length || _src[_pos] != '[') return list;
                _pos++; // '['

                while (_pos < _src.Length)
                {
                    SkipWhitespace();
                    if (_pos < _src.Length && _src[_pos] == ']')
                    {
                        _pos++;
                        break;
                    }

                    object item = ParseValue();
                    string s = item as string;
                    if (s != null)
                    {
                        list.Add(s);
                    }

                    SkipWhitespace();
                    if (_pos < _src.Length && _src[_pos] == ',')
                    {
                        _pos++;
                    }
                    else if (_pos < _src.Length && _src[_pos] == ']')
                    {
                        _pos++;
                        break;
                    }
                    else
                    {
                        break;
                    }
                }
                return list;
            }

            private string ParseString()
            {
                SkipWhitespace();
                if (_pos >= _src.Length || _src[_pos] != '"') return string.Empty;
                _pos++; // opening quote

                var sb = new StringBuilder();
                while (_pos < _src.Length)
                {
                    char c = _src[_pos++];
                    if (c == '"') break;
                    if (c == '\\' && _pos < _src.Length)
                    {
                        char esc = _src[_pos++];
                        switch (esc)
                        {
                            case '"': sb.Append('"'); break;
                            case '\\': sb.Append('\\'); break;
                            case '/': sb.Append('/'); break;
                            case 'b': sb.Append('\b'); break;
                            case 'f': sb.Append('\f'); break;
                            case 'n': sb.Append('\n'); break;
                            case 'r': sb.Append('\r'); break;
                            case 't': sb.Append('\t'); break;
                            case 'u':
                                if (_pos + 4 <= _src.Length)
                                {
                                    string hex = _src.Substring(_pos, 4);
                                    int code;
                                    if (int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out code))
                                    {
                                        sb.Append((char)code);
                                    }
                                    _pos += 4;
                                }
                                break;
                            default:
                                sb.Append(esc);
                                break;
                        }
                    }
                    else
                    {
                        sb.Append(c);
                    }
                }
                return sb.ToString();
            }

            private string ParsePrimitive()
            {
                int start = _pos;
                while (_pos < _src.Length)
                {
                    char c = _src[_pos];
                    if (c == ',' || c == '}' || c == ']' || char.IsWhiteSpace(c)) break;
                    _pos++;
                }
                return _src.Substring(start, _pos - start).Trim();
            }

            private void SkipWhitespace()
            {
                while (_pos < _src.Length && char.IsWhiteSpace(_src[_pos]))
                {
                    _pos++;
                }
            }
        }
    }
}
