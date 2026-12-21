using OmniSharp.Extensions.LanguageServer.Protocol.Client.Capabilities;
using OmniSharp.Extensions.LanguageServer.Protocol.Document;
using OmniSharp.Extensions.LanguageServer.Protocol.Models;
using TopModel.Core.Model;
using TopModel.Utils;

namespace TopModel.LanguageServer.Handlers;

public class HoverHandler(LSWorkerStore workerStore) : HoverHandlerBase
{
    private MarkupKind _markupKind = MarkupKind.PlainText;

    /// <inheritdoc cref="MediatR.IRequestHandler{TRequest, TResponse}.Handle" />
    public override async Task<Hover?> Handle(HoverParams request, CancellationToken cancellationToken)
    {
        await workerStore.WaitForUpdates(cancellationToken);

        var files = workerStore.GetFiles(request.TextDocument);

        var references = files
            .Select(f => f.File.GetObjetAtPosition(request.Position))
            .Where(r => r.Reference != null && r.Objet != null)
            .Select(r => new
            {
                r.Reference,
                Contents = r.Objet switch
                {
                    Class c => c.Comment,
                    Endpoint e => e.Description,
                    IProperty p => p.GetComment(),
                    Domain d => d.Label ?? d.Name,
                    Decorator d => d.Description,
                    DecoratorInstance { Decorator: Decorator d } => d.Description,
                    Annotation a => a.Description,
                    AnnotationInstance { Annotation: Annotation a } => a.Description,
                    DataFlow d => LanguageServerMessage.DataFlowDescription.GetMessage(d.Name),
                    TemplateParameter tp => tp.Description,
                    Variable v => v.Description,
                    _ => string.Empty,
                },
            })
            .ToList();

        var reference = references.GroupBy(r => r.Reference).FirstOrDefault();

        if (reference != null)
        {
            var contents = string.Join(
                $"{Environment.NewLine}{Environment.NewLine}",
                reference.Distinct().Select(r => r.Contents).Where(c => !string.IsNullOrWhiteSpace(c))
            );

            // Pas de contenu à afficher : renvoyer un hover vide n'afficherait qu'une infobulle vide.
            if (string.IsNullOrWhiteSpace(contents))
            {
                return null;
            }

            return new Hover
            {
                Range = reference.Key.ToRange(),
                Contents = new(new MarkupContent { Kind = _markupKind, Value = contents }),
            };
        }

        return null;
    }

    protected override HoverRegistrationOptions CreateRegistrationOptions(
        HoverCapability capability,
        ClientCapabilities clientCapabilities
    )
    {
        // `MarkedString` est déprécié depuis LSP 3.3 : on renvoie du `MarkupContent`, en Markdown
        // seulement si le client l'annonce dans `contentFormat`.
        _markupKind =
            capability?.ContentFormat?.Contains(MarkupKind.Markdown) == true
                ? MarkupKind.Markdown
                : MarkupKind.PlainText;

        return new HoverRegistrationOptions { DocumentSelector = workerStore.TmdFiles };
    }
}
