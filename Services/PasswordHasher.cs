using System;
using System.Security.Cryptography;

namespace SimpleAccountingAppNew.Services
{
    public static class PasswordHasher
    {
        private const int SaltSize = 16; // 16 bytes for salt
        private const int KeySize = 32;  // 32 bytes for hash
        private const int Iterations = 10000; // Number of iterations for PBKDF2

        public static string HashPassword(string password)
        {
            // 💡 تم إضافة تحقق من null
            if (password == null) throw new ArgumentNullException(nameof(password));

            using (var algorithm = new Rfc2898DeriveBytes(
                password,
                SaltSize,
                Iterations,
                HashAlgorithmName.SHA256))
            {
                var salt = algorithm.Salt;
                var key = algorithm.GetBytes(KeySize);

                // Combine salt and key
                var hashBytes = new byte[SaltSize + KeySize];
                Buffer.BlockCopy(salt, 0, hashBytes, 0, SaltSize);
                Buffer.BlockCopy(key, 0, hashBytes, SaltSize, KeySize);

                return Convert.ToBase64String(hashBytes);
            }
        }

        public static bool VerifyPassword(string password, string hashedPassword)
        {
            // 💡 تم إضافة تحقق من null
            if (password == null) throw new ArgumentNullException(nameof(password));
            if (hashedPassword == null) throw new ArgumentNullException(nameof(hashedPassword));

            var hashBytes = Convert.FromBase64String(hashedPassword);

            var salt = new byte[SaltSize];
            Buffer.BlockCopy(hashBytes, 0, salt, 0, SaltSize);

            using (var algorithm = new Rfc2898DeriveBytes(
                password,
                salt,
                Iterations,
                HashAlgorithmName.SHA256))
            {
                var key = algorithm.GetBytes(KeySize);

                // Compare the generated key with the stored key
                for (int i = 0; i < KeySize; i++)
                {
                    if (key[i] != hashBytes[SaltSize + i])
                    {
                        return false;
                    }
                }
            }
            return true;
        }
    }
}
