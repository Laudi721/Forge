using Forge.Application.Common;
using Forge.Common.Dtos;
using Forge.Database;
using Forge.Database.Models;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Forge.Application.Features.Auth.Commands
{
    /// <summary>
    /// Wydaje świeży JWT z aktualnymi claimami z DB (nie ruszając sesji). Wywoływane przez
    /// frontend po realtime'owej zmianie ról/uprawnień — dzięki temu kolejne żądania trafiają
    /// z aktualnym zestawem policy bez wymuszania relogu.
    /// </summary>
    public sealed record RefreshTokenCommand(int UserId, string SessionId) : IRequest<OperationResult<RefreshTokenResponse>>;

    public sealed class RefreshTokenCommandHandler : IRequestHandler<RefreshTokenCommand, OperationResult<RefreshTokenResponse>>
    {
        private readonly ForgeDbContext _context;
        private readonly ITokenService _tokenService;

        public RefreshTokenCommandHandler(ForgeDbContext context, ITokenService tokenService)
        {
            _context = context;
            _tokenService = tokenService;
        }

        public async Task<OperationResult<RefreshTokenResponse>> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
        {
            var user = await _context.Set<User>()
                .Include(u => u.Roles).ThenInclude(r => r.Claims)
                .FirstOrDefaultAsync(u => u.Id == request.UserId && !u.IsArchive, cancellationToken);

            if (user is null)
                return OperationResult<RefreshTokenResponse>.Unauthorized("Użytkownik nie istnieje lub został zarchiwizowany.");

            var claims = user.Roles
                .Where(r => !r.IsArchive)
                .SelectMany(r => r.Claims)
                .Select(c => c.Key)
                .Distinct()
                .ToList();

            // Reusing istniejący sessionId — żądający token niesie ten sam sid, więc walidacja
            // w OnTokenValidated nie wykryje "przejęcia" sesji.
            var token = _tokenService.CreateToken(user, request.SessionId, claims);

            return OperationResult<RefreshTokenResponse>.Ok(new RefreshTokenResponse
            {
                Token = token.Token,
                ExpiresAtUtc = token.ExpiresAtUtc,
                Claims = claims
            });
        }
    }
}
