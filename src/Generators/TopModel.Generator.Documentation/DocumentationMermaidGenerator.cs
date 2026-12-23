namespace TopModel.Generator.Documentation;

using Microsoft.Extensions.Logging;
using TopModel.Core.Model;
using TopModel.Core.Utils;
using TopModel.Generator.Core;
using TopModel.Utils;
using TopModel.Utils.Mermaid;

/// <summary>
/// Générateur de documentation Markdown produisant des diagrammes de classes Mermaid.
/// </summary>
public class DocumentationMermaidGenerator(
    ILogger<DocumentationMermaidGenerator> logger,
    IFileWriterProvider writerProvider
) : ClassGroupGeneratorBase<DocumentationConfig>(logger, writerProvider)
{
    public override string Name => "DocMermaidGen";

    protected override IEnumerable<(string FileType, string FileName)> GetFileNames(Class classe, string tag)
    {
        if (!classe.IsPersistent || classe.Type == ClassType.Interface)
        {
            yield break;
        }

        yield return ("main", Config.GetMermaidFilePath(tag, classe));
    }

    protected override async Task HandleFile(
        string fileType,
        string fileName,
        string tag,
        IEnumerable<Class> classes,
        CancellationToken ct = default
    )
    {
        var classList = classes.OrderBy(c => c.ModelFile.Name + c.Module + c.Name).ToList();
        if (classList.Count == 0)
        {
            return;
        }

        var title = Config.MermaidMode switch
        {
            DocumentationGenerationMode.All => Config.GetMessage(DocumentationMessage.Diagram),
            DocumentationGenerationMode.File => Config.GetMessage(
                DocumentationMessage.DiagramFile,
                classList[0].ModelFile.Name
            ),
            _ => Config.GetMessage(DocumentationMessage.DiagramModule, classList[0].Module),
        };

        await using var md = new MarkdownWriter(OpenFileWriter(fileName, new() { EnableHeader = false }));
        md.WriteTitle(1, title);
        md.WriteLine();
        md.WriteLine("```mermaid");
        md.WriteLine("classDiagram");
        md.WriteLine(MermaidUtils.GetDiagramClasses(classList));
        md.WriteLine("```");
    }
}
