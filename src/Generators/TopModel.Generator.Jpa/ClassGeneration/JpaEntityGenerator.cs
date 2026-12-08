using Microsoft.Extensions.Logging;
using TopModel.Core.Model;
using TopModel.Core.Model.Implementation;
using TopModel.Generator.Jpa.ClassGeneration.Utils;
using TopModel.Utils;

namespace TopModel.Generator.Jpa.ClassGeneration;

/// <summary>
/// Générateur de fichiers de modèles JPA.
/// </summary>
public class JpaEntityGenerator(ILogger<JpaEntityGenerator> logger, IFileWriterProvider writerProvider)
    : JavaClassGeneratorBase(logger, writerProvider)
{
    private JavaEnumGeneratorHelper? _javaEnumGeneratorHelper;
    public override string Name => "JpaEntityGen";

    protected override JavaEnumGeneratorHelper JavaConstructorGenerator
    {
        get
        {
            _javaEnumGeneratorHelper ??= new JavaEnumGeneratorHelper(Config);
            return _javaEnumGeneratorHelper;
        }
    }

    protected override bool FilterClass(Class classe)
    {
        return classe.Type != ClassType.Interface && classe.IsPersistent && classe.Enum != EnumMode.Enum;
    }

    protected override IEnumerable<JavaAnnotation> GetAnnotations(Class classe, string tag)
    {
        foreach (var a in base.GetAnnotations(classe, tag))
        {
            yield return a;
        }

        yield return new JavaAnnotation("Entity", imports: "jakarta.persistence.Entity");
        if (Config.AvailableClasses.Any(c => c.Extends == classe))
        {
            yield return new JavaAnnotation("Inheritance", imports: "jakarta.persistence.Inheritance").AddAttribute(
                "strategy",
                $"InheritanceType.{classe.InheritanceStrategy switch { InheritanceStrategy.SingleTable => "SINGLE_TABLE", InheritanceStrategy.DistinctTables => "TABLE_PER_CLASS", _ => "JOINED" }}",
                "jakarta.persistence.InheritanceType"
            );

            if (classe.InheritanceStrategy == InheritanceStrategy.SingleTable && classe.DiscriminatorProperty != null)
            {
                var discriminatorAnnotation = new JavaAnnotation(
                    "DiscriminatorColumn",
                    imports: "jakarta.persistence.DiscriminatorColumn"
                ).AddAttribute("name", $"\"{Config.GetSqlName(classe.DiscriminatorProperty, tag)}\"");

                yield return discriminatorAnnotation;
            }
        }

        if (
            classe.InheritanceStrategy == InheritanceStrategy.SingleTable && classe.Type != ClassType.Abstract
            || classe.Extends?.InheritanceStrategy == InheritanceStrategy.SingleTable
        )
        {
            yield return new JavaAnnotation(
                "DiscriminatorValue",
                $"\"{classe.DiscriminatorValue ?? classe.SqlName}\"",
                "jakarta.persistence.DiscriminatorValue"
            );
        }

        if (
            (classe.InheritanceStrategy != InheritanceStrategy.DistinctTables || classe.Type == ClassType.Regular)
            && classe.Extends?.InheritanceStrategy != InheritanceStrategy.SingleTable
        )
        {
            var tableAnnotation = new JavaAnnotation("Table", imports: "jakarta.persistence.Table").AddAttribute(
                "name",
                $@"""{Config.GetSqlName(classe, tag)}"""
            );

            var uks = classe.Indexes.Where(idx =>
                idx.Unique
                && (
                    idx.Properties.Count > 1
                    || !Config
                        .GetProperties(classe)
                        .Any(p => p.Association != null && p.Unique && p == idx.Properties.Single())
                )
            );

            var ukAnnotations = uks.Select(uk =>
                    new JavaAnnotation(
                        "UniqueConstraint",
                        imports: "jakarta.persistence.UniqueConstraint"
                    ).AddAttribute(
                        "columnNames",
                        uk.Properties.Select(u => $@"""{Config.GetSqlName(u, tag)}""").ToArray()
                    )
                )
                .ToList();

            if (ukAnnotations.Count > 0)
            {
                tableAnnotation.AddAttribute("uniqueConstraints", ukAnnotations);
            }

            var nonUniqueIndexes = classe.Indexes.Where(i => !i.Unique).ToList();
            if (nonUniqueIndexes.Count > 0)
            {
                tableAnnotation.AddAttribute(
                    "indexes",
                    nonUniqueIndexes.Select(idx =>
                    {
                        return new JavaAnnotation("Index", imports: "jakarta.persistence.Index")
                            .AddAttribute("name", $@"""{Config.GetSqlName(idx, tag)}""")
                            .AddAttribute(
                                "columnList",
                                $@"""{string.Join(", ", idx.Properties.Select(p => Config.GetSqlName(p, tag)))}"""
                            );
                    })
                );
            }

            yield return tableAnnotation;
        }

        if (classe.PrimaryKey.Count() > 1)
        {
            yield return new JavaAnnotation("IdClass", imports: "jakarta.persistence.IdClass").AddAttribute(
                "value",
                $"{classe.NamePascal}.{classe.NamePascal}Id.class"
            );
        }

        if (classe.Reference)
        {
            var cacheAnnotation = new JavaAnnotation("Cache", imports: "org.hibernate.annotations.Cache");
            if (classe.Readonly)
            {
                yield return new JavaAnnotation("Immutable", imports: "org.hibernate.annotations.Immutable");
                cacheAnnotation.AddAttribute(
                    "usage",
                    "CacheConcurrencyStrategy.READ_ONLY",
                    "org.hibernate.annotations.CacheConcurrencyStrategy"
                );
            }
            else
            {
                cacheAnnotation.AddAttribute(
                    "usage",
                    "CacheConcurrencyStrategy.READ_WRITE",
                    "org.hibernate.annotations.CacheConcurrencyStrategy"
                );
            }

            yield return cacheAnnotation;
        }
    }

    protected virtual JavaClass GetCompositePrimaryKeyClass(Class classe, string tag)
    {
        var javaClass = new JavaClass($"{classe.NamePascal}Id") { Visibility = "public", Modifier = "static" };
        foreach (var pk in classe.PrimaryKey)
        {
            var annotations = new List<JavaAnnotation>();
            annotations.AddRange(JpaModelPropertyGenerator.GetDomainAnnotations(pk, tag));
            if (
                pk is { Association: Class { Enum: not EnumMode.Enum } a, UseClassForAssociation: true }
                && Config.AvailableClasses.Contains(a)
            )
            {
                annotations.AddRange(JpaModelPropertyGenerator.GetJpaAssociationAnnotations(pk, tag));
            }
            else
            {
                annotations.Add(JpaModelPropertyGenerator.GetColumnAnnotation(pk, tag));

                if (JpaModelPropertyGenerator.ShouldWriteEnumAnnotation(pk))
                {
                    annotations.Add(JpaModelPropertyGenerator.EnumAnnotation);
                }
            }
            var field = new JavaField(Config.GetType(pk, tag), pk.NameCamel).AddRange(annotations);
            javaClass.Add(field);
        }

        foreach (var pk in classe.PrimaryKey)
        {
            var getter = JpaModelPropertyGenerator.GetGetter(tag, pk);
            var setter = JpaModelPropertyGenerator.GetSetter(tag, pk);
            javaClass.Add(getter);
            javaClass.Add(setter);
        }

        var equalsMethod = new JavaMethod("boolean", "equals") { Visibility = "public" }
            .AddParameter(new JavaMethodParameter("java.util.Objects", "Object", "o"))
            .AddBodyLine("if (o == this) {")
            .AddBodyLine(1, "return true;")
            .AddBodyLine("}")
            .AddBodyLine()
            .AddBodyLine("if (o == null) {")
            .AddBodyLine(1, "return false;")
            .AddBodyLine("}")
            .AddBodyLine()
            .AddBodyLine("if (this.getClass() != o.getClass()) {")
            .AddBodyLine(1, "return false;")
            .AddBodyLine("}")
            .AddBodyLine()
            .AddBodyLine($"{classe.NamePascal}Id oId = ({classe.NamePascal}Id) o;");
        var associations = classe.PrimaryKey.Where(p =>
            p is { Association: Class { Enum: not EnumMode.Enum } a, UseClassForAssociation: true }
            && Config.AvailableClasses.Contains(a)
        );
        if (associations.Any())
        {
            equalsMethod.AddBodyLine();
            equalsMethod.AddBodyLine(
                @$"if ({string.Join(" || ", associations.Select(pk => pk.NameCamel).Select(pk => $"this.{pk} == null || oId.{pk} == null"))}) {{"
            );
            equalsMethod.AddBodyLine(1, "return false;");
            equalsMethod.AddBodyLine("}");
        }

        equalsMethod.AddBodyLine();
        var pkComparisons = classe
            .PrimaryKey.Select(pk =>
            {
                var getter = GetterToCompareCompositePkPk(pk, tag);
                return $"Objects.equals(this.{pk.NameCamel}{getter}, oId.{pk.NameCamel}{getter})";
            })
            .ToList();
        for (var i = 0; i < pkComparisons.Count; i++)
        {
            var isFirst = i == 0;
            var isLast = i == pkComparisons.Count - 1;
            equalsMethod.AddBodyLine(
                isFirst ? 0 : 2,
                $"{(isFirst ? "return " : "&& ")}{pkComparisons[i]}{(isLast ? ";" : string.Empty)}"
            );
        }

        javaClass.Add(equalsMethod);

        var hashCodeMethod = new JavaMethod("int", "hashCode") { Visibility = "public" }.AddAnnotation(
            new JavaAnnotation("Override")
        );
        hashCodeMethod.AddBodyLine(
            $"return Objects.hash({string.Join(", ", classe.PrimaryKey.Select(pk =>
            {
                var getter = GetterToCompareCompositePkPk(pk, tag);
                return string.IsNullOrEmpty(getter)
                    ? pk.NameCamel
                    : $"{pk.NameCamel} == null ? null : {pk.NameCamel}{getter}";
            }))});"
        );
        hashCodeMethod.AddImports("java.util.Objects");
        javaClass.Add(hashCodeMethod);
        return javaClass;
    }

    protected override IEnumerable<JavaConstructor> GetConstuctors(Class classe, string tag)
    {
        if (classe.Enum == EnumMode.Class && classe.Readonly)
        {
            var allArgsConstructor = JavaConstructorGenerator.GetAllArgsConstructor(classe, tag);
            if (allArgsConstructor.Parameters.Count > 0)
            {
                allArgsConstructor.Visibility = "private";
                return [JavaConstructorGenerator.GetNoArgConstructor(classe, tag), allArgsConstructor];
            }

            return [];
        }

        return base.GetConstuctors(classe, tag);
    }

    protected override IEnumerable<JavaField> GetFields(Class classe, string tag)
    {
        if (classe.Enum == EnumMode.Class && classe.Readonly)
        {
            foreach (var javaFinalField in JavaConstructorGenerator.GetConstFields(classe, tag))
            {
                yield return javaFinalField;
            }
            yield return JavaConstructorGenerator.GetStaticValuesList(classe);
        }
        if (
            classe.PrimaryKey.Count() == 1
            && classe.PrimaryKey.First() is { Association: Class association, AssociationProperty: IProperty ap } pk
        )
        {
            var javaField = new JavaField(
                Config.GetType(ap, tag, forceAssociationPropertyType: true),
                pk.PropertyNameCamel
            )
                .AddCommentLine(
                    Config.GetMessage(
                        JpaMessage.TechnicalIdentifier,
                        association.GetImport(Config, tag),
                        association.NamePascal
                    )
                )
                .Add(JpaModelPropertyGenerator.IdAnnotation);
            javaField.AddImports(ap.GetTypeImports(Config, tag));
            javaField.AddRange(JpaModelPropertyGenerator.GetDomainAnnotations(ap, tag));
            if (JpaModelPropertyGenerator.ShouldWriteEnumAnnotation(ap))
            {
                javaField.Add(JpaModelPropertyGenerator.EnumAnnotation);
            }

            yield return javaField;
        }
        foreach (var field in JpaModelPropertyGenerator.GetFields(classe, tag))
        {
            yield return field;
        }
    }

    protected override string GetFileName(Class classe, string tag)
    {
        return Path.Combine(
            Config.OutputDirectory,
            Config.ResolveVariables(Config.EntitiesPath, tag, module: classe.Namespace.Module).ToFilePath(),
            $"{classe.NamePascal}.java"
        );
    }

    protected override IEnumerable<JavaMethod> GetGetters(Class classe, string tag)
    {
        foreach (var getter in base.GetGetters(classe, tag))
        {
            yield return getter;
        }

        var mapIdGetter = JpaModelPropertyGenerator.GetMapIdPropertyGetter(classe, tag);
        if (mapIdGetter != null)
        {
            yield return mapIdGetter;
        }
    }

    protected override IEnumerable<JavaClass> GetInnerClasses(Class classe, string tag)
    {
        if (Config.FieldsEnum.Contains(AnnotationConstraint.Persisted) && Config.GetAvailableProperties(classe).Any())
        {
            var fieldEnum = GetFieldsEnum(classe, tag);
            yield return fieldEnum;
        }

        if (classe.PrimaryKey.Count() > 1)
        {
            yield return GetCompositePrimaryKeyClass(classe, tag);
        }
    }

    protected virtual JavaMethod? GetMapIdPropertySetter(Class classe, string tag)
    {
        if (
            classe.PrimaryKey.Count() == 1
            && classe.PrimaryKey.FirstOrDefault() is { AssociationProperty: IProperty ap, UseClassForAssociation: true }
        )
        {
            var propertyName = classe.PrimaryKey.First().PropertyNameCamel;
            var propertyType = Config.GetType(ap, tag);
            string setterName = $"set{classe.PrimaryKey.First().PropertyNamePascal}";
            var method = new JavaMethod("void", setterName)
            {
                Visibility = "public",
                Comment = Config.GetMessage(JpaMessage.Setter, classe.GetImport(Config, tag), propertyName),
            }.AddParameter(
                new JavaMethodParameter(propertyType, propertyName)
                {
                    Comment = Config.GetMessage(JpaMessage.Setter, classe.GetImport(Config, tag), propertyName),
                }
            );
            method.AddImports(Config.GetDomainImports(ap, tag));
            method.AddBodyLine(@$"this.{propertyName} = {propertyName};");
            return method;
        }
        return null;
    }

    protected override IEnumerable<JavaMethod> GetMethods(Class classe, string tag)
    {
        foreach (var method in base.GetMethods(classe, tag))
        {
            yield return method;
        }
        if (Config.AssociationAdders)
        {
            foreach (var method in GetAdders(classe, tag))
            {
                yield return method;
            }
        }
        if (Config.AssociationRemovers)
        {
            foreach (var method in GetRemovers(classe, tag))
            {
                yield return method;
            }
        }

        if (classe.Enum == EnumMode.Class && classe.Readonly && classe.EnumKey != null)
        {
            yield return JavaConstructorGenerator.GetGetValueStaticMethod(classe, tag);
        }
    }

    protected override IEnumerable<JavaMethod> GetSetters(Class classe, string tag)
    {
        if (classe.Enum == EnumMode.Class && classe.Readonly)
        {
            yield break;
        }

        foreach (var setter in base.GetSetters(classe, tag))
        {
            yield return setter;
        }

        var mapIdSetter = GetMapIdPropertySetter(classe, tag);
        if (mapIdSetter != null)
        {
            yield return mapIdSetter;
        }
    }

    protected virtual string GetterToCompareCompositePkPk(IProperty pk, string tag)
    {
        if (
            pk
                is {
                    AssociationProperty: IProperty ap,
                    Association.Enum: not EnumMode.Enum,
                    UseClassForAssociation: true
                }
            && Config.AvailableClasses.Contains(pk.Association)
        )
        {
            return $".{Config.GetGetterName(ap, tag)}()";
        }

        return string.Empty;
    }

    private IEnumerable<JavaMethod> GetAdders(Class classe, string tag)
    {
        foreach (
            var ap in Config
                .GetProperties(classe)
                .Where(p =>
                    p.AssociationMultiple && p.UseClassForAssociation && Config.AvailableClasses.Contains(p.Association)
                )
        )
        {
            if (ap.ReverseProperty != null)
            {
                var propertyName = ap.NameCamel;
                var adder = new JavaMethod("void", $"add{ap.Association!.NamePascal}{ap.AssociationRole}")
                {
                    Comment = Config.GetMessage(JpaMessage.AddValue, classe.GetImport(Config, tag), propertyName),
                }
                    .AddParameter(
                        new JavaMethodParameter(ap.Association!.NamePascal, ap.Association!.NameCamel)
                        {
                            Comment = Config.GetMessage(JpaMessage.AddValueParameter, ap.ReverseProperty!.NameCamel),
                        }
                    )
                    .AddBodyLine(@$"this.{propertyName}.add({ap.Association!.NameCamel});");
                if (ap.ReverseProperty!.AssociationMultiple)
                {
                    adder.AddBodyLine(@$"{ap.Association!.NameCamel}.get{ap.ReverseProperty!.NamePascal}().add(this);");
                }
                else
                {
                    adder.AddBodyLine(@$"{ap.Association!.NameCamel}.set{ap.ReverseProperty!.NamePascal}(this);");
                }

                yield return adder;
            }
        }
    }

    private IEnumerable<JavaMethod> GetRemovers(Class classe, string tag)
    {
        foreach (
            var ap in Config
                .GetProperties(classe)
                .Where(p =>
                    p.AssociationMultiple && p.UseClassForAssociation && Config.AvailableClasses.Contains(p.Association)
                )
        )
        {
            if (ap.ReverseProperty != null)
            {
                var propertyName = ap.NameCamel;
                var remover = new JavaMethod("void", $"remove{ap.Association!.NamePascal}{ap.AssociationRole}")
                {
                    Comment = Config.GetMessage(JpaMessage.RemoveValue, classe.GetImport(Config, tag), propertyName),
                }
                    .AddParameter(
                        new JavaMethodParameter(ap.Association!.NamePascal, ap.Association!.NameCamel)
                        {
                            Comment = Config.GetMessage(JpaMessage.ValueToRemove, ap.Association!.NameCamel),
                        }
                    )
                    .AddBodyLine(@$"this.{propertyName}.remove({ap.Association!.NameCamel});");
                if (ap.ReverseProperty!.AssociationMultiple)
                {
                    remover.AddBodyLine(
                        @$"{ap.Association!.NameCamel}.get{ap.ReverseProperty!.NamePascal}().remove(this);"
                    );
                }
                else
                {
                    remover.AddBodyLine(@$"{ap.Association!.NameCamel}.set{ap.ReverseProperty!.NamePascal}(null);");
                }
                yield return remover;
            }
        }
    }
}
