using OrderProcessor.Core.Domain;

namespace OrderProcessor.Core.Guards;

public interface ITransitionGuard
{
    string Name { get; }
    bool Evaluate(AuslagerAuftrag auftrag, IReadOnlyDictionary<string, string> parameters);
}
