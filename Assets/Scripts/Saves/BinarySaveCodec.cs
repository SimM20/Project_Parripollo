using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using UnityEngine;

/// <summary>
/// Resultado de leer un archivo de guardado. Distingue "no se pudo abrir" (bloqueo de antivirus o de la
/// nube, permisos: el contenido puede estar sano) de "se leyó y no es válido" (corrupto o de otra versión).
/// </summary>
public enum SaveReadStatus
{
    Ok,
    Missing,
    Unreadable,
    Rejected
}

/// <summary>
/// Codec binario autenticado para archivos de guardado (.dat) de Parrilla 40.
/// Pipeline de escritura:
///   BinaryWriter (UTF-8) -> DeflateStream (compresión) -> AES-256-CBC (IV aleatorio por guardado) -> HMAC-SHA256 (Encrypt-then-MAC).
///
/// Evita que los archivos de guardado o récords sean legibles o editables en texto plano / editores hexadecimales
/// y no utiliza BinaryFormatter (compatible 100% con Mono e IL2CPP).
/// </summary>
public static class BinarySaveCodec
{
    private static readonly byte[] Magic = { (byte)'P', (byte)'4', (byte)'0', (byte)'B' };
    private const byte EnvelopeVersion = 1;
    private const int IvSize = 16;
    private const int HmacSize = 32;
    private const int MinBlockSize = 16;
    private const int MinFileSize = 4 + 1 + IvSize + MinBlockSize + HmacSize;
    private const int MaxFileSize = 16 * 1024 * 1024; // 16 MB guard

    // Un antivirus o la sincronización en la nube pueden tener el archivo tomado unos milisegundos.
    private const int IoAttempts = 4;
    private const int IoRetryDelayMs = 40;

    // Semillas internas separadas por dominio para derivar claves de 256 bits (cifrado vs autenticación)
    private static readonly byte[] SeedPartA =
    {
        0x52, 0x75, 0x74, 0x61, 0x34, 0x30, 0x5F, 0x50,
        0x61, 0x72, 0x72, 0x69, 0x70, 0x6F, 0x6C, 0x6C
    };

    private static readonly byte[] SeedPartB =
    {
        0x6F, 0x5F, 0x41, 0x73, 0x61, 0x64, 0x6F, 0x5F,
        0x32, 0x30, 0x32, 0x36, 0x5F, 0x53, 0x61, 0x76
    };

    private static byte[] cachedEncKey;
    private static byte[] cachedMacKey;

    private static void EnsureKeys()
    {
        if (cachedEncKey != null && cachedMacKey != null)
            return;

        using (SHA256 sha = SHA256.Create())
        {
            byte[] buffer = new byte[SeedPartA.Length + SeedPartB.Length + 4];
            Buffer.BlockCopy(SeedPartA, 0, buffer, 0, SeedPartA.Length);
            Buffer.BlockCopy(SeedPartB, 0, buffer, SeedPartA.Length, SeedPartB.Length);

            // Clave de cifrado AES-256
            buffer[buffer.Length - 4] = 0x45; // 'E'
            buffer[buffer.Length - 3] = 0x4E; // 'N'
            buffer[buffer.Length - 2] = 0x43; // 'C'
            buffer[buffer.Length - 1] = 0x01;
            cachedEncKey = sha.ComputeHash(buffer);

            // Clave independiente para HMAC-SHA256
            buffer[buffer.Length - 4] = 0x4D; // 'M'
            buffer[buffer.Length - 3] = 0x41; // 'A'
            buffer[buffer.Length - 2] = 0x43; // 'C'
            buffer[buffer.Length - 1] = 0x02;
            cachedMacKey = sha.ComputeHash(buffer);
        }
    }

