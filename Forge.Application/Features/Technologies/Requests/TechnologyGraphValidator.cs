using System.Collections.Generic;
using System.Linq;

namespace Forge.Application.Features.Technologies.Requests
{
    /// <summary>
    /// Walidacje na poziomie grafu — sprawdzają spójność `ClientId`/`PreviousClientIds`
    /// pomiędzy operacjami w jednym payloadzie. Używane przez walidatory Create/Update.
    /// </summary>
    internal static class TechnologyGraphValidator
    {
        internal static (bool ok, string? error) ValidateGraph(IReadOnlyList<OperationTechnologyRequest> ops)
        {
            if (ops == null || ops.Count == 0)
                return (true, null);

            // 1. ClientId-y muszą być niepuste i unikalne, bo na nich budujemy graf.
            //    Pomijamy walidację gdy ŻADNA operacja nie ma clientId (kompatybilność wsteczna —
            //    payload bez grafu jest poprawny, po prostu nie wniesie krawędzi).
            var withClientId = ops.Where(o => !string.IsNullOrWhiteSpace(o.ClientId)).ToList();

            if (withClientId.Count == 0 && ops.All(o => o.PreviousClientIds.Count == 0))
                return (true, null);

            if (withClientId.Count != ops.Count)
                return (false, "Każda operacja musi mieć ClientId.");

            var clientIds = withClientId.Select(o => o.ClientId!).ToList();

            if (clientIds.Distinct().Count() != clientIds.Count)
                return (false, "ClientId operacji muszą być unikalne.");

            var clientIdSet = new HashSet<string>(clientIds);

            foreach (var op in ops)
            {
                // 2. Self-loop — operacja nie może być sama swoim poprzednikiem.
                if (op.PreviousClientIds.Contains(op.ClientId!))
                    return (false, $"Operacja '{op.Name}' nie może być swoim własnym poprzednikiem.");

                // 3. Każdy PreviousClientId musi istnieć w payloadzie.
                foreach (var prev in op.PreviousClientIds)
                {
                    if (!clientIdSet.Contains(prev))
                        return (false, $"Operacja '{op.Name}' wskazuje nieistniejącego poprzednika '{prev}'.");
                }

                // 4. Duplikaty w liście poprzedników — bezsens grafu.
                if (op.PreviousClientIds.Distinct().Count() != op.PreviousClientIds.Count)
                    return (false, $"Lista poprzedników operacji '{op.Name}' zawiera duplikaty.");
            }

            // 5. Brak cykli — sprawdzane standardową topological sort (Kahn).
            //    Jeśli zostaną wierzchołki o niezerowym in-degree, jest cykl.
            var indegree = ops.ToDictionary(o => o.ClientId!, _ => 0);

            foreach (var op in ops)
                foreach (var prev in op.PreviousClientIds)
                    indegree[op.ClientId!]++;

            var queue = new Queue<string>(indegree.Where(kv => kv.Value == 0).Select(kv => kv.Key));
            var successors = new Dictionary<string, List<string>>();

            foreach (var op in ops)
            {
                foreach (var prev in op.PreviousClientIds)
                {
                    if (!successors.TryGetValue(prev, out var list))
                    {
                        list = new List<string>();
                        successors[prev] = list;
                    }
                    list.Add(op.ClientId!);
                }
            }

            var processed = 0;

            while (queue.Count > 0)
            {
                var n = queue.Dequeue();
                processed++;
                if (!successors.TryGetValue(n, out var next)) continue;
                foreach (var s in next)
                {
                    if (--indegree[s] == 0) queue.Enqueue(s);
                }
            }

            return processed == ops.Count
                ? (true, null)
                : (false, "Graf operacji zawiera cykl.");
        }
    }
}
