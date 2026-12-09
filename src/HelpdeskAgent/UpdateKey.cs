// ── ШПАРГАЛКА ─────────────────────────────────────────
// Проверка подписи обновлений. Без неё любой, кто в сети выдаст себя за сервер,
// мог бы тихо разослать свою программу на все компьютеры.
// Пара ключей ECDSA: закрытый — только у автора (~/.helpdesk/update-key.pem, НЕ в git),
// им scripts/publish.sh подписывает список файлов (openssl dgst -sign).
// Открытый — здесь, в коде: им можно только проверить подпись, подделать нельзя.
// Rfc3279DerSequence — формат подписи, который выдаёт openssl.
// ────────────────────────────────────────────────────

using System.Security.Cryptography;

namespace HelpdeskAgent;

public static class UpdateKey
{
    private const string PublicKey = """
        -----BEGIN PUBLIC KEY-----
        MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEQ7K9jzoUWOey/n0vr8HxY8hxLzZR
        OneNuWkriUZeJPjlKkNfWudtY2m98s+yhd/2KnY1ZcsjnAjjgw/HBHelDQ==
        -----END PUBLIC KEY-----
        """;

    // true — данные подписаны закрытым ключом автора и не изменены.
    public static bool Verify(byte[] data, byte[] signature)
    {
        using var key = ECDsa.Create();
        key.ImportFromPem(PublicKey);
        return key.VerifyData(data, signature, HashAlgorithmName.SHA256, DSASignatureFormat.Rfc3279DerSequence);
    }
}