    public static bool WriteToFile(string filePath, Action<BinaryWriter> writePayload)
    {
        if (string.IsNullOrEmpty(filePath) || writePayload == null)
            return false;

        try
        {
            EnsureKeys();

            // 1) Serializar a binario y comprimir con Deflate
            byte[] compressedPayload;
            using (var rawStream = new MemoryStream())
            {
                using (var deflate = new DeflateStream(rawStream, System.IO.Compression.CompressionLevel.Optimal, leaveOpen: true))
                using (var writer = new BinaryWriter(deflate, Encoding.UTF8, leaveOpen: false))
                {
                    writePayload(writer);
                    writer.Flush();
                }

                compressedPayload = rawStream.ToArray();
            }

            // 2) Cifrar con AES-256-CBC e IV aleatorio nuevo
            byte[] iv;
            byte[] cipherBytes;
            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = cachedEncKey;
                aes.GenerateIV();
                iv = aes.IV;

                using (var cipherStream = new MemoryStream())
                {
                    using (ICryptoTransform encryptor = aes.CreateEncryptor(aes.Key, iv))
                    using (var cryptoStream = new CryptoStream(cipherStream, encryptor, CryptoStreamMode.Write))
                    {
                        cryptoStream.Write(compressedPayload, 0, compressedPayload.Length);
                        cryptoStream.FlushFinalBlock();
                    }

                    cipherBytes = cipherStream.ToArray();
                }
            }

            // 3) Armar sobre [Magic(4) | Version(1) | IV(16) | Ciphertext(M)] y firmarlo con HMAC-SHA256 (32)
            int signedLength = Magic.Length + 1 + IvSize + cipherBytes.Length;
            byte[] finalBuffer = new byte[signedLength + HmacSize];

            Buffer.BlockCopy(Magic, 0, finalBuffer, 0, Magic.Length);
            finalBuffer[Magic.Length] = EnvelopeVersion;
            Buffer.BlockCopy(iv, 0, finalBuffer, Magic.Length + 1, IvSize);
            Buffer.BlockCopy(cipherBytes, 0, finalBuffer, Magic.Length + 1 + IvSize, cipherBytes.Length);

            using (var hmac = new HMACSHA256(cachedMacKey))
            {
                byte[] tag = hmac.ComputeHash(finalBuffer, 0, signedLength);
                Buffer.BlockCopy(tag, 0, finalBuffer, signedLength, HmacSize);
            }

            // 4) Escritura atómica vía archivo temporal
            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            string tempPath = filePath + ".tmp";
            WriteAndFlush(tempPath, finalBuffer);
            CommitTempFile(tempPath, filePath);

            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[BinarySaveCodec] Error al guardar '" + filePath + "': " + ex.Message);
            return false;
        }
    }

    /// <summary>
    /// Reemplaza <paramref name="filePath"/> por el temporal ya completo y deja la versión anterior en
    /// <c>.bak</c>. Lanza si no se pudo: en ese caso el temporal queda en disco con los datos nuevos.
    /// </summary>
    internal static void CommitTempFile(string tempPath, string filePath)
    {
        string backupPath = filePath + ".bak";

        for (int attempt = 1; attempt <= IoAttempts; attempt++)
        {
            try
            {
                if (File.Exists(filePath))
                    File.Replace(tempPath, filePath, backupPath);
                else
                    File.Move(tempPath, filePath);

                return;
            }
            catch (Exception)
            {
                if (attempt < IoAttempts)
                    Thread.Sleep(IoRetryDelayMs);
            }
        }

        // Último recurso para discos que no soportan File.Replace. Que falle la copia de respaldo no
        // impide guardar.
        try
        {
            if (File.Exists(filePath))
                File.Copy(filePath, backupPath, overwrite: true);
        }
        catch (Exception) { }

        File.Copy(tempPath, filePath, overwrite: true);
        File.Delete(tempPath);
    }

    private static void WriteAndFlush(string path, byte[] bytes)
    {
        using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(true);
        }
    }

    private static byte[] ReadAllBytesWithRetry(string filePath)
    {
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                return File.ReadAllBytes(filePath);
            }
            catch (Exception) when (attempt < IoAttempts)
            {
                Thread.Sleep(IoRetryDelayMs);
            }
        }
    }

    public static SaveReadStatus ReadFromFile(string filePath, Action<BinaryReader> readPayload, out string error)
    {
        error = null;

        if (string.IsNullOrEmpty(filePath) || readPayload == null)
        {
            error = "Argumentos inválidos.";
            return SaveReadStatus.Missing;
        }

        if (!File.Exists(filePath))
        {
            error = "Archivo inexistente.";
            return SaveReadStatus.Missing;
        }

        byte[] fileBytes;
        try
        {
            fileBytes = new FileInfo(filePath).Length <= MaxFileSize
                ? ReadAllBytesWithRetry(filePath)
                : Array.Empty<byte>();
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return SaveReadStatus.Unreadable;
        }

        return TryDecode(fileBytes, readPayload, out error) ? SaveReadStatus.Ok : SaveReadStatus.Rejected;
    }

    private static bool TryDecode(byte[] fileBytes, Action<BinaryReader> readPayload, out string error)
    {
        error = null;

        try
        {
            if (fileBytes.Length < MinFileSize)
            {
                error = "Tamaño de archivo inválido o corrupto.";
                return false;
            }

            for (int i = 0; i < Magic.Length; i++)
            {
                if (fileBytes[i] != Magic[i])
                {
                    error = "Encabezado mágico inválido.";
                    return false;
                }
            }

            byte version = fileBytes[Magic.Length];
            if (version != EnvelopeVersion)
            {
                error = "Versión de contenedor no soportada: " + version;
                return false;
            }

            EnsureKeys();

            // 1) Verificar firma HMAC-SHA256 en tiempo constante antes de descifrar (Encrypt-then-MAC)
            int signedLength = fileBytes.Length - HmacSize;
            using (var hmac = new HMACSHA256(cachedMacKey))
            {
                byte[] expectedTag = hmac.ComputeHash(fileBytes, 0, signedLength);
                int diff = 0;
                for (int i = 0; i < HmacSize; i++)
                    diff |= expectedTag[i] ^ fileBytes[signedLength + i];

                if (diff != 0)
                {
                    error = "Firma de integridad inválida (archivo modificado o corrupto).";
                    return false;
                }
            }

            // 2) Extraer IV + Ciphertext, descifrar AES-256-CBC y descomprimir Deflate
            byte[] iv = new byte[IvSize];
            int headerOffset = Magic.Length + 1;
            Buffer.BlockCopy(fileBytes, headerOffset, iv, 0, IvSize);

            int cipherOffset = headerOffset + IvSize;
            int cipherLength = signedLength - cipherOffset;

            using (Aes aes = Aes.Create())
            {
                aes.KeySize = 256;
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = cachedEncKey;
                aes.IV = iv;

                using (var cipherInput = new MemoryStream(fileBytes, cipherOffset, cipherLength, writable: false))
                using (ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV))
                using (var cryptoStream = new CryptoStream(cipherInput, decryptor, CryptoStreamMode.Read))
                using (var deflate = new DeflateStream(cryptoStream, CompressionMode.Decompress))
                using (var reader = new BinaryReader(deflate, Encoding.UTF8))
                {
                    readPayload(reader);
                }
            }

            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }
}
