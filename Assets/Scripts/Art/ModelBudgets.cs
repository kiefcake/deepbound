using System.Collections.Generic;

namespace Deepbound.Art
{
    // Triangles per model. The baker reduces to these numbers and the game refuses a bake made with others.
    public static class ModelBudgets
    {
        public static readonly IReadOnlyDictionary<string, int> All = new Dictionary<string, int>
        {
            { "gothic_statue", 12000 },
            { "rock_moss_set_01", 2400 },
            { "round_wooden_table_01", 3000 },
            { "wooden_stool_01", 2500 },
            { "wooden_stool_02", 2500 },
            { "brass_goblets", 3000 },
        };
    }
}
