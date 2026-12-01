using System.Collections.Generic;
using UnityEngine;

namespace Interpretation
{
    public static class Analyser
    {
        public static List<Node> nodes = new();

        public static bool Analyse(ref List<Node> _nodes)
        {
            nodes = _nodes;
            if (nodes == null)
            {
                Debug.LogError("ANALYSER: Node list is null");
                return false;
            }

            bool ok = true;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (!analyseNode(nodes[i]))
                {
                    ok = false;
                }
            }

            return ok;
        }

        private static bool analyseNode(Node node)
        {
            if (node == null)
            {
                Debug.LogError("ANALYSER: Found a null node");
                return false;
            }

            switch (node)
            {
                case BackgroundNode bn:
                    if (string.IsNullOrWhiteSpace(bn.background))
                    {
                        Debug.LogError("ANALYSER: BackgroundNode has empty background name");
                        return false;
                    }
                    return true;

                case SpeakNode sn:
                    if (sn.speaker == null || sn.speech == null)
                    {
                        Debug.LogError("ANALYSER: SpeakNode has null speaker or speech");
                        return false;
                    }
                    return true;

                case ShowNode shn:
                    if (string.IsNullOrWhiteSpace(shn.character) || string.IsNullOrWhiteSpace(shn.emotion))
                    {
                        Debug.LogError("ANALYSER: ShowNode missing character or emotion");
                        return false;
                    }
                    return true;

                case HideNode hn:
                    if (string.IsNullOrWhiteSpace(hn.character))
                    {
                        Debug.LogError("ANALYSER: HideNode missing character");
                        return false;
                    }
                    return true;

                case SetNode setNode:
                    if (string.IsNullOrWhiteSpace(setNode.variableName))
                    {
                        Debug.LogError("ANALYSER: SetNode missing variable name");
                        return false;
                    }
                    return analyseExpr(setNode.expression);

                case QuestionNode qNode:
                    return analyseQuestion(qNode);

                case IfNode ifNode:
                    if (!Data.comparisonOperators.Contains(ifNode.comparisonOp))
                    {
                        Debug.LogError($"ANALYSER: Unsupported comparison operator '{ifNode.comparisonOp}' in IfNode");
                        return false;
                    }

                    bool condValid = analyseExpr(ifNode.left) && analyseExpr(ifNode.right);
                    bool bodyValid = true;

                    if (ifNode.body == null)
                    {
                        Debug.LogError("ANALYSER: IfNode body list is null");
                        bodyValid = false;
                    }
                    else
                    {
                        for (int i = 0; i < ifNode.body.Count; i++)
                        {
                            if (!analyseNode(ifNode.body[i]))
                            {
                                bodyValid = false;
                            }
                        }
                    }

                    return condValid && bodyValid;

                case LoadNode loadNode:
                    if (string.IsNullOrWhiteSpace(loadNode.filePath))
                    {
                        Debug.LogError("ANALYSER: LoadNode has empty filePath");
                        return false;
                    }
                    return true;

                default:
                    Debug.LogError($"ANALYSER: Node '{node.GetType().Name}' not supported");
                    return false;
            }
        }

        private static bool analyseQuestion(QuestionNode q)
        {
            if (string.IsNullOrWhiteSpace(q.question))
            {
                Debug.LogError("ANALYSER: QuestionNode has empty question text");
                return false;
            }
            if (q.options == null || q.options.Count == 0)
            {
                Debug.LogError("ANALYSER: QuestionNode has no options");
                return false;
            }

            bool ok = true;
            HashSet<string> seen = new();

            foreach (var opt in q.options)
            {
                if (opt == null || string.IsNullOrWhiteSpace(opt.option))
                {
                    Debug.LogError("ANALYSER: Question option has empty text");
                    ok = false;
                    continue;
                }

                if (!seen.Add(opt.option))
                {
                    Debug.LogError($"ANALYSER: Duplicate question option '{opt.option}'");
                    ok = false;
                }

                if (opt.nodes == null)
                {
                    Debug.LogError($"ANALYSER: Option '{opt.option}' has a null body");
                    ok = false;
                    continue;
                }

                foreach (var n in opt.nodes)
                {
                    if (!analyseNode(n)) ok = false;
                }
            }

            return ok;
        }

        private static bool analyseExpr(ExprNode expr)
        {
            if (expr == null)
            {
                Debug.LogError("ANALYSER: Expression node is null");
                return false;
            }

            switch (expr)
            {
                case IntLiteralExpr:
                    return true;

                case VarExpr ve:
                    if (string.IsNullOrWhiteSpace(ve.name))
                    {
                        Debug.LogError("ANALYSER: Variable reference has empty name");
                        return false;
                    }
                    return true;

                case UnaryMinusExpr ume:
                    return analyseExpr(ume.operand);

                case BinaryExpr be:
                    if (!Data.arithmeticOperators.Contains(be.op))
                    {
                        Debug.LogError($"ANALYSER: Unsupported arithmetic operator '{be.op}'");
                        return false;
                    }

                    bool operandsOk = analyseExpr(be.left) && analyseExpr(be.right);

                    if ((be.op == "/" || be.op == "//" || be.op == "%") &&
                        be.right is IntLiteralExpr lit &&
                        lit.value == 0)
                    {
                        Debug.LogError($"ANALYSER: Literal division/modulo by zero with '{be.op}'");
                        return false;
                    }

                    return operandsOk;

                default:
                    Debug.LogError($"ANALYSER: Expression '{expr.GetType().Name}' not supported");
                    return false;
            }
        }
    }
}