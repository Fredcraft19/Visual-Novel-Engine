// data.cs
using System.Collections.Generic;

namespace Interpretation
{
    public enum TokenType
    {
        Keyword,
        Identifier,
        String,
        Number,

        Plus,          
        Minus,         
        Star,          
        Slash,         
        FloorSlash,    
        Percent,       

        EqualEqual,     
        NotEqual,       
        Less,           
        LessEqual,      
        Greater,        
        GreaterEqual,   

        LParen,         
        RParen,         
        Colon,          

        OpenCurly, 
        CloseCurly,

        End
    }

    public class Token
    {
        public string value;
        public TokenType type;
    }

    public static class Data
    {
        public static readonly List<string> keywords = new()
        {
            // character speaks
            "speak",        // speak "speaker" "speech"

            // character display
            "show",         // show "name" "emotion"
            "change",       // change "name" "emotion"
            "hide",         // hide "name"

            // scene
            "background",   // background "bg"

            // variables & control flow
            "set",          // set "x" (x + 2) * 3
            "if",           // if "x" == 0: ... end
            "end",          // closes if block

            // script handoff
            "load",          // load "file.vns"

            // question then do stuff based on the answer
            "question"
        };

        public static readonly HashSet<string> arithmeticOperators = new()
        {
            "+", "-", "*", "/", "//", "%"
        };

        public static readonly HashSet<string> comparisonOperators = new()
        {
            "==", "!=", "<", "<=", ">", ">="
        };
    }
}