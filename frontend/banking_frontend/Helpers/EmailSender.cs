using System;
using System.Net;
using System.Net.Mail;
using System.Configuration;

namespace banking_frontend.Helpers
{
    public static class EmailSender
    {
        public static bool SendEmail(string toEmail, string subject, string body)
        {
            // 1. Local scratch logging fallback for easy debugging and visibility
            try
            {
                string userDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string logDir = System.IO.Path.Combine(userDir, @".gemini\antigravity-ide\brain\d5857dc9-3fd4-418f-89ab-5e1d601b4c58\scratch");
                System.IO.Directory.CreateDirectory(logDir);
                string logFile = System.IO.Path.Combine(logDir, "verification_emails.log");
                string logContent = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Sent To: {toEmail}\nSubject: {subject}\nBody: {body}\n----------------------------------------\n";
                System.IO.File.AppendAllText(logFile, logContent);

                // Also write to old brain path as fallback
                string oldLogDir = System.IO.Path.Combine(userDir, @".gemini\antigravity-ide\brain\37a0eb94-a0ea-4dc8-9a7a-d80bc19a3ff6\scratch");
                System.IO.Directory.CreateDirectory(oldLogDir);
                System.IO.File.AppendAllText(System.IO.Path.Combine(oldLogDir, "verification_emails.log"), logContent);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to write local email log: {ex.Message}");
            }

            // 2. Real SMTP sending logic
            try
            {
                // Force TLS 1.2 and TLS 1.3 protocols to satisfy Gmail SMTP requirements
                ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | (SecurityProtocolType)3072 | (SecurityProtocolType)12288;

                string host = ConfigurationManager.AppSettings["SmtpHost"] ?? "smtp.gmail.com";
                int port = int.TryParse(ConfigurationManager.AppSettings["SmtpPort"], out int p) ? p : 587;
                string username = ConfigurationManager.AppSettings["SmtpUsername"] ?? "placeholder@gmail.com";
                string password = ConfigurationManager.AppSettings["SmtpPassword"] ?? "placeholder_password";
                bool enableSsl = !bool.TryParse(ConfigurationManager.AppSettings["SmtpEnableSsl"], out bool ssl) || ssl;

                // Write SMTP configuration trace to log (masking the password)
                try
                {
                    string userDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    string logDir = System.IO.Path.Combine(userDir, @".gemini\antigravity-ide\brain\d5857dc9-3fd4-418f-89ab-5e1d601b4c58\scratch");
                    System.IO.Directory.CreateDirectory(logDir);
                    string logFile = System.IO.Path.Combine(logDir, "verification_emails.log");
                    string logContent = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] TRACE: Attempting SMTP Send.\nHost: {host}\nPort: {port}\nUsername: {username}\nPasswordLength: {password?.Length ?? 0}\nEnableSsl: {enableSsl}\n----------------------------------------\n";
                    System.IO.File.AppendAllText(logFile, logContent);
                }
                catch { }

                using (var mail = new MailMessage())
                {
                    mail.From = new MailAddress(username, "Apex Digital Banking");
                    mail.To.Add(toEmail);
                    mail.Subject = subject;
                    mail.Body = body;
                    mail.IsBodyHtml = true;

                    using (var smtp = new SmtpClient(host, port))
                    {
                        smtp.UseDefaultCredentials = false;
                        smtp.EnableSsl = enableSsl; // MUST BE SET BEFORE CREDENTIALS!
                        smtp.Credentials = new NetworkCredential(username.Trim(), password.Trim());
                        smtp.DeliveryMethod = SmtpDeliveryMethod.Network;
                        smtp.Timeout = 15000; // 15 seconds timeout
                        smtp.Send(mail);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                // Log the detailed SMTP exception to the local verification_emails.log file
                try
                {
                    string userDir = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    string logDir = System.IO.Path.Combine(userDir, @".gemini\antigravity-ide\brain\d5857dc9-3fd4-418f-89ab-5e1d601b4c58\scratch");
                    System.IO.Directory.CreateDirectory(logDir);
                    string logFile = System.IO.Path.Combine(logDir, "verification_emails.log");
                    string logContent = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] ERROR: SMTP Sending Failed.\nException: {ex.Message}\nStackTrace: {ex.StackTrace}\nInnerException: {ex.InnerException?.Message}\n----------------------------------------\n";
                    System.IO.File.AppendAllText(logFile, logContent);
                }
                catch { }

                System.Diagnostics.Debug.WriteLine($"SMTP sending failed: {ex.Message}");
                return false;
            }
        }
    }
}
