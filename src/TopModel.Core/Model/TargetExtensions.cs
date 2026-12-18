namespace TopModel.Core.Model;

public static class TargetExtensions
{
    extension(Target target)
    {
        public bool IsClass => target is Target.Class or Target.EnumClass or Target.ReferenceClass;

        public bool IsProperty =>
            target
                is Target.Property
                    or Target.AssociationProperty
                    or Target.CompositionProperty
                    or Target.RegularProperty;

        public bool Matches(Class classe)
        {
            return target switch
            {
                Target.Class => true,
                Target.EnumClass => classe.EnumOverride?.Value is "true" or "class",
                Target.ReferenceClass => classe.Reference,
                _ => false,
            };
        }

        public bool Matches(IProperty property)
        {
            return target switch
            {
                Target.Property => true,
                Target.AssociationProperty => property is { Association: not null },
                Target.CompositionProperty => property is { Composition: not null },
                Target.RegularProperty => property is { Association: null, Composition: null },
                _ => false,
            };
        }
    }

    extension(IList<Target> targets)
    {
        public bool Matches(Decorator decorator)
        {
            return targets.Count == 0
                || decorator.Target.Any(dt => targets.Any(t => t == dt || t == Target.Class && dt.IsClass));
        }
    }
}
