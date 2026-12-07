using System;
using System.Security.Cryptography;

namespace Materijalno.Model.Services
{
    public sealed class ApplicationUser
    {
        internal ApplicationUser(string name, bool isAdmin)
        {
            Name = name;
            IsAdmin = isAdmin;
        }

        public string Name { get; }
        public bool IsAdmin { get; }
    }

    /// <summary>Local accounts for this desktop application; passwords are never persisted as text.</summary>
    public static class UserSession
    {
        private const int Iterations = 210000;
        public static ApplicationUser CurrentUser { get; private set; }

        public static bool TrySignIn(string userName, string password)
        {
            CurrentUser = null;
            if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrEmpty(password)) return false;

            string name, salt, hash;
            bool admin;
            if (string.Equals(userName.Trim(), "Admin", StringComparison.OrdinalIgnoreCase))
            {
                name = "Admin";
                admin = true;
                salt = "2ahwmrPWyjvsuMJrugPNWBSc6R/7620a";
                hash = "CbqhUgveohL8AiqIrwEvUqqafWf7AdEc17Qd4ZpQQzY=";
            }
            else if (string.Equals(userName.Trim(), "Mirsada", StringComparison.OrdinalIgnoreCase))
            {
                name = "Mirsada";
                admin = false;
                salt = "TAwXjHkA2OmOK1ZgzAM1lEdVn07E5JoE";
                hash = "q0RPIQGY+9FAMb68RdRcMERicb+k4/t5J/7C4LeviFA=";
            }
            else return false;

            using (var derive = new Rfc2898DeriveBytes(password, Convert.FromBase64String(salt), Iterations, HashAlgorithmName.SHA256))
            {
                var expected = Convert.FromBase64String(hash);
                var actual = derive.GetBytes(expected.Length);
                int difference = 0;
                for (int i = 0; i < expected.Length; i++) difference |= expected[i] ^ actual[i];
                Array.Clear(actual, 0, actual.Length);
                if (difference != 0) return false;
            }

            CurrentUser = new ApplicationUser(name, admin);
            return true;
        }

        public static void SignOut() => CurrentUser = null;
    }
}
