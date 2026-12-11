using TopModel.Generator.Core;
using TopModel.Utils;

namespace TopModel.Generator.Csharp;

/// <summary>
/// Classe utilitaire destinée à la génération de C#.
/// </summary>
public static class CSharpUtils
{
    private static readonly HashSet<string> _reservedKeywords =
    [
        "abstract",
        "as",
        "base",
        "bool",
        "break",
        "byte",
        "case",
        "catch",
        "char",
        "checked",
        "class",
        "const",
        "continue",
        "decimal",
        "default",
        "delegate",
        "do",
        "double",
        "else",
        "enum",
        "event",
        "explicit",
        "extern",
        "false",
        "file",
        "finally",
        "fixed",
        "float",
        "for",
        "foreach",
        "goto",
        "if",
        "implicit",
        "in",
        "int",
        "interface",
        "internal",
        "is",
        "lock",
        "long",
        "namespace",
        "new",
        "null",
        "object",
        "operator",
        "out",
        "override",
        "params",
        "private",
        "protected",
        "public",
        "readonly",
        "ref",
        "return",
        "sbyte",
        "sealed",
        "short",
        "sizeof",
        "stackalloc",
        "static",
        "string",
        "struct",
        "switch",
        "this",
        "throw",
        "true",
        "try",
        "typeof",
        "uint",
        "ulong",
        "unchecked",
        "unsafe",
        "ushort",
        "using",
        "virtual",
        "void",
        "volatile",
        "while",
    ];

    extension(string path)
    {
        public string ToFilePath()
        {
            return path.TrimEnd('.').Replace(':', Path.DirectorySeparatorChar);
        }

        public string ToNamespace()
        {
            return path.Split(':')[^1].Replace('/', '.').Replace('\\', '.').Replace("..", ".").Trim('.');
        }
    }

    extension(string name)
    {
        /// <summary>
        /// Ajoute un verbatim (@) au cas où le nom soit réservé en C#.
        /// </summary>
        /// <param name="name">Nom.</param>
        /// <returns>Nom avec un verbatim (si besoin).</returns>
        public string Verbatim()
        {
            if (_reservedKeywords.Contains(name))
            {
                return $"@{name}";
            }

            return name;
        }
    }

    extension(GeneratorBase<CsharpConfig> generator)
    {
        public CSharpWriter OpenCSharpWriter(string fileName, FileWriterOptions? options = null)
        {
            return new CSharpWriter(generator.OpenFileWriter(fileName, options ?? new()));
        }
    }
}
