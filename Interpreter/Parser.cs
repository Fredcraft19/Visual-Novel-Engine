using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Interpretation
{
    public static class Parser
    {
        private static List<Token> tokens = new();
        private static int current = 0;

        private static Token peek() => tokens[current];
        private static Token advance() => tokens[current++];
        private static bool isAtEnd() => current >= tokens.Count || tokens[current].type == TokenType.End;
        private static bool check(TokenType type) => current < tokens.Count && tokens[current].type == type;

        private static bool match(params TokenType[] types)
        {
            foreach (var t in types)
            {
                if (check(t))
                {
                    advance();
                    return true;
                }
            }
            return false;
        }

        public static List<Node> Parse(List<Token> _tokens)
        {
            if (_tokens == null || _tokens.Count == 0)
            {
                Debug.LogError("PARSER: Token list is null or empty.");
                return null;
            }

            tokens = _tokens;
            current = 0;

            List<Node> result = parseBlock(stopOnEndKeyword: false);
            if (result == null) return null;

            if (!isAtEnd())
            {
                Token unexpected = peek();
                Debug.LogError($"PARSER: Unexpected token '{unexpected.value}' ({unexpected.type}) at index {current}");
                return null;
            }

            return result;
        }

        private static List<Node> parseBlock(bool stopOnEndKeyword)
        {
            List<Node> blockNodes = new();

            while (!isAtEnd())
            {
                if (stopOnEndKeyword && check(TokenType.Keyword) && peek().value == "end")
                {
                    return blockNodes;
                }

                int before = current;
                Node node = parseStatement();

                if (node == null || current == before)
                {
                    Token tok = peek();
                    Debug.LogError($"PARSER: Could not parse statement at token {before} ({tok.type} '{tok.value}')");
                    return null;
                }

                blockNodes.Add(node);
            }

            if (stopOnEndKeyword)
            {
                Debug.LogError("PARSER: Unterminated 'if' block — missing 'end'");
                return null;
            }

            return blockNodes;
        }

        private static Node parseStatement()
        {
            if (!check(TokenType.Keyword))
            {
                Debug.LogError($"PARSER: Expected a keyword but found '{peek().value}' ({peek().type})");
                return null;
            }

            return parseKeyword();
        }

        private static Node parseKeyword()
        {
            switch (peek().value)
            {
                case "speak":
                    return parseSpeak();
                case "show":
                    return parseShow(false);
                case "change":
                    return parseShow(true);
                case "hide":
                    return parseHide();
                case "background":
                    return parseBackground();
                case "set":
                    return parseSet();
                case "if":
                    return parseIf();
                case "load":
                    return parseLoad();
                case "end":
                    Debug.LogError("PARSER: Unexpected 'end' without matching 'if'");
                    return null;

                case "question":
                    return parseQuestion();
                default:
                    Debug.LogError($"PARSER: Keyword '{peek().value}' has no parser");
                    return null;
            }
        }

        private static List<Node> parseCurlyBody(string owner)
        {
            List<Node> body = new();

            while (!check(TokenType.CloseCurly))
            {
                if (isAtEnd())
                {
                    Debug.LogError($"PARSER: Missing '}}' to close {owner}");
                    return null;
                }

                int before = current;
                Node node = parseStatement();
                if (node == null || current == before) return null;

                body.Add(node);
            }

            advance(); // '}'
            return body;
        }

        private static OptionData parseQuestionOption()
        {
            if (!check(TokenType.String))
            {
                Debug.LogError($"PARSER: Expected a string for the option text inside 'question', found '{peek().value}' ({peek().type})");
                return null;
            }
            string op = advance().value;

            if (!check(TokenType.OpenCurly))
            {
                Debug.LogError($"PARSER: Expected a '{{' for the body of option '{op}'");
                return null;
            }
            advance(); // '{'

            List<Node> body = parseCurlyBody($"option '{op}'");
            if (body == null) return null;

            return new OptionData { option = op, nodes = body };
        }

        private static Node parseQuestion()
        {
            advance(); // 'question'

            if (!check(TokenType.String))
            {
                Debug.LogError("PARSER: Expected a string (the question text) after 'question'");
                return null;
            }
            string q = advance().value;

            if (!check(TokenType.OpenCurly))
            {
                Debug.LogError($"PARSER: Expected '{{' after question '{q}' for the list of options");
                return null;
            }
            advance(); // '{'

            List<OptionData> options = new();
            while (!check(TokenType.CloseCurly))
            {
                if (isAtEnd())
                {
                    Debug.LogError($"PARSER: Missing '}}' to close question '{q}'");
                    return null;
                }

                OptionData opt = parseQuestionOption();
                if (opt == null) return null;
                options.Add(opt);
            }
            advance(); // '}'

            return new QuestionNode { question = q, options = options };
        }

        private static Node parseBackground()
        {
            advance(); // 'background'

            if (!check(TokenType.String))
            {
                Debug.LogError($"PARSER: Unexpected token after 'background': '{peek().value}' ({peek().type})");
                return null;
            }

            return new BackgroundNode
            {
                background = advance().value
            };
        }

        private static Node parseShow(bool changing)
        {
            string keyword = changing ? "change" : "show";
            advance();

            if (!check(TokenType.String))
            {
                Debug.LogError($"PARSER: Expected character name (String) after '{keyword}'");
                return null;
            }
            string ch = advance().value;

            if (!check(TokenType.String))
            {
                Debug.LogError($"PARSER: Expected emotion (String) after '{keyword} \"{ch}\"'");
                return null;
            }
            string em = advance().value;

            return new ShowNode
            {
                character = ch,
                emotion = em,
                change = changing
            };
        }

        private static Node parseHide()
        {
            advance(); // 'hide'

            if (!check(TokenType.String))
            {
                Debug.LogError("PARSER: Expected character name (String) after 'hide'");
                return null;
            }

            return new HideNode
            {
                character = advance().value
            };
        }

        private static Node parseSpeak()
        {
            advance(); // 'speak'

            if (!check(TokenType.String))
            {
                Debug.LogError("PARSER: Expected speaker (String) after 'speak'");
                return null;
            }
            string who = advance().value;

            if (!check(TokenType.String))
            {
                Debug.LogError($"PARSER: Expected speech (String) after '{who}' in 'speak'");
                return null;
            }
            string what = advance().value;

            return new SpeakNode
            {
                speaker = who,
                speech = what
            };
        }

        private static Node parseSet()
        {
            advance(); // 'set'

            if (!tryReadVariableName(out string varName))
            {
                Debug.LogError("PARSER: Expected variable name (String or Identifier) after 'set'");
                return null;
            }

            ExprNode expr = parseAdditiveExpr();
            if (expr == null)
            {
                Debug.LogError($"PARSER: Invalid or missing expression in 'set \"{varName}\"'");
                return null;
            }

            return new SetNode
            {
                variableName = varName,
                expression = expr
            };
        }

        private static Node parseIf()
        {
            advance(); // 'if'

            ExprNode left = parseAdditiveExpr();
            if (left == null)
            {
                Debug.LogError("PARSER: Expected left-hand expression after 'if'");
                return null;
            }

            if (!isComparisonToken(peek()))
            {
                Debug.LogError($"PARSER: Expected comparison operator (==, !=, <, <=, >, >=) in 'if', found '{peek().value}'");
                return null;
            }
            string op = advance().value;

            ExprNode right = parseAdditiveExpr();
            if (right == null)
            {
                Debug.LogError($"PARSER: Expected right-hand expression after '{op}' in 'if'");
                return null;
            }

            match(TokenType.Colon);

            List<Node> body = parseBlock(stopOnEndKeyword: true);
            if (body == null) return null;

            advance();

            return new IfNode
            {
                left = left,
                comparisonOp = op,
                right = right,
                body = body
            };
        }

        private static Node parseLoad()
        {
            advance(); // 'load'

            if (!check(TokenType.String))
            {
                Debug.LogError("PARSER: Expected script file path (String) after 'load'");
                return null;
            }

            string path = advance().value;
            if (string.IsNullOrWhiteSpace(path))
            {
                Debug.LogError("PARSER: Script path in 'load' cannot be empty");
                return null;
            }

            return new LoadNode
            {
                filePath = path
            };
        }

        private static ExprNode parseAdditiveExpr()
        {
            ExprNode expr = parseMultiplicativeExpr();
            if (expr == null) return null;

            while (!isAtEnd() && (check(TokenType.Plus) || check(TokenType.Minus)))
            {
                string op = advance().value;
                ExprNode right = parseMultiplicativeExpr();
                if (right == null) return null;

                expr = new BinaryExpr
                {
                    left = expr,
                    op = op,
                    right = right
                };
            }

            return expr;
        }

        private static ExprNode parseMultiplicativeExpr()
        {
            ExprNode expr = parseUnaryExpr();
            if (expr == null) return null;

            while (!isAtEnd() && (
                check(TokenType.Star) ||
                check(TokenType.Slash) ||
                check(TokenType.FloorSlash) ||
                check(TokenType.Percent)))
            {
                string op = advance().value;
                ExprNode right = parseUnaryExpr();
                if (right == null) return null;

                expr = new BinaryExpr
                {
                    left = expr,
                    op = op,
                    right = right
                };
            }

            return expr;
        }

        private static ExprNode parseUnaryExpr()
        {
            if (!isAtEnd() && check(TokenType.Minus))
            {
                advance(); 
                ExprNode operand = parseUnaryExpr();
                if (operand == null) return null;

                return new UnaryMinusExpr
                {
                    operand = operand
                };
            }

            return parsePrimaryExpr();
        }

        private static ExprNode parsePrimaryExpr()
        {
            if (isAtEnd()) return null;

            Token tok = peek();

            if (tok.type == TokenType.Number)
            {
                advance();
                if (!int.TryParse(tok.value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int val))
                {
                    Debug.LogError($"PARSER: Integer literal '{tok.value}' is outside System.Int32 range");
                    return null;
                }
                return new IntLiteralExpr { value = val };
            }

            if (tok.type == TokenType.Identifier || tok.type == TokenType.String)
            {
                advance();
                return new VarExpr { name = tok.value };
            }

            if (tok.type == TokenType.LParen)
            {
                advance(); // '('
                ExprNode inner = parseAdditiveExpr();
                if (inner == null) return null;

                if (!check(TokenType.RParen))
                {
                    Debug.LogError($"PARSER: Expected ')' after expression, found '{peek().value}'");
                    return null;
                }
                advance(); // ')'
                return inner;
            }

            return null;
        }

        private static bool tryReadVariableName(out string name)
        {
            name = null;
            if (check(TokenType.String) || check(TokenType.Identifier))
            {
                name = advance().value;
                return !string.IsNullOrWhiteSpace(name);
            }
            return false;
        }

        private static bool isComparisonToken(Token tok)
        {
            if (tok == null) return false;
            return tok.type == TokenType.EqualEqual ||
                   tok.type == TokenType.NotEqual ||
                   tok.type == TokenType.Less ||
                   tok.type == TokenType.LessEqual ||
                   tok.type == TokenType.Greater ||
                   tok.type == TokenType.GreaterEqual;
        }
    }
}