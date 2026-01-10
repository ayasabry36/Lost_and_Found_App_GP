//using System;
//using System.IO;
//using System.Security.Cryptography;
//using System.Text;

//public static class EncryptionHelper
//{
//    private static readonly string Key = "12345678901234567890123456789012"; // 32-char key (256-bit)
//    private static readonly string IV = "1234567890123456"; // 16-char IV (128-bit)

//    //  Encrypt Text (string → base64)
//    public static string Encrypt(string plainText)
//    {
//        using Aes aes = Aes.Create();
//        aes.Key = Encoding.UTF8.GetBytes(Key);
//        aes.IV = Encoding.UTF8.GetBytes(IV);
//        aes.Mode = CipherMode.CBC;
//        aes.Padding = PaddingMode.PKCS7;

//        using var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
//        using var ms = new MemoryStream();
//        using var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write);
//        using (var sw = new StreamWriter(cs))
//        {
//            sw.Write(plainText);
//        }

//        return Convert.ToBase64String(ms.ToArray());
//    }

//    //  Decrypt Text (base64 → string)
//    public static string Decrypt(string encryptedText)
//    {
//        using Aes aes = Aes.Create();
//        aes.Key = Encoding.UTF8.GetBytes(Key);
//        aes.IV = Encoding.UTF8.GetBytes(IV);
//        aes.Mode = CipherMode.CBC;
//        aes.Padding = PaddingMode.PKCS7;

//        byte[] buffer = Convert.FromBase64String(encryptedText);

//        using var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
//        using var ms = new MemoryStream(buffer);
//        using var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read);
//        using var sr = new StreamReader(cs);
//        return sr.ReadToEnd();
//    }

//    //  Encrypt File Bytes
//    public static byte[] EncryptBytes(byte[] plainBytes)
//    {
//        using Aes aes = Aes.Create();
//        aes.Key = Encoding.UTF8.GetBytes(Key);
//        aes.IV = Encoding.UTF8.GetBytes(IV);
//        aes.Mode = CipherMode.CBC;
//        aes.Padding = PaddingMode.PKCS7;

//        using var encryptor = aes.CreateEncryptor();
//        return encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);
//    }

//    //  Decrypt File Bytes
//    public static byte[] DecryptBytes(byte[] cipherBytes)
//    {
//        using Aes aes = Aes.Create();
//        aes.Key = Encoding.UTF8.GetBytes(Key);
//        aes.IV = Encoding.UTF8.GetBytes(IV);
//        aes.Mode = CipherMode.CBC;
//        aes.Padding = PaddingMode.PKCS7;

//        using var decryptor = aes.CreateDecryptor();
//        return decryptor.TransformFinalBlock(cipherBytes, 0, cipherBytes.Length);
//    }
//}


using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace GPV1.Helpers
{
    public static class EncryptionHelper
    {
        private static readonly string key = "12345678901234567890123456789012"; // 32 chars
        private static readonly string iv = "1234567890123456"; // 16 chars

        public static string Encrypt(string plainText)
        {
            if (string.IsNullOrWhiteSpace(plainText)) return string.Empty;

            using var aes = Aes.Create();
            aes.Key = Encoding.UTF8.GetBytes(key);
            aes.IV = Encoding.UTF8.GetBytes(iv);
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using var encryptor = aes.CreateEncryptor();
            using var ms = new MemoryStream();
            using var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write);
            using (var sw = new StreamWriter(cs))
            {
                sw.Write(plainText);
            }

            return Convert.ToBase64String(ms.ToArray());
        }

        public static string Decrypt(string cipherText)
        {
            if (string.IsNullOrWhiteSpace(cipherText)) return string.Empty;

            using var aes = Aes.Create();
            aes.Key = Encoding.UTF8.GetBytes(key);
            aes.IV = Encoding.UTF8.GetBytes(iv);
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using var decryptor = aes.CreateDecryptor();
            using var ms = new MemoryStream(Convert.FromBase64String(cipherText));
            using var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read);
            using var sr = new StreamReader(cs);
            return sr.ReadToEnd();
        }
    }
}


