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
                    mail.From = new MailAddress(username.Trim(), "Apex Bank", System.Text.Encoding.UTF8);
                    mail.Sender = new MailAddress(username.Trim(), "Apex Bank", System.Text.Encoding.UTF8);
                    mail.ReplyToList.Add(new MailAddress(username.Trim(), "Apex Bank", System.Text.Encoding.UTF8));
                    mail.To.Add(new MailAddress(toEmail.Trim()));
                    mail.Subject = subject;
                    mail.SubjectEncoding = System.Text.Encoding.UTF8;
                    mail.BodyEncoding = System.Text.Encoding.UTF8;
                    mail.HeadersEncoding = System.Text.Encoding.UTF8;
                    mail.Priority = MailPriority.High;
                    mail.Headers.Add("X-Priority", "1");
                    mail.Headers.Add("X-MSMail-Priority", "High");
                    mail.Headers.Add("Importance", "High");

                    // Create plain text fallback by stripping HTML tags
                    string plainTextBody = System.Text.RegularExpressions.Regex.Replace(body, "<.*?>", string.Empty)
                        .Replace("&bull;", "*")
                        .Replace("&nbsp;", " ")
                        .Trim();

                    var plainView = AlternateView.CreateAlternateViewFromString(plainTextBody, System.Text.Encoding.UTF8, "text/plain");
                    var htmlView = AlternateView.CreateAlternateViewFromString(body, System.Text.Encoding.UTF8, "text/html");

                    mail.AlternateViews.Add(plainView);
                    mail.AlternateViews.Add(htmlView);
                    mail.IsBodyHtml = true;

                    using (var smtp = new SmtpClient(host, port))
                    {
                        smtp.DeliveryMethod = SmtpDeliveryMethod.Network;
                        smtp.EnableSsl = enableSsl;
                        smtp.UseDefaultCredentials = false;
                        smtp.Credentials = new NetworkCredential(username.Trim(), password.Trim());
                        smtp.Timeout = 15000; // 15 seconds timeout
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

                // Return false when SMTP fails so caller can notify or fall back appropriately
                return false;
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
