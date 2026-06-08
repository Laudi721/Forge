using System.Collections.Generic;

namespace Forge.Common.Security
{
    /// <summary>
    /// Źródło prawdy dla uprawnień (claims). Wszystkie dostępne klucze są zdefiniowane tutaj
    /// i seedowane do bazy przy starcie aplikacji. Klucze są używane na frontendzie do warunkowego
    /// pokazywania zakładek/akcji oraz przez backend do autoryzacji.
    /// </summary>
    public static class ClaimKeys
    {
        // Role
        public const string RolesRead = "Roles.Read";
        public const string RolesCreate = "Roles.Create";
        public const string RolesUpdate = "Roles.Update";
        public const string RolesDelete = "Roles.Delete";
        public const string RolesArchive = "Roles.Archive";

        // Użytkownicy
        public const string UsersRead = "Users.Read";
        public const string UsersCreate = "Users.Create";
        public const string UsersUpdate = "Users.Update";
        public const string UsersDelete = "Users.Delete";
        public const string UsersArchive = "Users.Archive";

        // Stanowiska robocze
        public const string WorkStationsRead = "WorkStations.Read";
        public const string WorkStationsCreate = "WorkStations.Create";
        public const string WorkStationsUpdate = "WorkStations.Update";
        public const string WorkStationsDelete = "WorkStations.Delete";
        public const string WorkStationsArchive = "WorkStations.Archive";

        // Typy operacji
        public const string OperationTypesRead = "OperationTypes.Read";
        public const string OperationTypesCreate = "OperationTypes.Create";
        public const string OperationTypesUpdate = "OperationTypes.Update";
        public const string OperationTypesDelete = "OperationTypes.Delete";

        // Produkty
        public const string ProductsRead = "Products.Read";
        public const string ProductsCreate = "Products.Create";
        public const string ProductsUpdate = "Products.Update";
        public const string ProductsDelete = "Products.Delete";

        // Jednostki
        public const string UnitsRead = "Units.Read";
        public const string UnitsCreate = "Units.Create";
        public const string UnitsUpdate = "Units.Update";
        public const string UnitsDelete = "Units.Delete";

        // Kontrahenci
        public const string ContractorsRead = "Contractors.Read";
        public const string ContractorsCreate = "Contractors.Create";
        public const string ContractorsUpdate = "Contractors.Update";
        public const string ContractorsDelete = "Contractors.Delete";

        // Zlecenia produkcyjne
        public const string ProductionOrderRead = "ProductionOrder.Read";
        public const string ProductionOrderCreate = "ProductionOrder.Create";
        public const string ProductionOrderUpdate = "ProductionOrder.Update";
        public const string ProductionOrderDelete = "ProductionOrder.Delete";

        // Technologie
        public const string TechnologiesRead = "Technologies.Read";
        public const string TechnologiesCreate = "Technologies.Create";
        public const string TechnologiesUpdate = "Technologies.Update";
        public const string TechnologiesDelete = "Technologies.Delete";

        public static readonly IReadOnlyList<ClaimDefinition> All = new List<ClaimDefinition>
        {
            new(RolesRead,            "Roles",          "Role",        "Odczyt"),
            new(RolesCreate,          "Roles",          "Role",        "Dodawanie"),
            new(RolesUpdate,          "Roles",          "Role",        "Edycja"),
            new(RolesDelete,          "Roles",          "Role",        "Usuwanie"),
            new(RolesArchive,         "Roles",          "Role",        "Archiwizacja"),

            new(UsersRead,            "Users",          "Użytkownicy", "Odczyt"),
            new(UsersCreate,          "Users",          "Użytkownicy", "Dodawanie"),
            new(UsersUpdate,          "Users",          "Użytkownicy", "Edycja"),
            new(UsersDelete,          "Users",          "Użytkownicy", "Usuwanie"),
            new(UsersArchive,         "Users",          "Użytkownicy", "Archiwizacja"),

            new(WorkStationsRead,     "WorkStations",   "Stanowiska",  "Odczyt"),
            new(WorkStationsCreate,   "WorkStations",   "Stanowiska",  "Dodawanie"),
            new(WorkStationsUpdate,   "WorkStations",   "Stanowiska",  "Edycja"),
            new(WorkStationsDelete,   "WorkStations",   "Stanowiska",  "Usuwanie"),
            new(WorkStationsArchive,  "WorkStations",   "Stanowiska",  "Archiwizacja"),

            new(OperationTypesRead,   "OperationTypes", "Typy operacji", "Odczyt"),
            new(OperationTypesCreate, "OperationTypes", "Typy operacji", "Dodawanie"),
            new(OperationTypesUpdate, "OperationTypes", "Typy operacji", "Edycja"),
            new(OperationTypesDelete, "OperationTypes", "Typy operacji", "Usuwanie"),

            new(ProductsRead,         "Products",       "Produkty",      "Odczyt"),
            new(ProductsCreate,       "Products",       "Produkty",      "Dodawanie"),
            new(ProductsUpdate,       "Products",       "Produkty",      "Edycja"),
            new(ProductsDelete,       "Products",       "Produkty",      "Usuwanie"),

            new(UnitsRead,            "Units",          "Jednostki",     "Odczyt"),
            new(UnitsCreate,          "Units",          "Jednostki",     "Dodawanie"),
            new(UnitsUpdate,          "Units",          "Jednostki",     "Edycja"),
            new(UnitsDelete,          "Units",          "Jednostki",     "Usuwanie"),

            new(ContractorsRead,      "Contractors",    "Kontrahenci",   "Odczyt"),
            new(ContractorsCreate,    "Contractors",    "Kontrahenci",   "Dodawanie"),
            new(ContractorsUpdate,    "Contractors",    "Kontrahenci",   "Edycja"),
            new(ContractorsDelete,    "Contractors",    "Kontrahenci",   "Usuwanie"),

            new(ProductionOrderRead,    "ProductionOrder",   "Zlecenia produkcyjne",   "Odczyt"),
            new(ProductionOrderCreate,  "ProductionOrder",   "Zlecenia produkcyjne",   "Dodawanie"),
            new(ProductionOrderUpdate,  "ProductionOrder",   "Zlecenia produkcyjne",   "Edycja"),
            new(ProductionOrderDelete,  "ProductionOrder",   "Zlecenia produkcyjne",   "Usuwanie"),

            new(TechnologiesRead,     "Technologies",   "Technologie",   "Odczyt"),
            new(TechnologiesCreate,   "Technologies",   "Technologie",   "Dodawanie"),
            new(TechnologiesUpdate,   "Technologies",   "Technologie",   "Edycja"),
            new(TechnologiesDelete,   "Technologies",   "Technologie",   "Usuwanie"),
        };

        public static readonly IReadOnlySet<string> AllKeys = new HashSet<string>(
            All.Select(c => c.Key), System.StringComparer.Ordinal);
    }

    public sealed record ClaimDefinition(string Key, string AreaKey, string Area, string Action);
}
