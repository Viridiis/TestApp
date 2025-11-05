// Plik: Services/GcpKmsService.cs

using System.Text;
using System.Security.Cryptography;
using Google.Cloud.Kms.V1;
using Microsoft.Extensions.Configuration;
using Google.Protobuf;
using System;
using System.IO;

namespace TestApp.Services
{
    public class GcpKmsService : ICryptographyService
    {
        private readonly KeyManagementServiceClient _kmsClient;
        private readonly string _kekKeyName;

        public GcpKmsService(IConfiguration configuration)
        {
            // Inicjalizacja klienta KeyManagementServiceClient
            _kmsClient = KeyManagementServiceClient.Create();

            _kekKeyName = configuration["KmsSettings:KekKeyName"] ??
                          throw new InvalidOperationException("Brak 'KmsSettings:KekKeyName' w konfiguracji. Sprawdź appsettings.json.");
        }

        // --- METODY DLA TELEFONU ---

        // Metoda interfejsu: Szyfrowanie Danych (Asynchroniczne)
        public async Task<(string encryptedDek, byte[] encryptedData)> EncryptDataAsync(string rawData)
        {
            // 1. Generowanie UNIKALNEGO Klucza Danych (DEK - 256 bitów)
            var dek = GenerateRandomDek();

            // 2. Szyfrowanie DANYCH JAWNYCH za pomocą DEK (lokalnie AES-256)
            byte[] rawBytes = Encoding.UTF8.GetBytes(rawData);
            byte[] encryptedData = EncryptWithAes(rawBytes, dek);

            // Zwiększenie Bezpieczeństwa: Natychmiastowe czyszczenie jawnego klucza DEK
            Array.Clear(dek, 0, dek.Length);

            // 3. Szyfrowanie DEK za pomocą KEK (Owinięcie klucza - Google KMS API)
            string encryptedDek = await EncryptDekWithKmsAsync(_kekKeyName, dek);

            return (encryptedDek, encryptedData);
        }

        // Metoda interfejsu: Deszyfrowanie Danych (Asynchroniczne)
        public async Task<string> DecryptDataAsync(string encryptedDek, byte[] encryptedData)
        {
            // 1. Deszyfrowanie DEK za pomocą KEK (Rozwinięcie klucza - Google KMS API)
            byte[] dekPlaintext = await DecryptDekWithKmsAsync(_kekKeyName, encryptedDek);

            // 2. Deszyfrowanie DANYCH za pomocą DEK (lokalnie AES-256)
            string decryptedData = Encoding.UTF8.GetString(DecryptWithAes(encryptedData, dekPlaintext));

            // Zwiększenie Bezpieczeństwa: Natychmiastowe czyszczenie jawnego klucza DEK
            Array.Clear(dekPlaintext, 0, dekPlaintext.Length);

            return decryptedData;
        }

        // --- NOWE METODY DLA E-MAILA (W pełni zaimplementowane) ---

        public async Task<(string encryptedDek, byte[] encryptedData)> EncryptEmailAsync(string rawEmail)
        {
            // 1. Generowanie Klucza Danych (DEK)
            var dek = GenerateRandomDek();

            // 2. Szyfrowanie DANYCH JAWNYCH za pomocą DEK
            byte[] rawBytes = Encoding.UTF8.GetBytes(rawEmail);
            byte[] encryptedData = EncryptWithAes(rawBytes, dek);

            // Czyszczenie pamięci
            Array.Clear(dek, 0, dek.Length);

            // 3. Szyfrowanie DEK za pomocą KEK (Google KMS API)
            string encryptedDek = await EncryptDekWithKmsAsync(_kekKeyName, dek);

            return (encryptedDek, encryptedData);
        }

