using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Forge.Database.Models
{
    [Table("Claims")]
    public class Claim
    {
        public int Id { get; set; }

        /// <summary>
        /// Stabilny identyfikator uprawnienia (np. "Roles.Create"). Źródłem prawdy jest
        /// <see cref="Forge.Common.Security.ClaimKeys"/>; seed dograwa brakujące rekordy
        /// przy starcie aplikacji.
        /// </summary>
        [Required]
        [MaxLength(100)]
        public string Key { get; set; } = string.Empty;

        public List<Role> Roles { get; set; } = new List<Role>();
    }
}
