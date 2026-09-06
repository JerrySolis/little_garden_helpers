using System.Collections.Generic;

namespace LGH.Core
{
    /// <summary>
    /// Looks up a crop's growth rules by id.
    ///
    /// This exists so a plot is always simulated with its OWN crop's rules. A
    /// garden holding a tomato and an eggplant cannot be advanced with a single
    /// definition - the eggplant would grow on the tomato's timings - and the
    /// only way to avoid that is to look the definition up per plant.
    /// </summary>
    public interface IPlantCatalogue
    {
        /// <summary>The crop with this id, or null if it is not known.</summary>
        PlantDefinition Get(string id);
    }

    /// <summary>A plain in-memory catalogue. Used by the tests.</summary>
    public class DictionaryPlantCatalogue : IPlantCatalogue
    {
        private readonly Dictionary<string, PlantDefinition> _byId = new Dictionary<string, PlantDefinition>();

        public DictionaryPlantCatalogue(params PlantDefinition[] definitions)
        {
            foreach (PlantDefinition definition in definitions)
            {
                if (definition != null) _byId[definition.Id] = definition;
            }
        }

        public PlantDefinition Get(string id) =>
            id != null && _byId.TryGetValue(id, out PlantDefinition definition) ? definition : null;
    }
}
