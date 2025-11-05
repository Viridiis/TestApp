using TestApp.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace TestApp.Services
{
    public class UserService
    {
        private readonly AppDbContext _dbContext;
        private readonly ICryptographyService _cryptoService;

        public UserService(AppDbContext dbContext, ICryptographyService cryptoService)
        {
            _dbContext = dbContext;
            _cryptoService = cryptoService;
        }

        // Metoda umożliwiająca dodawanie opcjonalnego E-maila i zgody
        public async Task AddUserAsync(string firstName, string lastName, string rawPhone, string? rawEmail = null, bool emailConsent = false)
        {
            // 1. Szyfrowanie Telefonu (zawsze)
            var (phoneDek, phoneData) = await _cryptoService.EncryptDataAsync(rawPhone);

            // 2. Warunkowe Szyfrowanie E-maila
            string? emailDek = null;
            byte[]? emailData = null;

            if (emailConsent && !string.IsNullOrEmpty(rawEmail))
            {
                var (eDek, eData) = await _cryptoService.EncryptDataAsync(rawEmail);
                emailDek = eDek;
                emailData = eData;
            }

            var newUser = new User
            {
                FirstName = firstName,
                LastName = lastName,
                EncryptedDek = phoneDek,
                EncryptedPhoneData = phoneData,

                EmailConsent = emailConsent,
                EncryptedEmailDek = emailDek,
                EncryptedEmailData = emailData
            };

            _dbContext.Users.Add(newUser);
            await _dbContext.SaveChangesAsync();
        }

        // POPRAWKA: Typ zwracany to teraz krotka z trzema elementami
        public async Task<(User User, string DecryptedPhone, string? DecryptedEmail)?> GetUserDecrypyedAsync(int userId)
        {
            var user = await _dbContext.Users.FindAsync(userId);
            if (user == null) return null;

            // 1. Deszyfrowanie Telefonu (zawsze)
            string decryptedPhone = await _cryptoService.DecryptDataAsync(user.EncryptedDek, user.EncryptedPhoneData);

            // 2. Warunkowe Deszyfrowanie E-maila
            string? decryptedEmail = null;

            // Logika używa tej samej, ogólnej metody DecryptDataAsync
            if (user.EmailConsent && user.EncryptedEmailDek != null && user.EncryptedEmailData != null)
            {
                decryptedEmail = await _cryptoService.DecryptDataAsync(user.EncryptedEmailDek, user.EncryptedEmailData);
            }

            // 3. Zwróć rozszerzoną krotkę
            return (user, decryptedPhone, decryptedEmail);
        }

        public async Task<List<User>> GetAllUsersAsync()
        {
            return await _dbContext.Users.ToListAsync();
        }
    }
}