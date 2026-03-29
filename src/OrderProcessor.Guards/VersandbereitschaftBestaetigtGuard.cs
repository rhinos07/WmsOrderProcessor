using OrderProcessor.Core.Domain;
using OrderProcessor.Core.Guards;

namespace OrderProcessor.Guards;

/// Guard: Die Versandbereitschaft wurde manuell bestätigt.
public class VersandbereitschaftBestaetigtGuard : ITransitionGuard
{
    public string Name => "VersandbereitschaftBestaetigt";

    public bool Evaluate(AuslagerAuftrag auftrag, IReadOnlyDictionary<string, string> parameters) =>
        auftrag.VersandbereitschaftBestaetigt;
}
