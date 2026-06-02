using System.Data;
using Forge.Common.Interfaces;
using Forge.Common.Security;
using Forge.Database.Models;
using Microsoft.EntityFrameworkCore;

namespace Forge.Database
{
    public class DatabaseSeedData
    {
        private readonly IPasswordService _passwordService;

        public DatabaseSeedData(IPasswordService passwordService)
        {
            _passwordService = passwordService;
        }

        public void Seed(ForgeDbContext context)
        {
            SeedClaims(context);
            SeedAdminRole(context);
            SeedAdminUser(context);
        }

        // Dogrywa brakujące claims na podstawie ClaimKeys.All. Nie usuwa istniejących —
        // jeśli klucz zniknie z kodu, rekord zostaje sierotą, ale nikt go nie używa po stronie UI
        // (Front filtruje po liście z /api/claims).
        private void SeedClaims(ForgeDbContext context)
        {
            var existing = context.Set<Claim>().Select(c => c.Key).ToHashSet();
            var missing = ClaimKeys.All
                .Where(def => !existing.Contains(def.Key))
                .Select(def => new Claim { Key = def.Key })
                .ToList();

            if (missing.Count == 0)
                return;

            context.Set<Claim>().AddRange(missing);
            context.SaveChanges();
        }

        private void SeedAdminRole(ForgeDbContext context)
        {
            var allClaims = context.Set<Claim>().ToList();
            var adminRole = context.Set<Role>().Include(r => r.Claims).FirstOrDefault(r => r.Name == "Admin");

            if (adminRole == null)
            {
                adminRole = new Role { Name = "Admin", Claims = allClaims };
                context.Set<Role>().Add(adminRole);
                context.SaveChanges();
                return;
            }

            // Admin zawsze ma wszystkie uprawnienia — w przeciwnym razie po dograniu nowych claims
            // do kodu można by sam siebie wykluczyć z aplikacji.
            var assigned = adminRole.Claims.Select(c => c.Key).ToHashSet();
            var toAttach = allClaims.Where(c => !assigned.Contains(c.Key)).ToList();

            if (toAttach.Count == 0)
                return;

            adminRole.Claims.AddRange(toAttach);
            context.SaveChanges();
        }

        private void SeedAdminUser(ForgeDbContext context)
        {
            const string adminLogin = "Admin";
            const string adminPassword = "powerAdmin";

            var adminExists = context.Set<User>().Any(u => u.Login == adminLogin);

            if (adminExists)
                return;

            var adminRole = context.Set<Role>().First(r => r.Name == "Admin");

            var admin = new User
            {
                Login = adminLogin,
                PasswordHash = _passwordService.Hash(adminPassword),
                Name = "Admin User",
                Roles = new List<Role> { adminRole }
            };

            context.Set<User>().Add(admin);
            context.SaveChanges();
        }

    }
}
