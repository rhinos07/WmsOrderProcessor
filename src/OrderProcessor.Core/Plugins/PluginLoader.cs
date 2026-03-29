using System.Reflection;
using OrderProcessor.Core.Guards;

namespace OrderProcessor.Core.Plugins;

public class PluginLoader
{
    /// Lädt alle ITransitionGuard-Implementierungen aus .dll-Dateien im angegebenen Verzeichnis.
    public IEnumerable<ITransitionGuard> LoadFrom(string directory)
    {
        if (!Directory.Exists(directory))
            yield break;

        foreach (var dll in Directory.GetFiles(directory, "*.dll"))
        {
            Assembly assembly;
            try
            {
                assembly = Assembly.LoadFrom(dll);
            }
            catch (BadImageFormatException)
            {
                continue; // Keine .NET Assembly
            }

            foreach (var type in assembly.GetExportedTypes()
                .Where(t => typeof(ITransitionGuard).IsAssignableFrom(t)
                            && !t.IsAbstract
                            && !t.IsInterface))
            {
                var guard = (ITransitionGuard?)Activator.CreateInstance(type);
                if (guard is not null)
                    yield return guard;
            }
        }
    }
}
