namespace TopModel.Core.Model;

public record DecoratorInstance(Decorator Decorator, IDictionary<string, ParameterValue> Parameters)
    : ParametersInstance(Parameters);
