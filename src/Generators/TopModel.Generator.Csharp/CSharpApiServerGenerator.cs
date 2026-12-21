using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.Extensions.Logging;
using TopModel.Core.FileModel;
using TopModel.Core.Model;
using TopModel.Core.Utils;
using TopModel.Generator.Core;
using TopModel.Utils;
using static Microsoft.CodeAnalysis.CSharp.SyntaxFactory;

namespace TopModel.Generator.Csharp;

public class CSharpApiServerGenerator(ILogger<CSharpApiServerGenerator> logger, IFileWriterProvider writerProvider)
    : EndpointsGeneratorBase<CsharpConfig>(logger, writerProvider)
{
    public override string Name => "CSharpApiServerGen";

    protected override bool FilterTag(string tag)
    {
        return Config.GetApiGenerationMode(tag) == ApiGenerationMode.Server;
    }

    protected override string GetFilePath(ModelFile file, string tag)
    {
        return Path.Combine(
            Config.GetApiPath(file, tag, withControllers: true),
            $"{file.Options.Endpoints.FileName.ToPascalCase()}Controller.cs"
        );
    }

    protected virtual string GetParam(IProperty param, string tag)
    {
        var sb = new StringBuilder();

        var defaultValue = Config.GetDefaultValue(param, tag);

        var type = Config.GetType(
            param,
            tag,
            nonNullable: param.Required
                && (
                    param.ParamLocation != ParamLocation.Query
                    && (param.ParamLocation != ParamLocation.FormData || param.Composition != null)
                )
                || defaultValue != "null"
        );

        var hasAnnotation = false;

        if (param.ParamLocation == ParamLocation.FormData && !type.StartsWith("IFormFile"))
        {
            sb.Append("[FromForm]");
            hasAnnotation = true;
        }
        else if (param.ParamLocation == ParamLocation.JsonBody)
        {
            sb.Append("[FromBody]");
            hasAnnotation = true;
        }
        else if (param.ParamLocation == ParamLocation.Query && type.EndsWith("[]"))
        {
            sb.Append("[FromQuery]");
            hasAnnotation = true;
        }

        if (
            param.Required
            && defaultValue == "null"
            && (
                param.ParamLocation == ParamLocation.Query
                || param.ParamLocation == ParamLocation.FormData && param.Composition == null
            )
        )
        {
            sb.Append("[Required]");
            hasAnnotation = true;
        }

        if (hasAnnotation)
        {
            sb.Append(' ');
        }

        sb.Append($@"{type} {param.GetParamName().Verbatim()}");

        if (defaultValue != "null" || !param.Required)
        {
            sb.Append($" = {defaultValue}");
        }

        return sb.ToString();
    }

    protected virtual string GetRoute(Endpoint endpoint, string tag)
    {
        var split = endpoint.FullRoute.Split("/");

        for (var i = 0; i < split.Length; i++)
        {
            if (split[i].StartsWith('{'))
            {
                var routeParamName = split[i][1..^1];
                var param = Config.GetParams(endpoint).SingleOrDefault(param => param.GetParamName() == routeParamName);

                var paramType =
                    param != null
                        ? Config.GetType(param, tag) switch
                        {
                            "int" => "int",
                            "int?" => "int",
                            "Guid" => "guid",
                            "Guid?" => "guid",
                            _ => null,
                        }
                        : null;
                if (paramType != null)
                {
                    split[i] = $"{{{routeParamName}:{paramType}}}";
                }
            }
        }

        return string.Join('/', split);
    }

    protected override async Task HandleFile(
        string filePath,
        string fileName,
        string tag,
        IList<Endpoint> endpoints,
        CancellationToken ct = default
    )
    {
        var className = $"{fileName.ToPascalCase()}Controller";
        var ns = Config.GetNamespace(endpoints[0], tag);

        var text = File.Exists(filePath)
            ? await File.ReadAllTextAsync(filePath, ct)
            : $@"using Microsoft.AspNetCore.Mvc;

namespace {ns};

public class {className} : Controller
{{

}}";

        var syntaxTree = CSharpSyntaxTree.ParseText(text, cancellationToken: ct);
        var existingController = (await syntaxTree.GetRootAsync(ct))
            .DescendantNodes()
            .OfType<ClassDeclarationSyntax>()
            .First();

        var controller = existingController;

        var indent = "    ";

        foreach (var endpoint in endpoints)
        {
            string GetSafeVariableName(string varName)
            {
                while (Config.GetParams(endpoint).Any(p => p.NameCamel == varName))
                {
                    varName = $"_{varName}";
                }

                return varName;
            }

            var ctVar = GetSafeVariableName("ct");

            var wd = new StringBuilder();

            wd.AppendLine();

            wd.AppendLine($"{indent}/// <summary>");
            wd.AppendLine($"{indent}/// {endpoint.Description}");
            wd.AppendLine($"{indent}/// </summary>");

            foreach (var param in Config.GetParams(endpoint))
            {
                wd.AppendLine(
                    $@"{indent}/// <param name=""{param.GetParamName()}"">{param.GetComment(Config, tag)}</param>"
                );
            }

            if (Config.UseCancellationTokens && !Config.NoAsyncControllers)
            {
                wd.AppendLine(
                    $@"{indent}/// <param name=""{ctVar}"">CancellationToken (HttpContext.RequestAborted).</param>"
                );
            }

            var returns = Config.GetReturns(endpoint);

            if (!Config.NoAsyncControllers || returns != null)
            {
                wd.AppendLine(
                    $"{indent}/// <returns>{(returns != null ? returns.GetComment(Config, tag) : "Task.")}</returns>"
                );
            }

            if (returns is { Domain.MediaType: string mediaType })
            {
                wd.AppendLine($@"{indent}[Produces(""{mediaType}"")]");
            }

            foreach (var (annotation, _) in Config.GetAnnotations(endpoint, tag))
            {
                wd.AppendLine($"{indent}[{annotation}]");
            }

            wd.AppendLine(
                $@"{indent}[Http{endpoint.Method.ToPascalCase(strict: true)}(""{GetRoute(endpoint, tag)}"")]"
            );
            wd.AppendLine(
                $"{indent}public {Config.GetReturnTypeName(returns, tag)} {endpoint.NamePascal}({string.Join(", ", Config.GetParams(endpoint).Select(p => GetParam(p, tag)))}{(Config.UseCancellationTokens && !Config.NoAsyncControllers ? $"{(Config.GetParams(endpoint).Any() ? ", " : string.Empty)}CancellationToken {ctVar} = default" : string.Empty)})"
            );
            wd.AppendLine($"{indent}{{");
            wd.AppendLine();
            wd.AppendLine($"{indent}}}");

            var method = (MethodDeclarationSyntax)ParseMemberDeclaration(wd.ToString())!;

            var existingMethod = controller
                .DescendantNodes()
                .OfType<MethodDeclarationSyntax>()
                .SingleOrDefault(method => method.Identifier.Text == endpoint.NamePascal);
            if (existingMethod != null)
            {
                method = method.WithBody(existingMethod.Body);
                controller = controller.ReplaceNode(existingMethod, method);
            }
            else
            {
                var index = endpoints.IndexOf(endpoint);
                var firstMethod = controller.Members.OfType<MethodDeclarationSyntax>().FirstOrDefault();
                var start = firstMethod != null ? controller.Members.IndexOf(firstMethod) : 0;
                controller = controller.WithMembers(
                    List(
                        controller
                            .Members.Take(start + index)
                            .Concat([method])
                            .Concat(controller.Members.Skip(start + index))
                    )
                );
            }
        }

        foreach (var method in controller.DescendantNodes().OfType<MethodDeclarationSyntax>())
        {
            if (
                method.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.PublicKeyword))
                && !endpoints.Any(endpoint => endpoint.NamePascal == method.Identifier.Text)
            )
            {
                controller = controller.WithMembers(
                    List(
                        controller.Members.Where(member =>
                            ((member as MethodDeclarationSyntax)?.Identifier.Text ?? string.Empty)
                            != method.Identifier.Text
                        )
                    )
                );
            }
        }

        if (controller.OpenBraceToken.HasTrailingTrivia && !controller.Members.OfType<FieldDeclarationSyntax>().Any())
        {
            controller = controller.WithOpenBraceToken(controller.OpenBraceToken.WithoutTrivia());
        }

        await using var fw = OpenFileWriter(
            filePath,
            new() { HeaderMessage = Config.GetMessage(CsharpMessage.PartiallyGeneratedFileHeader) }
        );
        fw.Write((await syntaxTree.GetRootAsync(ct)).ReplaceNode(existingController, controller).ToString());
    }
}
