using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using OrderProcessor.Core.Config;
using OrderProcessor.Core.Domain;
using OrderProcessor.Core.Guards;
using OrderProcessor.Core.Machine;
using OrderProcessor.Core.Plugins;

// ─── Setup ───────────────────────────────────────────────────────────────────

Console.WriteLine("=== OrderProcessor Demo ===\n");

// Guards per DI registrieren (simuliert Plugin-Loading aus separater Assembly)
var services = new ServiceCollection();

// Alle ITransitionGuard-Implementierungen aus OrderProcessor.Guards laden
var guardAssembly = Assembly.Load("OrderProcessor.Guards");
foreach (var type in guardAssembly.GetExportedTypes()
    .Where(t => typeof(ITransitionGuard).IsAssignableFrom(t) && !t.IsAbstract))
{
    services.AddSingleton(typeof(ITransitionGuard), type);
}

var provider = services.BuildServiceProvider();

// Registry befüllen
Console.WriteLine("Guards werden registriert:");
var registry = new GuardRegistry();
foreach (var guard in provider.GetServices<ITransitionGuard>())
    registry.Register(guard);

// Konfiguration laden
var configJson = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "statemachine.json"));
var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
var config = JsonSerializer.Deserialize<StateMachineConfig>(configJson, options)!;

var machine = new OrderStateMachine(config, registry);
Console.WriteLine($"\nKonfigurierte Status: {string.Join(" → ", config.States.Select(s => s.Id))}\n");

// ─── Szenario 1: Normaler Durchlauf ──────────────────────────────────────────

PrintHeader("Szenario 1: Normaler Durchlauf");

var auftrag1 = new AuslagerAuftrag("AUF-2024-001", machine);
PrintStatus(auftrag1);

// Versuche Advance ohne Daten → soll scheitern
Console.WriteLine("\n> TryAdvance() ohne Daten:");
TryAdvanceAndPrint(auftrag1);

// Daten füllen
auftrag1.ZielLagerplatz = "Rampe-A3";
auftrag1.AddPosition("Artikel-42", 3);
auftrag1.AddPosition("Artikel-07", 1);
Console.WriteLine($"\n> Ziellagerplatz gesetzt: {auftrag1.ZielLagerplatz}");
Console.WriteLine($"> Positionen: {string.Join(", ", auftrag1.Positionen)}");

// Neu → InBearbeitung
Console.WriteLine("\n> TryAdvance() mit vollständigem Auftrag:");
TryAdvanceAndPrint(auftrag1);

// Noch nicht alle kommissioniert → soll scheitern
Console.WriteLine("\n> TryAdvance() bevor alle Positionen kommissioniert:");
TryAdvanceAndPrint(auftrag1);
PrintBlockingGuards(auftrag1);

// Positionen kommissionieren
auftrag1.Positionen[0].Kommissionieren();
Console.WriteLine("\n> Position 1 kommissioniert.");
TryAdvanceAndPrint(auftrag1);
PrintBlockingGuards(auftrag1);

auftrag1.Positionen[1].Kommissionieren();
Console.WriteLine("\n> Position 2 kommissioniert.");

// InBearbeitung → Kommissioniert
TryAdvanceAndPrint(auftrag1);

// Versandbereitschaft bestätigen
auftrag1.VersandbereitschaftBestaetigt = true;
Console.WriteLine("\n> Versandbereitschaft bestätigt.");
TryAdvanceAndPrint(auftrag1);

// Empfangsbestätigung
auftrag1.EmpfangsbestaetigungVorhanden = true;
Console.WriteLine("\n> Empfangsbestätigung vorhanden.");
TryAdvanceAndPrint(auftrag1);

Console.WriteLine($"\n> Auftrag abgeschlossen: {auftrag1.IsCompleted}");
PrintHistory(auftrag1);

// ─── Szenario 2: Auftrag wird gesperrt ───────────────────────────────────────

PrintHeader("Szenario 2: Auftrag mit Sperre");

var auftrag2 = new AuslagerAuftrag("AUF-2024-002", machine);
auftrag2.ZielLagerplatz = "Rampe-B1";
auftrag2.AddPosition("Artikel-99", 5);

TryAdvanceAndPrint(auftrag2); // → InBearbeitung

// Sperre setzen — hat höhere Priorität als Kommissionierung
auftrag2.SperreMerkmal = true;
Console.WriteLine("\n> Sperremerkmal gesetzt.");

// Vorschau ohne tatsächlichen Wechsel
Console.WriteLine($"> Nächster Status wäre: {auftrag2.PeekNextState() ?? "(keiner)"}");
TryAdvanceAndPrint(auftrag2); // → Gesperrt

PrintHistory(auftrag2);

// ─── Szenario 3: Externer Plugin-Loader ──────────────────────────────────────

PrintHeader("Szenario 3: PluginLoader (Verzeichnis-Scan)");

var loader = new PluginLoader();
var pluginDir = Path.Combine(AppContext.BaseDirectory);
var loaded = loader.LoadFrom(pluginDir).ToList();
Console.WriteLine($"> {loaded.Count} Guards aus '{pluginDir}' geladen:");
foreach (var g in loaded)
    Console.WriteLine($"  - {g.Name} ({g.GetType().Assembly.GetName().Name})");

// ─── Hilfsfunktionen ─────────────────────────────────────────────────────────

static void PrintHeader(string title)
{
    Console.WriteLine($"\n{'─', -60}");
    Console.WriteLine($"  {title}");
    Console.WriteLine($"{'─', -60}");
}

static void PrintStatus(AuslagerAuftrag a) =>
    Console.WriteLine($"[{a.AuftragNummer}] Status: {a.CurrentState}");

static void TryAdvanceAndPrint(AuslagerAuftrag a)
{
    var previous = a.CurrentState;
    var result = a.TryAdvance();
    if (result)
        Console.WriteLine($"  ✓ Übergang: {previous} → {a.CurrentState}");
    else
        Console.WriteLine($"  ✗ Kein Übergang möglich (bleibt bei: {a.CurrentState})");
}

static void PrintBlockingGuards(AuslagerAuftrag a)
{
    var blocking = a.GetBlockingGuards().ToList();
    if (blocking.Count > 0)
        Console.WriteLine($"  Blockierende Guards: {string.Join(", ", blocking)}");
}

static void PrintHistory(AuslagerAuftrag a)
{
    Console.WriteLine($"\n  Verlauf [{a.AuftragNummer}]:");
    foreach (var entry in a.History)
        Console.WriteLine($"    {entry.ChangedAt:HH:mm:ss}  {entry.State,-20} {entry.Comment}");
}
