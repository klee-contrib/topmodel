namespace TopModel.Core.Model;

public record AnnotationInstance(Annotation Annotation, IDictionary<string, ParameterValue> Parameters)
    : ParametersInstance(Parameters);
