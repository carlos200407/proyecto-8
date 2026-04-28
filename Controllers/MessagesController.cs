using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using RegistroServiciosApi.Services;
using System.Text.RegularExpressions;
using System.Text.Json;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;

namespace RegistroServiciosApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MessagesController : ControllerBase
    {
        private readonly string? _connectionString;
        private readonly IConfiguration _config;
        private readonly AuthSessionStore _authStore;

        public MessagesController(IConfiguration config, AuthSessionStore authStore)
        {
            _config            = config;
            _connectionString  = config.GetConnectionString("DefaultConnection") ?? "";
            _authStore         = authStore;
        }

        // ─────────────────────────────────────────────────────────
        // POST api/messages/send
        // Body: { destinatarios: [idperson, ...], mensaje: "...", plataforma: "wa" | "tg" }
        // ─────────────────────────────────────────────────────────
        [HttpPost("send")]
        public async Task<IActionResult> Send([FromBody] MensajeDto dto)
        {
            var authError = ValidarAccesoMensajes();
            if (authError != null) return authError;

            if (dto.Destinatarios == null || dto.Destinatarios.Count == 0)
                return BadRequest(new { message = "Debes seleccionar al menos un destinatario." });

            if (string.IsNullOrWhiteSpace(dto.Mensaje))
                return BadRequest(new { message = "El mensaje no puede estar vacío." });

            if (dto.Plataforma != "wa" && dto.Plataforma != "tg")
                return BadRequest(new { message = "Plataforma inválida. Usa 'wa' o 'tg'." });

            // 1. Obtener destinatarios desde BD
            var destinatarios = await ObtenerDestinatariosAsync(dto.Destinatarios);
            if (!destinatarios.Any())
                return BadRequest(new { message = "No se encontraron destinatarios válidos." });

            var solicitados = dto.Destinatarios.Distinct().ToHashSet();
            var encontrados = destinatarios.Select(d => d.Id).ToHashSet();
            var faltantes = solicitados.Where(id => !encontrados.Contains(id)).ToList();
            if (faltantes.Any())
            {
                return BadRequest(new
                {
                    message = "Se detectaron destinatarios no registrados.",
                    idsNoRegistrados = faltantes
                });
            }

            // 2. Enviar según plataforma
            var resultados = dto.Plataforma == "wa"
                ? await EnviarWhatsApp(destinatarios, dto.Mensaje)
                : await EnviarTelegram(destinatarios, dto.Mensaje);

            // 3. Registrar en log
            await RegistrarLogAsync(dto, destinatarios, resultados);

            var enviados = resultados.Count(r => r.Exito);
            var fallidos = resultados.Count(r => !r.Exito);

            return Ok(new
            {
                message    = $"Proceso completado: {enviados} enviado(s), {fallidos} fallido(s).",
                enviados,
                fallidos,
                detalle    = resultados
            });
        }

        // ─────────────────────────────────────────────────────────
        // GET api/messages/logs  — historial de mensajes enviados
        // ─────────────────────────────────────────────────────────
        [HttpGet("logs")]
        public async Task<IActionResult> GetLogs()
        {
            var authError = ValidarAccesoMensajes();
            if (authError != null) return authError;

            var lista = new List<object>();
            try
            {
                using var cn  = new SqlConnection(_connectionString);
                await cn.OpenAsync();
                using var cmd = new SqlCommand(
                    @"SELECT TOP 100 ml.Id, ml.FechaEnvio, ml.Plataforma,
                             ml.Mensaje, ml.TotalEnviados, ml.TotalFallidos
                      FROM MensajesLog ml
                      ORDER BY ml.FechaEnvio DESC", cn);
                using var dr = await cmd.ExecuteReaderAsync();
                while (await dr.ReadAsync())
                {
                    lista.Add(new
                    {
                        id            = dr["Id"],
                        fechaEnvio    = dr["FechaEnvio"],
                        plataforma    = dr["Plataforma"]?.ToString(),
                        mensaje       = dr["Mensaje"]?.ToString(),
                        totalEnviados = dr["TotalEnviados"],
                        totalFallidos = dr["TotalFallidos"]
                    });
                }
                return Ok(lista);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error al obtener logs.", details = ex.Message });
            }
        }

        // ─────────────────────────────────────────────────────────
        // PRIVADOS
        // ─────────────────────────────────────────────────────────

        private async Task<List<(int Id, string Nombre, string Telefono, string TelegramChatId)>> ObtenerDestinatariosAsync(List<int> ids)
        {
            var resultado = new List<(int, string, string, string)>();
            using var cn  = new SqlConnection(_connectionString);
            await cn.OpenAsync();

            var inClause = string.Join(",", ids.Select((_, i) => $"@id{i}"));
            using var cmd = new SqlCommand(
                $"SELECT Idperson, Apellidos, Nombres, Telefono, TelegramChatId FROM Personal WHERE Idperson IN ({inClause})", cn);

            for (int i = 0; i < ids.Count; i++)
                cmd.Parameters.AddWithValue($"@id{i}", ids[i]);

            using var dr = await cmd.ExecuteReaderAsync();
            while (await dr.ReadAsync())
            {
                var tel = dr["Telefono"]?.ToString()?.Trim() ?? "";
                // Normalizar: si empieza con 9 y tiene 9 dígitos → agregar +51
                if (tel.Length == 9 && tel.StartsWith("9"))
                    tel = "+51" + tel;

                var telegramChatId = dr["TelegramChatId"]?.ToString()?.Trim() ?? "";

                resultado.Add((
                    (int)dr["Idperson"],
                    $"{dr["Apellidos"]} {dr["Nombres"]}",
                    tel,
                    telegramChatId
                ));
            }
            return resultado;
        }

        private async Task<List<ResultadoEnvio>> EnviarWhatsApp(
            List<(int Id, string Nombre, string Telefono, string TelegramChatId)> destinatarios,
            string mensaje)
        {
            var sid      = _config["Twilio:AccountSid"]   ?? "";
            var token    = _config["Twilio:AuthToken"]    ?? "";
            var from     = _config["Twilio:WhatsAppFrom"] ?? "";

            if (string.IsNullOrWhiteSpace(sid) || string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(from))
            {
                return destinatarios.Select(d => new ResultadoEnvio
                {
                    IdPersonal = d.Id,
                    Nombre = d.Nombre,
                    Telefono = d.Telefono,
                    Exito = false,
                    Detalle = "Configuración Twilio incompleta."
                }).ToList();
            }

            TwilioClient.Init(sid, token);

            var resultados = new List<ResultadoEnvio>();

            foreach (var (id, nombre, tel, _) in destinatarios)
            {
                if (string.IsNullOrWhiteSpace(tel))
                {
                    resultados.Add(new ResultadoEnvio
                    {
                        IdPersonal = id,
                        Nombre     = nombre,
                        Telefono   = tel,
                        Exito      = false,
                        Detalle    = "Sin teléfono registrado."
                    });
                    continue;
                }
                if (!EsTelefonoValido(tel))
                {
                    resultados.Add(new ResultadoEnvio
                    {
                        IdPersonal = id,
                        Nombre = nombre,
                        Telefono = tel,
                        Exito = false,
                        Detalle = "Número inválido para WhatsApp (usa formato internacional, ej: +51999999999)."
                    });
                    continue;
                }

                try
                {
                    var msg = await MessageResource.CreateAsync(
                        to:   new PhoneNumber($"whatsapp:{tel}"),
                        from: new PhoneNumber(from),
                        body: mensaje
                    );

                    resultados.Add(new ResultadoEnvio
                    {
                        IdPersonal = id,
                        Nombre     = nombre,
                        Telefono   = tel,
                        Exito      = true,
                        Detalle    = msg.Sid
                    });
                }
                catch (Exception ex)
                {
                    resultados.Add(new ResultadoEnvio
                    {
                        IdPersonal = id,
                        Nombre     = nombre,
                        Telefono   = tel,
                        Exito      = false,
                        Detalle    = NormalizarErrorWhatsApp(ex.Message)
                    });
                }
            }
            return resultados;
        }

        private async Task<List<ResultadoEnvio>> EnviarTelegram(
            List<(int Id, string Nombre, string Telefono, string TelegramChatId)> destinatarios,
            string mensaje)
        {
            var token = _config["Telegram:BotToken"] ?? "";
            var resultados = new List<ResultadoEnvio>();

            if (string.IsNullOrWhiteSpace(token))
            {
                resultados.AddRange(destinatarios.Select(d => new ResultadoEnvio
                {
                    IdPersonal = d.Id,
                    Nombre     = d.Nombre,
                    Telefono   = d.Telefono,
                    Exito      = false,
                    Detalle    = "Falta configurar Telegram:BotToken en appsettings."
                }));
                return resultados;
            }

            using var http = new HttpClient();
            foreach (var (id, nombre, tel, chatId) in destinatarios)
            {
                if (string.IsNullOrWhiteSpace(chatId))
                {
                    resultados.Add(new ResultadoEnvio
                    {
                        IdPersonal = id,
                        Nombre     = nombre,
                        Telefono   = tel,
                        Exito      = false,
                        Detalle    = "Sin TelegramChatId registrado."
                    });
                    continue;
                }
                if (!EsTelegramChatIdValido(chatId))
                {
                    resultados.Add(new ResultadoEnvio
                    {
                        IdPersonal = id,
                        Nombre = nombre,
                        Telefono = tel,
                        Exito = false,
                        Detalle = "TelegramChatId inválido."
                    });
                    continue;
                }

                try
                {
                    var url = $"https://api.telegram.org/bot{token}/sendMessage" +
                              $"?chat_id={Uri.EscapeDataString(chatId)}" +
                              $"&text={Uri.EscapeDataString(mensaje)}";

                    using var response = await http.GetAsync(url);
                    var body = await response.Content.ReadAsStringAsync();

                    if (!response.IsSuccessStatusCode)
                    {
                        resultados.Add(new ResultadoEnvio
                        {
                            IdPersonal = id,
                            Nombre     = nombre,
                            Telefono   = tel,
                            Exito      = false,
                            Detalle    = NormalizarErrorTelegram(body, $"HTTP {(int)response.StatusCode}: {response.ReasonPhrase}")
                        });
                        continue;
                    }

                    using var doc = JsonDocument.Parse(body);
                    var ok = doc.RootElement.GetProperty("ok").GetBoolean();
                    if (ok)
                    {
                        resultados.Add(new ResultadoEnvio
                        {
                            IdPersonal = id,
                            Nombre     = nombre,
                            Telefono   = tel,
                            Exito      = true,
                            Detalle    = "Telegram enviado."
                        });
                    }
                    else
                    {
                        var detalle = doc.RootElement.TryGetProperty("description", out var desc)
                            ? desc.GetString() ?? "Fallo desconocido Telegram."
                            : "Fallo desconocido Telegram.";
                        resultados.Add(new ResultadoEnvio
                        {
                            IdPersonal = id,
                            Nombre     = nombre,
                            Telefono   = tel,
                            Exito      = false,
                            Detalle    = NormalizarErrorTelegram(detalle, detalle)
                        });
                    }
                }
                catch (Exception ex)
                {
                    resultados.Add(new ResultadoEnvio
                    {
                        IdPersonal = id,
                        Nombre     = nombre,
                        Telefono   = tel,
                        Exito      = false,
                        Detalle    = ex.Message
                    });
                }
            }

            return resultados;
        }

        private async Task RegistrarLogAsync(
            MensajeDto dto,
            List<(int Id, string Nombre, string Telefono, string TelegramChatId)> telefonos,
            List<ResultadoEnvio> resultados)
        {
            try
            {
                using var cn  = new SqlConnection(_connectionString);
                await cn.OpenAsync();
                using var cmd = new SqlCommand(
                    @"INSERT INTO MensajesLog (FechaEnvio, Plataforma, Mensaje, TotalEnviados, TotalFallidos)
                      VALUES (GETDATE(), @Plataforma, @Mensaje, @Enviados, @Fallidos)", cn);
                cmd.Parameters.AddWithValue("@Plataforma", dto.Plataforma);
                cmd.Parameters.AddWithValue("@Mensaje",    dto.Mensaje);
                cmd.Parameters.AddWithValue("@Enviados",   resultados.Count(r => r.Exito));
                cmd.Parameters.AddWithValue("@Fallidos",   resultados.Count(r => !r.Exito));
                await cmd.ExecuteNonQueryAsync();
            }
            catch { /* log silencioso, no interrumpir el flujo */ }
        }

        private IActionResult? ValidarAccesoMensajes()
        {
            var auth = Request.Headers.Authorization.ToString();
            if (string.IsNullOrWhiteSpace(auth) || !auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return Unauthorized(new { message = "Sesión no válida. Inicia sesión nuevamente." });

            var token = auth.Substring("Bearer ".Length).Trim();
            if (!_authStore.TryGet(token, out var session) || session == null)
                return Unauthorized(new { message = "Token expirado o inválido. Vuelve a iniciar sesión." });

            if (session.Nivel <= 10)
                return StatusCode(403, new { message = "No tienes permisos para acceder al módulo Mensajes (nivel > 10)." });

            return null;
        }

        private static bool EsTelefonoValido(string tel)
        {
            return Regex.IsMatch(tel, @"^\+\d{10,15}$");
        }

        private static bool EsTelegramChatIdValido(string chatId)
        {
            return Regex.IsMatch(chatId, @"^-?\d{5,20}$");
        }

        private static string NormalizarErrorWhatsApp(string error)
        {
            var e = error.ToLowerInvariant();
            if (e.Contains("not a valid phone number") || e.Contains("invalid") || e.Contains("unable to create record"))
                return "Número inválido o no habilitado para WhatsApp.";
            if (e.Contains("authenticate") || e.Contains("permission"))
                return "Error de autenticación con proveedor WhatsApp.";
            return "Fallo en envío de WhatsApp.";
        }

        private static string NormalizarErrorTelegram(string raw, string fallback)
        {
            var e = raw.ToLowerInvariant();
            if (e.Contains("chat not found")) return "El chat no existe o el usuario no inició conversación con el bot.";
            if (e.Contains("bot was blocked by the user")) return "El usuario bloqueó el bot.";
            if (e.Contains("forbidden")) return "Bot sin permisos para enviar a este chat.";
            if (e.Contains("bad request")) return "Solicitud inválida a Telegram (revisar chat_id y texto).";
            return fallback;
        }
    }

    // ─── DTOs ───────────────────────────────────────────────────
    public class MensajeDto
    {
        public List<int> Destinatarios { get; set; } = new();
        public string    Mensaje       { get; set; } = "";
        public string    Plataforma    { get; set; } = "wa";
    }

    public class ResultadoEnvio
    {
        public int    IdPersonal { get; set; }
        public string Nombre     { get; set; } = "";
        public string Telefono   { get; set; } = "";
        public bool   Exito      { get; set; }
        public string Detalle    { get; set; } = "";
    }
}
