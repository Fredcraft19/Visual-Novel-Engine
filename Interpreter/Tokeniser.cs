using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Interpretation
{
    public static class Tokeniser
    {
        public static List<Token> tokens = new();
        private static readonly StringBuilder word = new();

        public static List<Token> tokenise(string source, bool addEnd = true)
        {
            tokens.Clear();
            word.Clear();

            if (source == null)
            {
                Debug.LogError("TOKENISER: Source script is null.");
                if (addEnd) add(TokenType.End, "");
                return new List<Token>(tokens);
            }

            bool inString = false;

            for (int i = 0; i < source.Length; i++)
            {
                char ch = source[i];

                if (inString)
                {
                    if (ch == '"')
                    {
                        add(TokenType.String, word.ToString());
                        word.Clear();
                        inString = false;
                    }
                    else
                    {
                        word.Append(ch);
                    }
                    continue;
                }

                if (ch == '/' && i + 1 < source.Length && source[i + 1] == '/')
                {
                    flushWord();
                    while (i + 1 < source.Length && source[i + 1] != '\n')
                    {
                        i++;
                    }
                    continue;
                }

                if (ch == '"')
                {
                    flushWord();
                    inString = true;
                    continue;
                }

                if (char.IsWhiteSpace(ch))
                {
                    flushWord();
                    continue;
                }

                if (i + 1 < source.Length)
                {
                    string two = $"{ch}{source[i + 1]}";
                    TokenType? twoType = matchTwoCharOperator(two);
                    if (twoType.HasValue)
                    {
                        flushWord();
                        add(twoType.Value, two);
                        i++;
                        continue;
                    }
                }

                TokenType? singleType = matchSingleCharToken(ch);
                if (singleType.HasValue)
                {
                    flushWord();
                    add(singleType.Value, ch.ToString());
                    continue;
                }

                word.Append(ch);
            }

            if (inString)
            {
                Debug.LogError("TOKENISER: Unterminated string (missing closing quote)");
                word.Clear();
            }
            else
            {
                flushWord();
            }

            if (addEnd)
            {
                add(TokenType.End, "");
            }

            return new List<Token>(tokens);
        }

        private static TokenType? matchTwoCharOperator(string two)
        {
            return two switch
            {
                "//" => TokenType.FloorSlash,
                "==" => TokenType.EqualEqual,
                "!=" => TokenType.NotEqual,
                "<=" => TokenType.LessEqual,
                ">=" => TokenType.GreaterEqual,
                _ => null
            };
        }

        private static TokenType? matchSingleCharToken(char ch)
        {
            return ch switch
            {
                '+' => TokenType.Plus,
                '-' => TokenType.Minus,
                '*' => TokenType.Star,
                '/' => TokenType.Slash,
                '%' => TokenType.Percent,
                '<' => TokenType.Less,
                '>' => TokenType.Greater,
                '(' => TokenType.LParen,
                ')' => TokenType.RParen,
                '{' => TokenType.OpenCurly,
                '}' => TokenType.CloseCurly,
                ':' => TokenType.Colon,
                _ => null
            };
        }

        private static void flushWord()
        {
            if (word.Length == 0) return;

            string text = word.ToString();
            word.Clear();

            if (Data.keywords.Contains(text))
            {
                add(TokenType.Keyword, text);
                return;
            }

            if (isIntegerLiteral(text))
            {
                add(TokenType.Number, text);
                return;
            }

            if (isIdentifier(text))
            {
                add(TokenType.Identifier, text);
                return;
            }

            Debug.LogError($"TOKENISER: Unexpected token found when interpreting script: '{text}'");
        }

        private static bool isIntegerLiteral(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                if (!char.IsDigit(text[i])) return false;
            }
            return true;
        }

        private static bool isIdentifier(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            if (!(char.IsLetter(text[0]) || text[0] == '_')) return false;

            for (int i = 1; i < text.Length; i++)
            {
                char c = text[i];
                if (!(char.IsLetterOrDigit(c) || c == '_')) return false;
            }

            return true;
        }

        private static void add(TokenType type, string value)
        {
            tokens.Add(new Token { type = type, value = value });
        }
    }
}