namespace TestApp.Services
{
    public interface ICryptographyService
    {
        // MUSZĄ BYĆ ASYNCHRONICZNE (zwracają Task i mają dopisek Async)
        // Jedna metoda Encrypt i Decrypt wystarczy dla obu pól (telefonu i e-maila)
        Task<(string encryptedDek, byte[] encryptedData)> EncryptDataAsync(string rawData);
        Task<string> DecryptDataAsync(string encryptedDek, byte[] encryptedData);
    }
}