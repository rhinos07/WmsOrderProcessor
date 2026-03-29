using OrderProcessor.Core.Domain;
using OrderProcessor.Core.Guards;

namespace OrderProcessor.Guards;

/// Guard: Der Auftrag hat ein gesetztes Sperremerkmal.
/// Wird für den Übergang in den Status "Gesperrt" verwendet.
public class SperreMerkmalGesetztGuard : ITransitionGuard
{
    public string Name => "SperreMerkmalGesetzt";

    public bool Evaluate(AuslagerAuftrag auftrag, IReadOnlyDictionary<string, string> parameters) =>
        auftrag.SperreMerkmal;
}
