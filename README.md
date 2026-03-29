# OrderProcessor

A .NET implementation of a configurable state machine for managing warehouse order fulfillment workflows. The project demonstrates how a complex order lifecycle — from initial creation to final delivery confirmation — can be elegantly modeled using a data-driven approach, guard conditions, and a plugin system.

---

## Domain

The system models **picking orders** (Auslageraufträge) in a warehouse. An order passes through the following states:

```
New → InProgress → Picked → Shipped → Completed
                 ↘ Locked (hold/freeze)
                 ↘ Error
```

Transitions are controlled by configurable **guard conditions**. When multiple transitions are possible, **priority** (lower value = higher priority) determines which transition is executed — for example, a lock can override normal processing.

---

## Features

- **JSON-configured state machine** — states, transitions, and guards are fully defined in `statemachine.json` without any code changes
- **Plugin architecture** — guards are loaded as a separate assembly; new guards can be added without recompiling the core or app
- **Priority-based transitions** — multiple possible transitions are evaluated in priority order
- **Parameterized guards** — guards can receive runtime parameters from the JSON configuration (e.g. minimum quantity)
- **Audit trail** — every state change is recorded with a timestamp and optional comment
- **Introspection API** — preview the next state (`PeekNextState`), query blocking guards (`GetBlockingGuards`)

---

## Technology Stack

| Component | Technology |
|---|---|
| Language | C# |
| Platform | .NET 10.0 |
| Dependency Injection | Microsoft.Extensions.DependencyInjection |
| Build | dotnet CLI / Solution (.slnx) |

**No external state machine libraries** are used — the engine is a lean, custom implementation.

---

## Project Structure

```
orderprocessor/
├── OrderProcessor.slnx
└── src/
    ├── OrderProcessor.App/               # Executable demo application
    │   ├── Program.cs                    # 3 demo scenarios
    │   └── statemachine.json             # Full FSM configuration
    │
    ├── OrderProcessor.Core/              # Core library
    │   ├── Config/                       # Configuration classes (State, Transition, Guard)
    │   ├── Domain/                       # Domain model (Order, Position, History)
    │   ├── Machine/                      # State machine engine
    │   ├── Guards/                       # Guard interface and registry
    │   └── Plugins/                      # Dynamic plugin loader
    │
    └── OrderProcessor.Guards/            # Guard implementations (plugin DLL)
        ├── AuftragVollstaendigGuard
        ├── AllePositionenKommissioniertGuard
        ├── MindestmengeErreichtGuard
        ├── SperreMerkmalGesetztGuard
        ├── VersandbereitschaftBestaetigtGuard
        └── EmpfangsbestaetigungGuard
```

---

## States and Transitions

The full configuration is located in [`src/OrderProcessor.App/statemachine.json`](src/OrderProcessor.App/statemachine.json).

| From | To | Priority | Guards | Parameters |
|---|---|---:|---|---|
| Neu | InBearbeitung | 1 | AuftragVollstaendig | – |
| InBearbeitung | Gesperrt | 1 | SperreMerkmalGesetzt | – |
| InBearbeitung | Kommissioniert | 2 | AllePositionenKommissioniert, MindestmengeErreicht | minMenge=2 |
| Kommissioniert | Versendet | 1 | VersandbereitschaftBestaetigt | – |
| Versendet | Abgeschlossen | 1 | Empfangsbestaetigung | – |

> Transitions with a lower priority number are evaluated first. This means a lock (priority 1) takes precedence over normal processing (priority 2).

---

## Guards

| Guard | Condition |
|---|---|
| `AuftragVollstaendig` | At least one line item present **and** destination storage location set |
| `AllePositionenKommissioniert` | All line items marked as picked |
| `MindestmengeErreicht` | Total quantity of all items ≥ `minMenge` (configurable) |
| `SperreMerkmalGesetzt` | `SperreMerkmal == true` |
| `VersandbereitschaftBestaetigt` | `VersandbereitschaftBestaetigt == true` |
| `Empfangsbestaetigung` | `EmpfangsbestaetigungVorhanden == true` |

---

## Domain Model

### `AuslagerAuftrag`

```csharp
// Key properties
Guid Id
string AuftragNummer           // e.g. "AUF-2024-001"
string CurrentState            // Current FSM state
string? ZielLagerplatz         // Destination storage location
bool SperreMerkmal             // Lock/hold flag
bool VersandbereitschaftBestaetigt
bool EmpfangsbestaetigungVorhanden
List<AuftragPosition> Positionen
List<StatusHistoryEntry> History

// Key methods
bool TryAdvance(string? comment = null)   // Attempt a state transition
string? PeekNextState()                   // Preview the next state
IEnumerable<string> GetBlockingGuards()   // Query blocking guards
bool IsCompleted                          // Is the order in a final state?
```

### `AuftragPosition`

```csharp
string ArtikelNummer   // Article/SKU number
int Menge              // Quantity
bool IsKommissioniert  // Picking status
void Kommissionieren() // Mark as picked
```

---

## Guard Interface

Custom guards implement `ITransitionGuard`:

```csharp
public interface ITransitionGuard
{
    string Name { get; }
    bool Evaluate(AuslagerAuftrag auftrag, IReadOnlyDictionary<string, string> parameters);
}
```

Example guard:

```csharp
public class MyConditionGuard : ITransitionGuard
{
    public string Name => "MyCondition";

    public bool Evaluate(AuslagerAuftrag auftrag, IReadOnlyDictionary<string, string> parameters)
    {
        // Custom logic
        return auftrag.SomeProperty == true;
    }
}
```

The guard assembly is loaded dynamically via `PluginLoader` — no changes to the core are required.

---

## Quick Start

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### Build

```bash
dotnet build
```

### Run the Demo

```bash
dotnet run --project src/OrderProcessor.App
```

The demo covers three scenarios:
1. **Normal flow** — complete lifecycle of an order from creation to completion
2. **Order with lock** — priority logic prevents normal processing
3. **Plugin loader** — dynamic discovery of all guard implementations

---

## Customizing the Configuration

`statemachine.json` controls everything:

```json
{
  "states": [
    { "name": "Neu", "isInitial": true },
    { "name": "Abgeschlossen", "isFinal": true }
  ],
  "transitions": [
    {
      "from": "Neu",
      "to": "InBearbeitung",
      "priority": 1,
      "guards": [
        { "name": "AuftragVollstaendig", "parameters": {} }
      ]
    }
  ]
}
```

New states and transitions can be added without any code changes. Guards with parameters:

```json
{ "name": "MindestmengeErreicht", "parameters": { "minMenge": "5" } }
```

---

## Architectural Decisions

| Decision | Rationale |
|---|---|
| JSON configuration | State logic can be changed without recompilation |
| Plugin system | Guards are extensible without modifying the core |
| Priority-based transitions | Elegant implementation of lock/hold logic |
| No external FSM framework | Lean, fully controlled implementation |
| Guard parameters in JSON | Guards are reusable with different thresholds |
| History tracking | Full audit trail of all state changes |

---

## License

This project is provided as a demonstration and learning example.
