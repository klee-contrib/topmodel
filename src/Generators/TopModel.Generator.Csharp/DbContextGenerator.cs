using Microsoft.Extensions.Logging;
using TopModel.Core;
using TopModel.Core.Model;
using TopModel.Generator.Core;
using TopModel.Utils;

namespace TopModel.Generator.Csharp;

public class DbContextGenerator(
    ILogger<DbContextGenerator> logger,
    IFileWriterProvider writerProvider,
    TranslationStore translationStore
) : ClassGroupGeneratorBase<CsharpConfig>(logger, writerProvider)
{
    private const string BuilderOptions = "NpgsqlDbContextOptionsBuilderExtensions";

    public override string Name => "CSharpDbContextGen";

    protected virtual IEnumerable<IProperty> GetAssociationProperties(IEnumerable<Class> classes, string tag)
    {
        return classes
            .Distinct()
            .OrderBy(c => c.NamePascal)
            .SelectMany(Config.GetProperties)
            .Where(p =>
                p is { Association.IsPersistent: true }
                && !p.AssociationMultiple
                && !p.IsReverseProperty
                && Config.AvailableClasses.Contains(p.Association)
                && p.Association?.Enum != EnumMode.Enum
                && Config.IsPersistent(p.Association!, Config.GetBestClassTag(p.Association!, tag))
            );
    }

    protected override IEnumerable<(string FileType, string FileName)> GetFileNames(Class classe, string tag)
    {
        if (
            classe.IsPersistent
            && classe.Type != ClassType.Interface
            && !Config.NoPersistence(tag)
            && classe.Enum != EnumMode.Enum
        )
        {
            yield return ("main", Config.GetDbContextFilePath(tag, classe.Namespace.Module));

            if (Config.UseEFComments)
            {
                yield return (
                    "comments",
                    Config.GetDbContextFilePath(tag, classe.Namespace.Module).Replace(".cs", ".comments.cs")
                );
            }
        }

        if (
            classe.IsPersistent
            && classe.Type != ClassType.Interface
            && !Config.NoPersistence(tag)
            && classe.Enum == EnumMode.Enum
            && Config.UsePostgresEnums
        )
        {
            yield return (
                "enums",
                Config
                    .GetDbContextFilePath(tag, classe.Namespace.Module)
                    .Replace($"{Config.GetDbContextName(tag, classe.Namespace.Module)}.cs", $"{BuilderOptions}.cs")
            );
        }
    }

    protected virtual async Task HandleCommentsFile(
        string fileName,
        string tag,
        string dbContextName,
        string contextNs,
        IList<Class> classes
    )
    {
        await using var w = this.OpenCSharpWriter(fileName);

        w.WriteNamespace(contextNs);

        w.AddUsing("Microsoft.EntityFrameworkCore");

        w.WriteSummary(Config.GetMessage(CsharpMessage.EfCommentsPartial));
        w.WriteClassDeclaration(dbContextName);
        w.WriteLine(1, "partial void AddComments(ModelBuilder modelBuilder)");
        w.WriteLine(1, "{");

        foreach (var classe in classes)
        {
            w.WriteLine(
                2,
                $"var {classe.NameCamel} = modelBuilder.Entity<{GetClassName(w, classe, tag, contextNs)}>();"
            );

            if (
                classe.Extends?.InheritanceStrategy != InheritanceStrategy.SingleTable
                && (
                    classe.Type != ClassType.Abstract
                    || classe.InheritanceStrategy != InheritanceStrategy.DistinctTables
                )
            )
            {
                w.WriteLine(
                    2,
                    $"{classe.NameCamel}.ToTable(t => t.HasComment(\"{classe.Comment.Replace("\"", "\\\"")}\"));"
                );
            }

            foreach (
                var property in Config
                    .GetProperties(classe)
                    .Where(p => !p.AssociationMultiple && !p.IsReverseProperty && p.Composition == null)
            )
            {
                w.WriteLine(
                    2,
                    $"{classe.NameCamel}.Property({(property.NamePascal == property.PropertyNamePascal || !Config.UseClassForAssociation(property) ? $"p => p.{property.NamePascal}" : $"\"{property.PropertyNamePascal}\"")}).HasComment(\"{property.GetComment(Config, tag).Replace("\"", "\\\"")}\");"
                );
            }

            if (classes.IndexOf(classe) < classes.Count - 1)
            {
                w.WriteLine();
            }
        }

        w.WriteLine(1, "}");
        w.WriteLine("}");
    }

    protected virtual async Task HandleEnumsFile(string fileName, string tag, string contextNs, IList<Class> classList)
    {
        await using var w = this.OpenCSharpWriter(fileName);

        w.AddUsings(classList.Select(c => Config.GetNamespace(c, Config.GetBestClassTag(c, tag))).Distinct());
        w.AddUsing("Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure");
        w.AddUsing("Npgsql.NameTranslation");

        w.WriteNamespace(contextNs);

        w.WriteSummary(Config.GetMessage(CsharpMessage.PostgresEnumsExtension));
        w.WriteClassDeclaration(BuilderOptions, isStatic: true);

        w.WriteLine(1, "private static readonly NpgsqlNullNameTranslator _nameTranslator = new();");
        w.WriteLine();

        w.WriteSummary(1, Config.GetMessage(CsharpMessage.PostgresEnumsRegister));
        w.WriteParam("builder", Config.GetMessage(CsharpMessage.NpgsqlBuilder));
        w.WriteLine(1, $"public static void MapEnums(this NpgsqlDbContextOptionsBuilder builder)");
        w.WriteLine(1, "{");
        foreach (var classe in classList)
        {
            w.WriteLine(
                2,
                $"builder.MapEnum<{GetClassName(w, classe, tag, contextNs)}>(\"{Config.GetSqlName(classe, tag)}\", nameTranslator: _nameTranslator);"
            );
        }
        w.WriteLine(1, "}");

        w.WriteLine("}");
    }

    protected override async Task HandleFile(
        string fileType,
        string fileName,
        string tag,
        IEnumerable<Class> classes,
        CancellationToken ct = default
    )
    {
        var module = classes.First().Namespace.Module;
        var dbContextName = Config.GetDbContextName(tag, module);
        var usings = new List<string> { "Microsoft.EntityFrameworkCore" };
        var contextNs = Config.GetDbContextNamespace(tag, module);

        foreach (
            var ns in classes
                .Concat(GetAssociationProperties(classes, tag).Select(ap => ap.Association!))
                .Select(c => Config.GetNamespace(c, Config.GetBestClassTag(c, tag)))
                .Distinct()
        )
        {
            usings.Add(ns);
        }

        var classList = classes.OrderBy(c => c.NamePascal).ToList();

        if (fileType == "main")
        {
            await HandleMainFile(fileName, tag, dbContextName, contextNs, classList);
        }
        else if (fileType == "comments")
        {
            await HandleCommentsFile(fileName, tag, dbContextName, contextNs, classList);
        }
        else
        {
            await HandleEnumsFile(fileName, tag, contextNs, classList);
        }
    }

    protected virtual async Task HandleMainFile(
        string fileName,
        string tag,
        string dbContextName,
        string contextNs,
        IList<Class> classes
    )
    {
        await using var w = this.OpenCSharpWriter(fileName);

        w.WriteNamespace(contextNs);

        w.AddUsing("Microsoft.EntityFrameworkCore");

        w.WriteSummary(Config.GetMessage(CsharpMessage.DbContextGenerated));

        var primaryConstructor = Config.DotnetVersion >= 8;

        w.WriteClassDeclaration(
            dbContextName,
            Config.NoBaseDbContext ? null : "DbContext",
            parameters: primaryConstructor && !Config.NoBaseDbContext
                ? $"DbContextOptions<{dbContextName}> options"
                : null,
            baseParameters: primaryConstructor && !Config.NoBaseDbContext ? "options" : null
        );

        if (!primaryConstructor && !Config.NoBaseDbContext)
        {
            w.WriteSummary(1, Config.GetMessage(CsharpMessage.DefaultConstructor));
            w.WriteParam("options", Config.GetMessage(CsharpMessage.DbContextOptions));
            w.WriteLine(1, $"public {dbContextName}(DbContextOptions<{dbContextName}> options)");
            w.WriteLine(2, ": base(options)");
            w.WriteLine(1, "{");
            w.WriteLine(1, "}");
        }

        foreach (var classe in classes)
        {
            if (classes.IndexOf(classe) > 0 || !primaryConstructor)
            {
                w.WriteLine();
            }
            w.WriteSummary(1, Config.GetMessage(CsharpMessage.DatabaseEntityAccess, Config.GetTypeName(classe)));
            w.WriteLine(
                1,
                $"public DbSet<{GetClassName(w, classe, tag, contextNs)}> {classe.PluralNamePascal} {{ get; set; }}"
            );
        }

        w.WriteLine();
        w.WriteSummary(1, Config.GetMessage(CsharpMessage.ModelCustomization));
        w.WriteParam("modelBuilder", Config.GetMessage(CsharpMessage.ModelBuilder));
        w.WriteLine(1, "protected override void OnModelCreating(ModelBuilder modelBuilder)");
        w.WriteLine(1, "{");
        w.WriteLine(2, "base.OnModelCreating(modelBuilder);");
        w.WriteLine();

        var hasFk = false;
        foreach (
            var g in GetAssociationProperties(classes, tag)
                .GroupBy(c => new
                {
                    c.Class,
                    c.Association,
                    c.Unique,
                    c.AssociationRole,
                    UseClassForAssociation = Config.UseClassForAssociation(c),
                })
        )
        {
            hasFk = true;
            w.Write(2, $"modelBuilder.Entity<{g.Key.Class}>().HasOne");

            if (g.Key.UseClassForAssociation)
            {
                w.Write($"(p => p.{g.First().NamePascal})");
            }
            else
            {
                w.Write($"<{GetClassName(w, g.Key.Association!, tag, contextNs)}>()");
            }

            w.Write($".With{(!g.Key.Unique ? "Many" : "One")}");

            if (g.Key.UseClassForAssociation && g.Single().ReverseProperty != null)
            {
                w.Write($"(p => p.{g.Single().ReverseProperty?.NamePascal})");
            }
            else
            {
                w.Write($"()");
            }

            if (!g.Key.UseClassForAssociation)
            {
                w.Write(
                    $".HasForeignKey{(!g.Key.Unique ? string.Empty : $"<{GetClassName(w, g.Key.Class, tag, contextNs)}>")}(p => {(g.Count() == 1 ? $"p.{g.Single().NamePascal}" : $"new {{ {string.Join(", ", g.Select(p => $"p.{p.NamePascal}"))} }}")})"
                );
            }
            else if (g.Key.Unique)
            {
                w.Write(
                    $".HasForeignKey<{GetClassName(w, g.Key.Class, tag, contextNs)}>(\"{g.Single().PropertyNamePascal}\")"
                );
            }
            else if (g.Key.AssociationRole != null)
            {
                w.Write($".HasForeignKey(\"{g.Single().PropertyNamePascal}\")");
            }

            w.WriteLine(".OnDelete(DeleteBehavior.Restrict);");
        }

        if (hasFk)
        {
            w.WriteLine();
        }

        var hasPk = false;
        foreach (
            var classe in classes
                .Distinct()
                .Where(c =>
                    Config.NoSchemaAttributes && c.PrimaryKey.Any()
                    || c.PrimaryKey.Count() > 1
                    || c.PrimaryKey.Any(Config.UseClassForAssociation)
                )
                .OrderBy(c => c.NamePascal)
        )
        {
            hasPk = true;
            var expr =
                classe.PrimaryKey.Any(Config.UseClassForAssociation)
                    ? string.Join(", ", classe.PrimaryKey.Select(p => $"\"{p.PropertyNamePascal}\""))
                : classe.PrimaryKey.Count() > 1
                    ? $"p => new {{ {string.Join(", ", classe.PrimaryKey.Select(p => $"p.{p.NamePascal}"))} }}"
                : $"p => p.{classe.PrimaryKey.Single().NamePascal}";
            w.WriteLine(2, $"modelBuilder.Entity<{GetClassName(w, classe, tag, contextNs)}>().HasKey({expr});");
        }

        if (hasPk)
        {
            w.WriteLine();
        }

        var hasPropConfig = false;
        foreach (var classe in classes.Distinct().OrderBy(c => c.NamePascal))
        {
            var entity = $"modelBuilder.Entity<{GetClassName(w, classe, tag, contextNs)}>()";

            var tableClass =
                classe.Extends?.InheritanceStrategy == InheritanceStrategy.SingleTable ? classe.Extends : classe;

            if (Config.NoSchemaAttributes && Config.HasTableAnnotation(tableClass, tag, out var schema))
            {
                hasPropConfig = true;
                w.WriteLine(
                    2,
                    $"{entity}.ToTable(\"{Config.GetSqlName(tableClass, tag)}\"{(schema != null ? $", \"{schema}\"" : string.Empty)});"
                );
            }

            foreach (var property in Config.GetProperties(classe))
            {
                var propertyConfig = new List<string>();
                var type = Config.GetClassPropertyType(property, tag);

                if (Config.HasNotMappedAnnotation(property, tag))
                {
                    if (Config.NoSchemaAttributes)
                    {
                        hasPropConfig = true;
                        w.WriteLine(2, $"{entity}.Ignore(p => p.{property.NamePascal});");
                    }
                }
                else
                {
                    if (
                        Config.NoSchemaAttributes && Config.HasColumnAnnotation(property, new HashSet<string>(), tag)
                        || !property.AssociationMultiple
                            && !property.IsReverseProperty
                            && Config.UseClassForAssociation(property)
                    )
                    {
                        propertyConfig.Add($"HasColumnName(\"{Config.GetSqlName(property, tag)}\")");
                    }

                    if (Config.NoSchemaAttributes && Config.HasRequiredAnnotation(property, tag))
                    {
                        propertyConfig.Add("IsRequired()");
                    }

                    if (Config.NoSchemaAttributes && Config.HasDatabaseGeneratedNoneAnnotation(property, type))
                    {
                        propertyConfig.Add("ValueGeneratedNever()");
                    }
                }

                var hasConversion =
                    property.EnumProperty != null
                    && Config.UniqueValueGeneration.CanEnum
                    && (property.EnumProperty?.Class.Enum != EnumMode.Enum || !Config.UsePostgresEnums);

                if (hasConversion && !Config.UseClassForAssociation(property))
                {
                    propertyConfig.Add(
                        $"HasConversion<{Config.GetImplementation(property.Domain, tag)?.Type ?? string.Empty}>()"
                    );
                }

                if (
                    Config.NoSchemaAttributes && Config.HasStringLengthAnnotation(property, type)
                    || property.Domain?.Length != null && hasConversion
                )
                {
                    propertyConfig.Add($"HasMaxLength({property.Domain!.Length})");
                }

                if (property.Domain?.Length != null && property.Domain?.Scale != null)
                {
                    propertyConfig.Add($"HasPrecision({property.Domain.Length}, {property.Domain.Scale})");
                }

                if (propertyConfig.Count > 0)
                {
                    hasPropConfig = true;
                    w.Write(2, $"{entity}.Property(");
                    w.Write(
                        !Config.UseClassForAssociation(property)
                            ? $"p => p.{property.NamePascal}"
                            : $"\"{property.PropertyNamePascal}\""
                    );
                    w.WriteLine($").{string.Join('.', propertyConfig)};");
                }
            }
        }

        if (hasPropConfig)
        {
            w.WriteLine();
        }

        var hasJson = false;
        foreach (
            var cp in classes
                .Distinct()
                .SelectMany(c => Config.GetProperties(c).Where(p => p is { Composition: not null }))
        )
        {
            hasJson = true;
            w.WriteLine(
                2,
                $@"modelBuilder.Entity<{GetClassName(w, cp.Class, tag, contextNs)}>().Complex{(cp.Domain?.Collection == true ? "Collection" : "Property")}(p => p.{cp.NamePascal}, p =>"
            );
            w.WriteLine(2, "{");
            w.WriteLine(3, $"p.ToJson(\"{Config.GetSqlName(cp, tag)}\");");

            void HandleComposition(Class classe, int indentLevel)
            {
                foreach (var prop in classe.Properties.Where(p => p.Composition != null))
                {
                    w.Write(
                        indentLevel,
                        $"p.Complex{(prop.Domain?.Collection == true ? "Collection" : "Property")}(p => p.{prop.NamePascal}"
                    );
                    if (prop.Composition!.Properties.Any(p => p.Composition != null))
                    {
                        w.WriteLine(", p =>");
                        w.WriteLine(indentLevel, "{");
                        HandleComposition(prop.Composition!, indentLevel + 1);
                        w.WriteLine(indentLevel, "});");
                    }
                    else
                    {
                        w.WriteLine(");");
                    }
                }
            }

            HandleComposition(cp.Composition!, 3);
            w.WriteLine(2, "});");
        }

        if (hasJson)
        {
            w.WriteLine();
        }

        var hasSequence = false;
        foreach (var property in classes.SelectMany(Config.GetProperties).Where(p => p.GeneratedValue != null))
        {
            var sequenceName = Config.UseLowerCaseSqlNames(tag)
                ? Config.GetSequenceName(property, tag)?.ToLower()
                : Config.GetSequenceName(property, tag);
            if (sequenceName != null)
            {
                hasSequence = true;
                w.WriteLine(
                    2,
                    $"modelBuilder.HasSequence(\"{sequenceName}\").StartsAt({property.GeneratedValue!.Start}).IncrementsBy({property.GeneratedValue!.Increment});"
                );

                var classesWithSequence = new List<Class>();
                if (
                    property.Class.Type != ClassType.Abstract
                    || property.Class.InheritanceStrategy != InheritanceStrategy.DistinctTables
                )
                {
                    classesWithSequence.Add(property.Class);
                }

                if (property.Class.InheritanceStrategy == InheritanceStrategy.DistinctTables)
                {
                    classesWithSequence.AddRange(classes.Where(c => c.Extends == property.Class));
                }

                foreach (var classeWithSequence in classesWithSequence)
                {
                    w.Write(
                        2,
                        $"modelBuilder.Entity<{GetClassName(w, classeWithSequence, tag, contextNs)}>().Property("
                    );

                    if (Config.UseClassForAssociation(property))
                    {
                        w.Write($"\"{property.PropertyNamePascal}\"");
                    }
                    else
                    {
                        w.Write($"p => p.{property.NamePascal}");
                    }

                    w.WriteLine($").UseHiLo(\"{sequenceName}\");");
                }
            }
            else if (property.GeneratedValue!.Start != 1 || property.GeneratedValue!.Increment != 1)
            {
                w.Write(2, $"modelBuilder.Entity<{GetClassName(w, property.Class, tag, contextNs)}>().Property(");

                if (Config.UseClassForAssociation(property))
                {
                    w.Write($"\"{property.PropertyNamePascal}\"");
                }
                else
                {
                    w.Write($"p => p.{property.NamePascal}");
                }

                w.WriteLine(
                    $").UseIdentityColumn({property.GeneratedValue!.Start}, {property.GeneratedValue!.Increment});"
                );
            }
        }

        if (hasSequence)
        {
            w.WriteLine();
        }

        var hasTphOrTpc = false;
        foreach (var classe in classes.Where(c => c.InheritanceStrategy == InheritanceStrategy.SingleTable))
        {
            if (classe.DiscriminatorProperty == null)
            {
                continue;
            }

            hasTphOrTpc = true;
            w.WriteLine(2, $"modelBuilder.Entity<{GetClassName(w, classe, tag, contextNs)}>()");
            if (Config.GetProperties(classe).Contains(classe.DiscriminatorProperty))
            {
                if (Config.UseClassForAssociation(classe.DiscriminatorProperty))
                {
                    w.Write(
                        3,
                        $".HasDiscriminator<{Config.GetType(classe.DiscriminatorProperty, tag, forceAssociationPropertyType: true, nonNullable: Config.RequiredNonNullable(tag))}>(\"{classe.DiscriminatorProperty.PropertyNamePascal}\")"
                    );
                }
                else
                {
                    w.Write(3, $".HasDiscriminator(p => p.{classe.DiscriminatorProperty.NamePascal})");
                }
            }
            else
            {
                w.Write(3, $".HasDiscriminator<string>(\"{Config.GetSqlName(classe.DiscriminatorProperty, tag)}\")");
            }

            var subClasses = (classe.Type == ClassType.Regular ? new[] { classe } : [])
                .Concat(classes.Where(c => c.Extends == classe))
                .ToList();

            w.WriteLine(subClasses.Count > 0 ? string.Empty : ";");

            foreach (var subClasse in subClasses)
            {
                var rawValue = subClasse.DiscriminatorValue ?? subClasse.SqlName;
                w.Write(
                    3,
                    $".HasValue<{GetClassName(w, subClasse, tag, contextNs)}>({(classe.DiscriminatorProperty == null
                        ? $"\"{rawValue}\""
                        : GetValue(classe.DiscriminatorProperty, rawValue, tag, contextNs))})"
                );
                w.WriteLine(subClasses[^1] == subClasse ? ";" : string.Empty);
            }
        }

        foreach (var classe in classes.Where(c => c.InheritanceStrategy == InheritanceStrategy.DistinctTables))
        {
            hasTphOrTpc = true;
            w.WriteLine(
                2,
                $"modelBuilder.Entity<{GetClassName(w, classe, tag, contextNs)}>().UseTpcMappingStrategy();"
            );
        }

        if (hasTphOrTpc)
        {
            w.WriteLine();
        }

        var resourceProperties = classes
            .Where(c => c.DefaultProperty != null && c.Enum != null && c.Values.Count > 0)
            .Select(c => c.DefaultProperty!.ResourceProperty)
            .Distinct()
            .OrderBy(c => c.SqlName);
        var hasResourcePartial =
            (
                Config.PersistedPropertiesResources
                    && classes.SelectMany(p => p.Properties).Any(p => p.ResourceProperty.Label != null)
                || Config.PersistedReferencesResources && resourceProperties.Any()
            ) && Config.AvailableClasses.Any(c => c.Translation);

        var hasIndex = false;
        foreach (
            var idx in classes
                .Distinct()
                .OrderBy(c => c.NamePascal)
                .SelectMany(c =>
                    c.Indexes.Where(idx =>
                        idx.Properties.Count > 1
                        || !(
                            idx.Unique
                            && Config
                                .GetProperties(c)
                                .Any(p => p.Association != null && p.Unique && p == idx.Properties.Single())
                        )
                    )
                )
        )
        {
            hasIndex = true;
            var expr =
                idx.Properties.Any(p => Config.UseClassForAssociation(p))
                    ? string.Join(", ", idx.Properties.Select(p => $"\"{p.PropertyNamePascal}\""))
                : idx.Properties.Count == 1 ? $"p => p.{idx.Properties.Single().NamePascal}"
                : $"p => new {{ {string.Join(", ", idx.Properties.Select(p => $"p.{p.NamePascal}"))} }}";
            w.WriteLine(
                2,
                $"modelBuilder.Entity<{GetClassName(w, idx.Properties[0].Class, tag, contextNs)}>().HasIndex({expr}){(idx.Unique ? ".IsUnique()" : string.Empty)};"
            );
        }

        if (hasIndex)
        {
            w.WriteLine();
        }

        var hasResourceIndex = false;

        if (Config.PersistedReferencesResources && Config.AvailableClasses.Any(c => c.Translation))
        {
            foreach (var translationClass in classes.Where(c => c.Translation))
            {
                hasResourceIndex = true;
                w.WriteLine(
                    2,
                    $"modelBuilder.Entity<{GetClassName(w, translationClass, tag, contextNs)}>().HasIndex(p => p.{translationClass.PrimaryKey.Single(p => p != translationClass.LocaleProperty).NamePascal});"
                );
            }

            foreach (var fkProperty in resourceProperties)
            {
                hasResourceIndex = true;
                foreach (var classe in classes.Where(c => c.DefaultProperty?.ResourceProperty == fkProperty))
                {
                    w.WriteLine(
                        2,
                        $"modelBuilder.Entity<{GetClassName(w, classe, tag, contextNs)}>().HasIndex(p => p.{classe.DefaultProperty!.NamePascal});"
                    );
                }
            }
        }

        if (hasResourceIndex)
        {
            w.WriteLine();
        }

        var hasData = false;
        foreach (var classe in classes.Distinct().Where(c => c.Values.Count > 0).OrderBy(c => c.NamePascal))
        {
            hasData = true;

            var hasClassAssociations = Config.GetProperties(classe).Any(p => Config.UseClassForAssociation(p));

            w.Write(2, $"modelBuilder.Entity<{GetClassName(w, classe, tag, contextNs)}>().HasData(");
            if (classe.Enum == EnumMode.Class && classe.Readonly && !hasClassAssociations)
            {
                w.Write($"{GetClassName(w, classe, tag, contextNs, classes)}.Values");
            }
            else
            {
                foreach (var refValue in classe.Values)
                {
                    w.WriteLine();
                    w.Write(
                        $"            new {(hasClassAssociations ? string.Empty : $"{GetClassName(w, classe, tag, contextNs)} ")}{{"
                    );

                    foreach (var refProp in refValue.Values.ToList())
                    {
                        var value = GetValue(refProp.Property, refProp.Value, tag, contextNs);

                        w.AddUsings(Config.GetValueImports(refProp.Property, tag, refProp.Value));

                        if (
                            classe.Reference
                            && refProp.Property == classe.DefaultProperty
                            && Config.TranslateReferences == true
                        )
                        {
                            value = $"\"{refValue.ResourceKey}\"";
                        }

                        w.Write($" {refProp.Property.PropertyNamePascal} = {value}");
                        if (refValue.Values.ToList().IndexOf(refProp) < refValue.Values.Count() - 1)
                        {
                            w.Write(",");
                        }
                    }

                    w.Write(" }");

                    if (classe.Values.IndexOf(refValue) < classe.Values.Count - 1)
                    {
                        w.Write(",");
                    }
                }
            }

            w.WriteLine(");");
        }

        if (hasData)
        {
            w.WriteLine();
        }

        if (Config.UseEFComments)
        {
            w.WriteLine(2, "AddComments(modelBuilder);");
        }

        if (hasResourcePartial)
        {
            foreach (var lang in translationStore.Translations.Keys)
            {
                w.WriteLine(2, $"Add{lang.ToPascalCase()}Resources(modelBuilder);");
            }
        }

        w.WriteLine(2, "OnModelCreatingPartial(modelBuilder);");
        w.WriteLine(1, "}");

        if (Config.UseEFComments)
        {
            w.WriteLine();
            w.WriteLine(1, "partial void AddComments(ModelBuilder modelBuilder);");
        }

        if (hasResourcePartial)
        {
            foreach (var lang in translationStore.Translations.Keys.Order(StringComparer.Ordinal))
            {
                w.WriteLine();
                w.WriteLine(1, $"partial void Add{lang.ToPascalCase()}Resources(ModelBuilder modelBuilder);");
            }
        }

        w.WriteLine();
        w.WriteLine(1, "partial void OnModelCreatingPartial(ModelBuilder modelBuilder);");

        w.WriteLine("}");
    }

    private string GetClassName(
        CSharpWriter w,
        Class classe,
        string tag,
        string contextNs,
        IList<Class>? classes = null
    )
    {
        var classTag = Config.GetBestClassTag(classe, tag);
        var classNs = Config.GetNamespace(classe, classTag);
        var className = Config.GetTypeName(classe);

        if (
            classNs.Split(".").Contains(className)
            || classes != null && classes.Any(c => c.PluralNamePascal == className)
        )
        {
            return $"{Config.GetNamespace(classe, classTag, contextNs)}.{className}";
        }
        else
        {
            w.AddUsing(classNs);
            return className;
        }
    }

    private string? GetValue(IProperty property, string rawValue, string tag, string contextNs)
    {
        var targetClass = property.Association ?? property.Class;
        var value = Config.GetValue(property, tag, rawValue);
        if (targetClass != null && value.StartsWith(targetClass.PluralNamePascal))
        {
            value = $"{Config.GetNamespace(targetClass, tag, contextNs)}.{value}";
        }

        if (property.ReadonlyEnumClassAssociation != null)
        {
            value += $".{property.AssociationProperty!.NamePascal}";
        }

        return value;
    }
}
