using System;
using System.Collections.Generic;

namespace MarsColony.Building
{
    /// <summary>Przycisk w panelu budynku dodany przez inny system (np. „Zbuduj drona”, „Wyślij wyprawę”).</summary>
    public struct BuildingPanelAction
    {
        public string Label;
        public bool Enabled;
        public Action Run;

        public BuildingPanelAction(string label, bool enabled, Action run)
        {
            Label = label;
            Enabled = enabled;
            Run = run;
        }
    }

    /// <summary>Sekcja panelu budynku: tytuł, opis i przyciski.</summary>
    public class BuildingPanelInfo
    {
        public string Title = "";
        public string Text = "";
        public readonly List<BuildingPanelAction> Actions = new List<BuildingPanelAction>();

        public BuildingPanelInfo Add(string label, bool enabled, Action run)
        {
            Actions.Add(new BuildingPanelAction(label, enabled, run));
            return this;
        }
    }

    /// <summary>
    /// System, który dokłada własną sekcję do panelu budynku (stacja dronów, laboratorium, wiertnia, eksport, hotel…).
    /// Zwraca null, gdy dany budynek go nie dotyczy.
    /// </summary>
    public interface IBuildingPanelExtension
    {
        BuildingPanelInfo Describe(ModuleRuntime module);
    }

    /// <summary>Rejestr rozszerzeń panelu budynku (HudBuildingPanel pokazuje sekcje wszystkich).</summary>
    public static class BuildingPanelExtensions
    {
        private static readonly List<IBuildingPanelExtension> Registered = new List<IBuildingPanelExtension>();

        public static IReadOnlyList<IBuildingPanelExtension> All => Registered;

        public static void Register(IBuildingPanelExtension extension)
        {
            if (extension != null && !Registered.Contains(extension)) Registered.Add(extension);
        }

        public static void Unregister(IBuildingPanelExtension extension) => Registered.Remove(extension);
    }
}
