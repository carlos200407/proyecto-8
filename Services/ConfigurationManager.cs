using System;
using System.Text.Json;
using System.Security.Cryptography;
using System.Text;

namespace RegistroServiciosApi.Services
{
    public class ConfigurationManager
    {
        private readonly string _jsonPath = Path.Combine(AppContext.BaseDirectory, "config.json");
        private readonly string _encryptionKey;

        public ConfigurationManager(IConfiguration config)
        {
            _encryptionKey = config["EncryptionKey"] 
                ?? throw new InvalidOperationException("EncryptionKey no configurada");
        }

        // Leer config desencriptado (requiere estar autenticado)
        public dynamic GetDecryptedConfig()
        {
            var json = File.ReadAllText(_jsonPath);
            var data = JsonSerializer.Deserialize<JsonElement>(json);
            var encryptedConfig = data.GetProperty("config").GetString();
            
            var decrypted = Decrypt(encryptedConfig);
            return JsonSerializer.Deserialize<dynamic>(decrypted);
        }

        // Guardar config re-encriptado
        public void SaveEncryptedConfig(object config)
        {
            var json = JsonSerializer.Serialize(config);
            var encrypted = Encrypt(json);
            
            // Leer el JSON existente para mantener auth
            var existing = File.ReadAllText(_jsonPath);
            var data = JsonSerializer.Deserialize<JsonElement>(existing);
            
            // Actualizar config encriptado
            // (serializar nuevamente con config encriptado)
            
            File.WriteAllText(_jsonPath, newJson);
        }

        private string Encrypt(string plaintext)
        {
            using (var aes = Aes.Create())
            {
                aes.Key = Encoding.UTF8.GetBytes(_encryptionKey.PadRight(32).Substring(0, 32));
                aes.GenerateIV();

                using (var encryptor = aes.CreateEncryptor())
                using (var ms = new MemoryStream())
                {
                    ms.Write(aes.IV, 0, aes.IV.Length);
                    using (var cs = new CryptoStream(ms, encryptor, CryptoStreamMode.Write))
                    {
                        using (var sw = new StreamWriter(cs))
                        {
                            sw.Write(plaintext);
                        }
                    }
                    return Convert.ToBase64String(ms.ToArray());
                }
            }
        }

        private string Decrypt(string ciphertext)
        {
            using (var aes = Aes.Create())
            {
                var buffer = Convert.FromBase64String(ciphertext);
                aes.Key = Encoding.UTF8.GetBytes(_encryptionKey.PadRight(32).Substring(0, 32));
                aes.IV = buffer.Take(16).ToArray();

                using (var decryptor = aes.CreateDecryptor())
                using (var ms = new MemoryStream(buffer, 16, buffer.Length - 16))
                using (var cs = new CryptoStream(ms, decryptor, CryptoStreamMode.Read))
                using (var sr = new StreamReader(cs))
                {
                    return sr.ReadToEnd();
                }
            }
        }
    }
}