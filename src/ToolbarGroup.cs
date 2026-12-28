using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Bindito.Core;
using Timberborn.BlueprintSystem;

// Shared by our building mods: copy this file unchanged and embed ToolbarGroup.txt (made by toolbar_group.py) with
//   <EmbeddedResource Include="ToolbarGroup.txt" LogicalName="ToolbarGroup.txt" />
namespace OwnToolbarGroup
{
    /// <summary>Gives the mod's buildings a toolbar group of their own. With Better Toolbar installed they stay in the
    /// game's groups, as their blueprints say, because its filters already set them apart there.</summary>
    internal sealed class ToolbarGroupModifier : IBlueprintModifierProvider
    {
        private const string Extension = ".blueprint";

        private readonly Dictionary<string, string> _modifiers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public ToolbarGroupModifier()
        {
            if (!HasBetterToolbar()) ReadBuildings();
        }

        public string ModifierName => typeof(ToolbarGroupModifier).Assembly.GetName().Name + " toolbar group";

        public IEnumerable<string> GetModifiers(string blueprintPath)
        {
            if (blueprintPath != null && _modifiers.TryGetValue(BuildingName(blueprintPath), out var modifier))
                yield return modifier;
        }

        // "[Group id]" starts a group; the building names after it are in toolbar order.
        private void ReadBuildings()
        {
            using var stream = typeof(ToolbarGroupModifier).Assembly.GetManifestResourceStream("ToolbarGroup.txt")
                ?? throw new InvalidOperationException("ToolbarGroup.txt is not embedded in " + typeof(ToolbarGroupModifier).Assembly.GetName().Name);
            using var reader = new StreamReader(stream);
            string group = null;
            var order = 0;
            while (reader.ReadLine() is { } line)
            {
                line = line.Trim();
                if (line.Length == 0) continue;
                if (line[0] == '[')
                {
                    group = line.Trim('[', ']');
                    continue;
                }

                order += 10;
                _modifiers[line] = $"{{\"PlaceableBlockObjectSpec\":{{\"ToolGroupId\":\"{group}\",\"ToolOrder\":{order}}}}}";
            }
        }

        // The game passes lower-case paths such as buildings/storage/supplytank/supplytank.folktails.blueprint.
        private static string BuildingName(string path)
        {
            var name = path.Substring(path.LastIndexOfAny(new[] { '/', '\\' }) + 1);
            var end = name.IndexOf(Extension, StringComparison.OrdinalIgnoreCase);
            return end < 0 ? name : name.Substring(0, end);
        }

        // By the type that reads the filters, so an old version without them doesn't count.
        private static bool HasBetterToolbar()
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name == "TimberbornBetterToolbar")
                    return assembly.GetType("TimberbornBetterToolbar.ToolbarSubgroupSpec") != null;
            }

            return false;
        }
    }

    [Context("Game")]
    internal sealed class ToolbarGroupConfigurator : Configurator
    {
        protected override void Configure() =>
            MultiBind<IBlueprintModifierProvider>().To<ToolbarGroupModifier>().AsSingleton();
    }
}
