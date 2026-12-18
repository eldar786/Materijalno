using System;
using System.Configuration;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;

namespace Materijalno.Model.Services
{
    public static class DatabaseConfiguration
    {
        public static string MaterialConnectionString
        {
            get
            {
                var setting = ConfigurationManager.ConnectionStrings["MaterijalnoDb"];
                if (setting == null) throw new InvalidOperationException("Nedostaje konfiguracija MaterijalnoDb.");
                var builder = new SqlConnectionStringBuilder(setting.ConnectionString);
                if (!builder.InitialCatalog.StartsWith("materijalno_fox_", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Aplikacija zahtijeva novu Fox bazu. Postojeća baza nije otvorena.");
                return builder.ConnectionString;
            }
        }

        public static string OracleConnectionString
        {
            get
            {
                var setting = ConfigurationManager.ConnectionStrings["OracleFinansije"];
                if (setting == null) throw new InvalidOperationException("Nedostaje konfiguracija OracleFinansije.");
                return setting.ConnectionString;
            }
        }

        public static bool OracleExportEnabled =>
            string.Equals(ConfigurationManager.AppSettings["OracleExportEnabled"], "true", StringComparison.OrdinalIgnoreCase);

        public static string FinancialLinkedServer =>
            (ConfigurationManager.AppSettings["FinancialLinkedServer"] ?? "DB_FINANSIJE").Trim();

        public static string FinancialPartnersQuery
        {
            get
            {
                if (string.IsNullOrWhiteSpace(FinancialLinkedServer) || FinancialLinkedServer.Length > 128)
                    throw new InvalidOperationException("Veza sa šifarnikom komitenata nije ispravno podešena.");
                using (var builder = new SqlCommandBuilder())
                    return "SELECT STARA_SIFRA, IME FROM " + builder.QuoteIdentifier(FinancialLinkedServer) + "..[IBS].[GR_KOMITENTI]";
            }
        }

        public static string OracleExpectedPdb => ConfigurationManager.AppSettings["OracleExpectedPdb"] ?? "PRODPDB";
        public static string OracleExpectedSchema => ConfigurationManager.AppSettings["OracleExpectedSchema"] ?? "IBS";

        public static DateTime? OracleProductionActivatedUtc
        {
            get
            {
                string value = ConfigurationManager.AppSettings["OracleProductionActivatedUtc"];
                if (string.IsNullOrWhiteSpace(value)) return null;
                DateTime parsed;
                if (!DateTime.TryParse(value, CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out parsed))
                    throw new InvalidOperationException("Datum prelaska na produkciju nije ispravno podešen.");
                return parsed;
            }
        }

        public static bool OracleExportAllowedForStatus(string status) =>
            (ConfigurationManager.AppSettings["OracleExportStatuses"] ?? "I,M,V")
                .Split(',').Any(value => string.Equals(value.Trim(), status, StringComparison.OrdinalIgnoreCase));

        public static void EnsureFinancialExportAllowed(string status, DateTime createdAt)
        {
            if (!OracleExportAllowedForStatus(status))
                throw new InvalidOperationException("Prijenos ove vrste naloga nije uključen.");
            var activated = OracleProductionActivatedUtc;
            var createdUtc = createdAt.Kind == DateTimeKind.Local ? createdAt.ToUniversalTime() : DateTime.SpecifyKind(createdAt, DateTimeKind.Utc);
            if (activated.HasValue && createdUtc < activated.Value)
                throw new InvalidOperationException("Za ovaj dokument postoji nalog iz perioda prije prelaska na produkciju. Taj zapis nije potvrda prijenosa u produkciju i ne šalje se automatski. Provjerite postojeći nalog prije daljnjeg rada.");
        }
    }
}
