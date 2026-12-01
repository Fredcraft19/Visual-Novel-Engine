using System.Collections.Generic;

namespace Interpretation
{
    public abstract class Node { }

    public class SpeakNode : Node
    {
        public string speaker;
        public string speech;
    }

    public class ShowNode : Node
    {
        public string character;
        public string emotion;
        public bool change = false;
    }

    public class HideNode : Node
    {
        public string character;
    }

    public class BackgroundNode : Node
    {
        public string background;
    }

    public class SetNode : Node
    {
        public string variableName;
        public ExprNode expression;
    }

    public class IfNode : Node
    {
        public ExprNode left;
        public string comparisonOp;
        public ExprNode right;
        public List<Node> body = new();
    }

    public class LoadNode : Node
    {
        public string filePath;
    }


    public abstract class ExprNode { }

    public class IntLiteralExpr : ExprNode
    {
        public int value;
    }

    public class VarExpr : ExprNode
    {
        public string name;
    }

    public class UnaryMinusExpr : ExprNode
    {
        public ExprNode operand;
    }

    public class BinaryExpr : ExprNode
    {
        public ExprNode left;
        public string op;
        public ExprNode right;
    }

    public class QuestionNode : Node
    {
        public string question;
        public List<OptionData> options;

    }

    public class OptionData
    {
        public string option ;
        public List<Node> nodes = new();
    }
}