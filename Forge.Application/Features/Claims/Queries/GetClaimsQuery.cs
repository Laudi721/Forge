using Forge.Common.Dtos;
using Forge.Common.Security;
using MediatR;

namespace Forge.Application.Features.Claims.Queries
{
    public sealed record GetClaimsQuery() : IRequest<IReadOnlyList<ClaimsByAreaDto>>;

    public sealed class GetClaimsQueryHandler : IRequestHandler<GetClaimsQuery, IReadOnlyList<ClaimsByAreaDto>>
    {
        public Task<IReadOnlyList<ClaimsByAreaDto>> Handle(GetClaimsQuery request, CancellationToken cancellationToken)
        {
            // Źródło prawdy — statyczna definicja w ClaimKeys, nie tabela. Endpoint zwraca
            // listę pogrupowaną po obszarze w kolejności zdefiniowanej w ClaimKeys.All.
            var grouped = ClaimKeys.All
                .GroupBy(c => new { c.AreaKey, c.Area })
                .Select(g => new ClaimsByAreaDto
                {
                    AreaKey = g.Key.AreaKey,
                    Area = g.Key.Area,
                    Items = g.Select(c => new ClaimDefinitionDto
                    {
                        Key = c.Key,
                        AreaKey = c.AreaKey,
                        Area = c.Area,
                        Action = c.Action
                    }).ToList()
                })
                .ToList();

            return Task.FromResult<IReadOnlyList<ClaimsByAreaDto>>(grouped);
        }
    }
}
