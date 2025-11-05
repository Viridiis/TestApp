// Plik: Models/User.cs

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TestApp.Models
{
    [Table("users")] // Mapowanie do nazwy tabeli w postgresql
    public class User
    {
        [Key]
        [Column("id")]
        public int Id { get; set; }

        [Required]
        [Column("first_name")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [Column("last_name")]
        public string LastName { get; set; } = string.Empty;

        // --- POLA DLA TELEFONU ---
        // Pole na dane binarne (BYTEA w PostgreSQL)
        [Required]
        [Column("encrypted_phone_data")]
        public byte[] EncryptedPhoneData { get; set; } = new byte[0];

        // Pole na zaszyfrowany klucz DEK
        [Required]
        [Column("encrypted_dek")]
        public string EncryptedDek { get; set; } = string.Empty;

        // --- POLA DLA E-MAILA ---
        // Pole na zgodę marketingową
        [Column("email_consent")]
        public bool EmailConsent { get; set; } = false; // Domyślnie brak zgody

        // Pole na zaszyfrowany klucz DEK dla E-MAILA
        [Column("encrypted_email_dek")]
        public string? EncryptedEmailDek { get; set; } // Opcjonalne (jeśli nie ma zgody)

        // Pole na zaszyfrowaną TREŚĆ E-MAILA
        [Column("encrypted_email_data")]
        public byte[]? EncryptedEmailData { get; set; } // Opcjonalne (jeśli nie ma zgody)
    }
}