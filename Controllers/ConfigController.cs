using Microsoft.AspNetCore.Mvc;
using System.Security.Cryptography;
using System.Text.Json;

namespace RegistroServiciosApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ConfigController : ControllerBase
    {
        private readonly ConfigurationManager _configManager;
        private readonly IConfiguration _config;

        public ConfigController(ConfigurationManager configManager, IConfiguration config)
        {
            _configManager = configManager;
            _config = config;
        }

        // POST: api/config/login
        [HttpPost("login")]
        public IActionResult Login([FromBody] LoginRequest request)
        {
            var jsonPath = Path.Combine(AppContext.BaseDirectory, "config.json");
            var json = System.IO.File.ReadAllText(jsonPath);
            var data = JsonSerializer.Deserialize<JsonElement>(json);
            
            var storedUsername = data.GetProperty("auth").GetProperty("username").GetString();
            var storedHash = data.GetProperty("auth").GetProperty("password_hash").GetString();

            if (request.Username != storedUsername)
                return Unauthorized("Credenciales inválidas");

            if (!BCrypt.Net.BCrypt.Verify(request.Password, storedHash))
                return Unauthorized("Credenciales inválidas");

            // Devolver config desencriptado
            var decrypted = _configManager.GetDecryptedConfig();
            return Ok(new { success = true, data = decrypted });
        }

        // PUT: api/config/update
        [HttpPut("update")]
        public IActionResult Update([FromBody] object newConfig)
        {
            _configManager.SaveEncryptedConfig(newConfig);
            return Ok(new { success = true, message = "Configuración guardada" });
        }
    }
}