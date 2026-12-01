using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Interpretation
{
    public static class Interpreter
    {
        public static List<Node> nodes = new();

        public static readonly Dictionary<string, int> Variables = new();
        public static readonly List<string> Backlog = new();

        private static CancellationTokenSource runCts;

        public static async void Interpret(List<Node> _nodes)
        {
            runCts?.Cancel();
            runCts?.Dispose();
            runCts = new CancellationTokenSource();
            CancellationToken ct = runCts.Token;

            nodes = _nodes ?? new List<Node>();
            int pc = 0;

            try
            {
                while (pc < nodes.Count)
                {
                    ct.ThrowIfCancellationRequested();

                    Node currentNode = nodes[pc];
                    bool replacedScript = await interpretNode(currentNode, ct);

                    if (replacedScript)
                    {
                        pc = 0;
                    }
                    else
                    {
                        pc++;
                    }
                }
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception e)
            {
                Debug.LogError($"Interpreter error:\n{e}");
            }
        }

        private static async Task<bool> interpretNode(Node n, CancellationToken ct)
        {
            if (n == null) return false;

            switch (n)
            {
                case SpeakNode sn:
                    await interpretSpeak(sn, ct);
                    return false;

                case ShowNode shn:
                    interpretShow(shn);
                    return false;

                case HideNode hn:
                    interpretHide(hn);
                    return false;

                case BackgroundNode bn:
                    await interpretBackground(bn);
                    return false;

                case SetNode setNode:
                    interpretSet(setNode);
                    return false;

                case IfNode ifNode:
                    return await interpretIf(ifNode, ct);

                case LoadNode loadNode:
                    interpretLoad(loadNode);
                    return true;

                case QuestionNode qNode:
                    return await interpretQuestion(qNode, ct);

                default:
                    Debug.LogWarning($"INTERPRETER: Unhandled node '{n.GetType().Name}'");
                    return false;
            }
        }

        private static async Task<bool> interpretQuestion(QuestionNode qNode, CancellationToken ct)
        {
            List<string> texts = new();
            foreach (var x in qNode.options) texts.Add(x.option);

            string choice = await VN.AskQuestion(qNode, texts);
            ct.ThrowIfCancellationRequested();

            foreach (var opt in qNode.options)
            {
                if (opt.option == choice)
                    return await runBody(opt.nodes, ct);
            }
            return false;
        }

        private static async Task<bool> runBody(List<Node> body, CancellationToken ct)
        {
            if (body == null) return false;

            for (int i = 0; i < body.Count; i++)
            {
                ct.ThrowIfCancellationRequested();
                if (await interpretNode(body[i], ct)) return true;
            }
            return false;
        }

        private static async Task interpretBackground(BackgroundNode bn)
        {
            await VN.SetBackground(bn.background);
        }

        private static async Task interpretSpeak(SpeakNode sn, CancellationToken ct)
        {
            VN.UpdateChat(sn.speaker, sn.speech);
            Backlog.Add($"{sn.speaker}: {sn.speech}");

            await Task.Yield();
            ct.ThrowIfCancellationRequested();

            while (VN.IsChatTyping)
            {
                ct.ThrowIfCancellationRequested();
                if (Pressed()) VN.SkipChat();
                await Task.Yield();
            }

            await AnyInput(ct);
        }

        private static void interpretShow(ShowNode shn)
        {
            VN.AddCharacter(shn.character, shn.emotion, shn.change);
        }

        private static void interpretHide(HideNode hn)
        {
            VN.RemoveCharacter(hn.character);
        }

        private static void interpretSet(SetNode setNode)
        {
            int value = evaluateExpr(setNode.expression);
            Variables[setNode.variableName] = value;
        }

        private static async Task<bool> interpretIf(IfNode ifNode, CancellationToken ct)
        {
            int lhs = evaluateExpr(ifNode.left);
            int rhs = evaluateExpr(ifNode.right);

            if (!evaluateComparison(lhs, ifNode.comparisonOp, rhs)) return false;
            return await runBody(ifNode.body, ct);
        }

        private static void interpretLoad(LoadNode loadNode)
        {
            var loader = Caller.ScriptLoader ?? Caller.DefaultLoadScriptText;
            string source = loader(loadNode.filePath);

            List<Node> nextNodes = Caller.CompileScript(source);
            if (nextNodes == null)
            {
                throw new InvalidOperationException($"Failed to compile loaded script '{loadNode.filePath}'.");
            }

            nodes = nextNodes;
        }

        private static int evaluateExpr(ExprNode expr)
        {
            if (expr == null)
            {
                throw new InvalidOperationException("Cannot evaluate null expression.");
            }

            switch (expr)
            {
                case IntLiteralExpr lit:
                    return lit.value;

                case VarExpr ve:
                    if (!Variables.TryGetValue(ve.name, out int val))
                    {
                        throw new KeyNotFoundException($"Variable '{ve.name}' is not set.");
                    }
                    return val;

                case UnaryMinusExpr ume:
                    return unchecked(-evaluateExpr(ume.operand));

                case BinaryExpr be:
                    int left = evaluateExpr(be.left);
                    int right = evaluateExpr(be.right);
                    return applyArithmetic(left, be.op, right);

                default:
                    throw new NotSupportedException($"Unsupported expression node '{expr.GetType().Name}'.");
            }
        }

        private static int applyArithmetic(int a, string op, int b)
        {
            switch (op)
            {
                case "+":
                    return unchecked(a + b);
                case "-":
                    return unchecked(a - b);
                case "*":
                    return unchecked(a * b);
                case "/":
                    if (b == 0) throw new DivideByZeroException("Integer division '/' by zero.");
                    return a / b;
                case "//":
                    if (b == 0) throw new DivideByZeroException("Floor division '//' by zero.");
                    return pythonFloorDiv(a, b);
                case "%":
                    if (b == 0) throw new DivideByZeroException("Modulo '%' by zero.");
                    return pythonFloorMod(a, b);
                default:
                    throw new NotSupportedException($"Unknown arithmetic operator '{op}'.");
            }
        }

        private static int pythonFloorDiv(int a, int b)
        {
            int q = a / b;
            int r = a % b;
            if (r != 0 && ((r < 0) != (b < 0)))
            {
                q--;
            }
            return q;
        }

        private static int pythonFloorMod(int a, int b)
        {
            int r = a % b;
            if (r != 0 && ((r < 0) != (b < 0)))
            {
                r += b;
            }
            return r;
        }

        private static bool evaluateComparison(int left, string op, int right)
        {
            return op switch
            {
                "==" => left == right,
                "!=" => left != right,
                "<" => left < right,
                "<=" => left <= right,
                ">" => left > right,
                ">=" => left >= right,
                _ => throw new NotSupportedException($"Unknown comparison operator '{op}'.")
            };
        }

        public static async Task AnyInput(CancellationToken ct = default)
        {
            await Task.Yield();

            while (!Pressed())
            {
                ct.ThrowIfCancellationRequested();
                await Task.Yield();
            }
        }

        private static bool Pressed()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            return (kb != null && kb.anyKey.wasPressedThisFrame) ||
                   (mouse != null && (mouse.leftButton.wasPressedThisFrame ||
                                      mouse.rightButton.wasPressedThisFrame ||
                                      mouse.middleButton.wasPressedThisFrame));
        }
    }
}