        public async Task<string> DecryptEmailAsync(string encryptedDek, byte[] encryptedData)
        {
            // 1. Deszyfrowanie DEK za pomocą KEK (Google KMS API)
            byte[] dekPlaintext = await DecryptDekWithKmsAsync(_kekKeyName, encryptedDek);

            // 2. Deszyfrowanie DANYCH za pomocą DEK
            string decryptedData = Encoding.UTF8.GetString(DecryptWithAes(encryptedData, dekPlaintext));

            // Czyszczenie pamięci
            Array.Clear(dekPlaintext, 0, dekPlaintext.Length);

            return decryptedData;
        }

        // --- POMOCNICZE METODY KMS API ---

        private byte[] GenerateRandomDek()
        {
            // 256 bitów = 32 bajty
            return RandomNumberGenerator.GetBytes(32);
        }

        private async Task<string> EncryptDekWithKmsAsync(string kekKeyName, byte[] dek)
        {
            var response = await _kmsClient.EncryptAsync(
                new EncryptRequest
                {
                    Name = kekKeyName,
                    Plaintext = ByteString.CopyFrom(dek)
                });

            return response.Ciphertext.ToBase64();
        }

        private async Task<byte[]> DecryptDekWithKmsAsync(string kekKeyName, string encryptedDek)
        {
            // W tym miejscu nie wprowadzamy poprawek do prefiksu KMS_WRAPPED_,
            // ponieważ zakładamy, że baza danych ma już poprawne dane Base64
            // lub problem został rozwiązany poza tym plikiem.
            var request = new DecryptRequest
            {
                Name = kekKeyName,
                Ciphertext = ByteString.FromBase64(encryptedDek)
            };

            var response = await _kmsClient.DecryptAsync(request);

            return response.Plaintext.ToByteArray();
        }

        // --- POMOCNICZE METODY AES (SYMETRYCZNE) ---

        private byte[] EncryptWithAes(byte[] data, byte[] key)
        {
            using (Aes aesAlg = Aes.Create())
            {
                aesAlg.Key = key;
                aesAlg.Mode = CipherMode.CBC;
                aesAlg.Padding = PaddingMode.PKCS7;
                aesAlg.GenerateIV(); // Generowanie unikalnego wektora inicjującego (IV)

                ICryptoTransform encryptor = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV);

                using (MemoryStream msEncrypt = new MemoryStream())
                {
                    // Najpierw zapisujemy IV (bez niego odszyfrowanie jest niemożliwe)
                    msEncrypt.Write(aesAlg.IV, 0, aesAlg.IV.Length);

                    using (CryptoStream csEncrypt = new CryptoStream(msEncrypt, encryptor, CryptoStreamMode.Write))
                    {
                        csEncrypt.Write(data, 0, data.Length);
                        csEncrypt.FlushFinalBlock();
                    }
                    return msEncrypt.ToArray();
                }
            }
        }

        private byte[] DecryptWithAes(byte[] encryptedData, byte[] key)
        {
            using (Aes aesAlg = Aes.Create())
            {
                aesAlg.Key = key;
                aesAlg.Mode = CipherMode.CBC;
                aesAlg.Padding = PaddingMode.PKCS7;

                // Odczytujemy IV z początku zaszyfrowanych danych
                byte[] iv = new byte[aesAlg.BlockSize / 8];
                Buffer.BlockCopy(encryptedData, 0, iv, 0, iv.Length);
                aesAlg.IV = iv;

                ICryptoTransform decryptor = aesAlg.CreateDecryptor(aesAlg.Key, aesAlg.IV);

                int ivLength = iv.Length;
                int dataLength = encryptedData.Length - ivLength;
                byte[] dataToDecrypt = new byte[dataLength];
                Buffer.BlockCopy(encryptedData, ivLength, dataToDecrypt, 0, dataLength);

                using (MemoryStream msDecrypt = new MemoryStream(dataToDecrypt))
                {
                    using (CryptoStream csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read))
                    {
                        using (MemoryStream ms = new MemoryStream())
                        {
                            csDecrypt.CopyTo(ms);
                            return ms.ToArray();
                        }
                    }
                }
            }
        }
    }
}