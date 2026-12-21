using System.Text;
using Microsoft.Extensions.Logging;
using TopModel.Core;
using TopModel.Core.Model;
using TopModel.Generator.Core;
using TopModel.Utils;

namespace TopModel.Generator.Javascript;

/// <summary>
/// Générateur des objets de traduction javascripts.
/// </summary>
public class JavascriptResourceGenerator(
    ILogger<JavascriptResourceGenerator> logger,
    TranslationStore translationStore,
    ModelConfig modelConfig,
    IFileWriterProvider writerProvider
) : TranslationGeneratorBase<JavascriptConfig>(logger, translationStore, writerProvider)
{
    private readonly TranslationStore _translationStore = translationStore;

    public override string Name => "JSResourceGen";

    protected override string? GetCommentResourceFilePath(IProperty property, string tag, string lang)
    {
        if (!Config.GenerateComments)
        {
            return null;
        }

        return Config.GetCommentResourcesFilePath(
            property.Parent.Namespace,
            tag,
            modelConfig.I18n.DefaultLang ?? string.Empty
        );
    }

    protected override string? GetMainResourceFilePath(string tag, string lang)
    {
        if (!Config.GenerateMainResourceFiles || Config.ResourceMode != ResourceMode.JS)
        {
            return null;
        }

        return Config.GetMainResourceFilePath(tag, lang);
    }

    protected override string? GetResourceFilePath(IProperty property, string tag, string lang)
    {
        var p = property.ResourceProperty;
        if (
            p.Label != null
            || _translationStore.AllowPropertyLabelFallback
            || p.Class?.Values.Count > 0 && p.Class?.DefaultProperty != null
        )
        {
            return Config.GetResourcesFilePath(property.Parent.Namespace, tag, lang);
        }
        else
        {
            return null;
        }
    }

    protected override async Task HandleCommentResourceFile(
        string filePath,
        string tag,
        string lang,
        IEnumerable<IProperty> properties,
        CancellationToken ct = default
    )
    {
        await using var fw = OpenFileWriter(
            filePath,
            new()
            {
                EnableHeader = Config.ResourceMode == ResourceMode.JS,
                Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            }
        );

        var module = Config.GetRootModule(properties.First().Parent.Namespace);

        if (Config.ResourceMode != ResourceMode.JS)
        {
            fw.WriteLine("{");
        }
        else
        {
            fw.WriteLine($"export const {module.ToCamelCase()}Comments = {{");
        }

        WriteSubModule(
            fw,
            tag,
            modelConfig.I18n.DefaultLang ?? string.Empty,
            properties.Where(p =>
                Config.ExtendedCompositions
                || Config.EntityMode == EntityMode.FOCUS
                || p is not { Composition: not null }
            ),
            isComment: true,
            1
        );

        if (Config.ResourceMode != ResourceMode.JS)
        {
            fw.WriteLine("}");
        }
        else
        {
            fw.WriteLine("};");
        }
    }

    protected override async Task HandleMainResourceFile(
        string mainFilePath,
        IEnumerable<(string ModuleFilePath, string ModuleName)> modules,
        CancellationToken ct = default
    )
    {
        await using var fw = OpenFileWriter(
            mainFilePath,
            new() { Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false) }
        );

        foreach (var (moduleFilePath, moduleName) in modules)
        {
            fw.WriteLine(
                $"import {{{moduleName.ToCamelCase()}}} from \"./{Path.GetRelativePath(Path.GetDirectoryName(mainFilePath)!, moduleFilePath).Replace('\\', '/').Replace(".ts", string.Empty)}\";"
            );
        }

        fw.WriteLine();
        fw.WriteLine(
            $"export const all = {{{string.Join(", ", modules.Where(m => !m.ModuleFilePath.EndsWith(".comments.ts")).Select(m => m.ModuleName.ToCamelCase()))}}};"
        );

        var comments = modules
            .Where(m => m.ModuleFilePath.EndsWith(".comments.ts"))
            .Select(m => m.ModuleName.ToCamelCase());
        if (comments.Any())
        {
            fw.WriteLine(
                $@"export const allComments = {{
    {string.Join($",{Environment.NewLine}    ", comments.Select(c => $"{c[0..^8]}: {c}"))}
}};"
            );
        }
    }

    protected override async Task HandleResourceFile(
        string filePath,
        string tag,
        string lang,
        IEnumerable<IProperty> properties,
        CancellationToken ct = default
    )
    {
        await using var fw = OpenFileWriter(
            filePath,
            new()
            {
                EnableHeader = Config.ResourceMode == ResourceMode.JS,
                Encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
            }
        );

        var module = Config.GetRootModule(properties.First().Parent.Namespace);

        if (Config.ResourceMode != ResourceMode.JS)
        {
            fw.WriteLine("{");
        }
        else
        {
            fw.WriteLine($"export const {module.ToCamelCase()} = {{");
        }

        WriteSubModule(
            fw,
            tag,
            lang,
            properties.Where(p =>
                Config.ExtendedCompositions
                || Config.EntityMode == EntityMode.FOCUS
                || p is not { Composition: not null }
            ),
            isComment: false,
            1
        );

        if (Config.ResourceMode != ResourceMode.JS)
        {
            fw.WriteLine("}");
        }
        else
        {
            fw.WriteLine("};");
        }
    }

    private string Quote(string name)
    {
        return Config.ResourceMode == ResourceMode.JS ? name : $@"""{name}""";
    }

    private void WriteClasseNode(
        IFileWriter fw,
        string tag,
        IGrouping<IPropertyContainer, IProperty> container,
        bool isComment,
        bool isLast,
        string lang,
        int indentLevel,
        bool onlyProperties = false
    )
    {
        if (!onlyProperties)
        {
            fw.WriteLine(indentLevel, $"{Quote(container.Key.NameCamel)}: {{");
        }

        var pi = 1;
        if (Config.TranslateProperties == true)
        {
            var properties = container
                .Where(c => isComment || c.Label != null || _translationStore.AllowPropertyLabelFallback)
                .OrderBy(p => p.PropertyNameCamel, StringComparer.Ordinal)
                .ToList();

            foreach (var property in properties)
            {
                var translation = isComment
                    ? property
                        .CommentResourceProperty.GetComment(Config, tag)
                        .Replace(Environment.NewLine, " ")
                        .Replace('"', '\'')
                    : _translationStore.GetTranslation(property, lang);

                fw.Write(indentLevel + 1, $"{Quote(property.PropertyNameCamel)}: ");
                fw.Write($@"""{translation}""");
                fw.WriteLine(
                    properties.Count == pi++
                    && !onlyProperties
                    && !(
                        Config.TranslateReferences == true
                        && container.Key
                            is Class { DefaultProperty: not null, Enum: not null }
                                and Class { Values.Count: > 0 }
                    )
                        ? string.Empty
                        : ","
                );
            }
        }

        if (
            Config.TranslateReferences == true
            && container.Key is Class { DefaultProperty: not null, Enum: not null } classe
            && classe?.Values.Count > 0
        )
        {
            var rvi = 1;
            fw.WriteLine(indentLevel + 1, @$"{Quote("values")}: {{");
            foreach (var refValue in classe.Values.OrderBy(v => v.ResourceKey, StringComparer.Ordinal))
            {
                fw.Write(indentLevel + 2, $@"{Quote(refValue.Name)}: ");
                fw.Write($@"""{_translationStore.GetTranslation(refValue, lang)}""");
                fw.WriteLine(classe.Values.Count == rvi++ ? string.Empty : ",");
            }

            fw.WriteLine(indentLevel + 1, "}");
        }

        if (!onlyProperties)
        {
            fw.Write(indentLevel, "}");
            fw.WriteLine(!isLast ? "," : string.Empty);
        }
    }

    private void WriteSubModule(
        IFileWriter fw,
        string tag,
        string lang,
        IEnumerable<IProperty> properties,
        bool isComment,
        int level
    )
    {
        var classes = properties.GroupBy(prop => prop.Parent);
        var modules = classes.GroupBy(c =>
            c.Key.Namespace.Module.Split('.').Skip(level).ElementAtOrDefault(0)?.ToCamelCase()
        );
        var submoduleIndex = 1;

        var mainModuleClasses = modules
            .Where(module => module.Key == null)
            .SelectMany(module => module.Select(container => container.Key.NameCamel))
            .ToHashSet();
        var extraSubModuleProperties = new Dictionary<string, IGrouping<IPropertyContainer, IProperty>>();

        if (mainModuleClasses.Count > 0)
        {
            var keys = modules.Select(m => m.Key!).Where(m => m != null).ToList();
            foreach (var key in keys)
            {
                if (mainModuleClasses.Contains(key))
                {
                    extraSubModuleProperties.Add(
                        key,
                        modules
                            .Where(module => module.Key == null)
                            .SelectMany(module => module.Where(container => container.Key.NameCamel == key))
                            .Single()
                    );
                }
            }
        }

        foreach (var submodule in modules.OrderBy(m => m.Key, StringComparer.Ordinal))
        {
            var isLast = submoduleIndex++ == modules.Count();
            if (submodule.Key == null)
            {
                var ci = 1;
                foreach (
                    var container in submodule
                        .Where(container => !extraSubModuleProperties.ContainsKey(container.Key.NameCamel))
                        .OrderBy(container => container.Key.NameCamel)
                )
                {
                    WriteClasseNode(fw, tag, container, isComment, classes.Count() == ci++ && isLast, lang, level);
                }
            }
            else
            {
                fw.WriteLine(level, $@"{Quote(submodule.Key)}: {{");

                if (extraSubModuleProperties.TryGetValue(submodule.Key, out var container))
                {
                    WriteClasseNode(fw, tag, container, isComment, isLast: false, lang, level, onlyProperties: true);
                }

                WriteSubModule(fw, tag, lang, submodule.SelectMany(m => m), isComment, level + 1);
                if (isLast)
                {
                    fw.WriteLine(level, "}");
                }
                else
                {
                    fw.WriteLine(level, "},");
                }
            }
        }
    }
}
