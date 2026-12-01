using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Interpretation
{
    public static class Caller
    {
        public static Func<string, string> ScriptLoader { get; set; } = DefaultLoadScriptText;

        public static void Interpret(string script)
        {
            Debug.Log("Interpreting..");

            List<Node> nodes = CompileScript(script);
            if (nodes == null)
            {
                Debug.LogError("Script could not be parsed, not running it.");
                return;
            }

            Interpreter.Interpret(nodes);
            Debug.Log("Interpreter started.");
        }

        public static List<Node> CompileScript(string script)
        {
            List<Token> tokens = Tokeniser.tokenise(script);
            List<Node> nodes = Parser.Parse(tokens);

            if (nodes == null)
            {
                return null;
            }

            if (!Analyser.Analyse(ref nodes))
            {
                return null;
            }
            return nodes;
        }

        public static string DefaultLoadScriptText(string fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
            {
                throw new ArgumentException("Script file name cannot be null or empty.", nameof(fileName));
            }

            string trimmed = fileName.TrimStart('/', '\\');

            if (Path.IsPathRooted(fileName) && File.Exists(fileName))
            {
                return File.ReadAllText(fileName);
            }

            string[] candidates =
            {
                Path.Combine(Application.streamingAssetsPath, trimmed),
                Path.Combine(Application.dataPath, trimmed),
                Path.GetFullPath(trimmed)
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i]))
                {
                    return File.ReadAllText(candidates[i]);
                }
            }

            throw new FileNotFoundException(
                $"Script file '{fileName}' not found. Checked:\n- {string.Join("\n- ", candidates)}",
                candidates[0]);
        }
    }
}