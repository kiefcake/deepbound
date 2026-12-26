using System.Collections.Generic;
using Deepbound.Art;

namespace Deepbound.Networking
{
    public partial class SmokeTest
    {
        private void CheckReducedModels()
        {
            var counts = new List<string>();
            var faults = new List<string>();
            foreach (var entry in ModelBudgets.All)
            {
                var model = ModelLod.Load(entry.Key);
                if (model == null)
                {
                    faults.Add(entry.Key + " not loaded");
                    continue;
                }
                foreach (var p in model.Parts)
                    if (p.Mesh == null || !p.Mesh.isReadable || ModelKit.Baked(p.Material) == null) faults.Add(entry.Key + " has a part with no readable mesh or no material " + p.Material);
                int tris = model.Triangles;
                counts.Add(entry.Key + " " + tris);
                // Each part's share is rounded, so a model may pass its budget by a few triangles per part.
                if (tris > entry.Value + model.Parts.Length * 8 || tris < entry.Value / 2) faults.Add(entry.Key + " " + tris + " for a budget of " + entry.Value);
            }
            Log("reduced models", string.Join(", ", counts) + (faults.Count == 0 ? "" : "; " + string.Join("; ", faults)), faults.Count == 0);
        }
    }
}
