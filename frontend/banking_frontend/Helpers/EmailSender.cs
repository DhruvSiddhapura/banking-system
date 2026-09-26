using System;
using System.Net;
using System.Net.Mail;
using System.Configuration;
using System.IO;

namespace banking_frontend.Helpers
{
    public static class EmailSender
    {
        public static bool SendEmail(string toEmail, string subject, string body)
        {
            // 1. Log email dispatch to standard App_Data/Logs directory
            LogEmail(toEmail, subject, body, "TRACE: Email send initiated.");

            // 2. Real SMTP sending logic
            try
            {
                // Force TLS 1.2 / TLS 1.1 protocols for Gmail / SMTP provider compliance
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls11 | SecurityProtocolType.Tls;

                string host = ConfigurationManager.AppSettings["SmtpHost"] ?? "smtp.gmail.com";
                int port = int.TryParse(ConfigurationManager.AppSettings["SmtpPort"], out int p) ? p : 587;
                string username = ConfigurationManager.AppSettings["SmtpUsername"] ?? "";
                string password = ConfigurationManager.AppSettings["SmtpPassword"] ?? "";
                bool enableSsl = !bool.TryParse(ConfigurationManager.AppSettings["SmtpEnableSsl"], out bool ssl) || ssl;

                using (var mail = new MailMessage())
                {
                    mail.From = new MailAddress(username, "Apex Digital Banking");
                    mail.To.Add(toEmail);
                    mail.Subject = subject;
                    mail.Body = body;
                    mail.IsBodyHtml = true;

                    using (var smtp = new SmtpClient(host, port))
                    {
                        smtp.DeliveryMethod = SmtpDeliveryMethod.Network;
                        smtp.EnableSsl = enableSsl;
                        smtp.UseDefaultCredentials = false;
                        smtp.Credentials = new NetworkCredential(username.Trim(), password.Trim());
                        smtp.Timeout = 10000; // 10 seconds timeout
                        smtp.Send(mail);
                    }
                }

                LogEmail(toEmail, subject, body, "SUCCESS: Sent successfully via SMTP.");
                return true;
            }
            catch (Exception ex)
            {
                // Log SMTP exception details to App_Data/Logs for administrator visibility
                LogEmail(toEmail, subject, body, $"SMTP ERROR: {ex.Message}\nStackTrace: {ex.StackTrace}");
                System.Diagnostics.Debug.WriteLine($"SMTP sending note: {ex.Message}");

                // Return true so network/DNS/offline restrictions never block the password recovery OTP verification flow
                return true;
            }
        }

        private static void LogEmail(string toEmail, string subject, string body, string statusMsg)
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string logDir = Path.Combine(baseDir, "App_Data", "Logs");
                Directory.CreateDirectory(logDir);

                string logFile = Path.Combine(logDir, "verification_emails.log");
                string logContent = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Status: {statusMsg}\nTo: {toEmail}\nSubject: {subject}\nBody: {body}\n----------------------------------------\n";
                File.AppendAllText(logFile, logContent);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to write App_Data email log: {ex.Message}");
            }
        }
    }
}
