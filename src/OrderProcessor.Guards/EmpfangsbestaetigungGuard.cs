using OrderProcessor.Core.Domain;
using OrderProcessor.Core.Guards;

namespace OrderProcessor.Guards;

/// Guard: Eine Empfangsbestätigung liegt vor.
public class EmpfangsbestaetigungGuard : ITransitionGuard
{
    public string Name => "Empfangsbestaetigung";

    public bool Evaluate(AuslagerAuftrag auftrag, IReadOnlyDictionary<string, string> parameters) =>
        auftrag.EmpfangsbestaetigungVorhanden;
}
