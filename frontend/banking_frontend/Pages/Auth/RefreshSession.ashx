<%@ WebHandler Language="C#" Class="banking_frontend.Auth.RefreshSession" %>

using System;
using System.Web;
using System.Web.SessionState;
using System.Collections.Generic;
using banking_frontend.Helpers;
using Newtonsoft.Json;

namespace banking_frontend.Auth
{
    public class RefreshSession : IHttpHandler, IRequiresSessionState
    {
        public void ProcessRequest(HttpContext context)
        {
            context.Response.ContentType = "application/json";

            if (context.Session["RefreshToken"] == null)
            {
                context.Response.StatusCode = 401;
                context.Response.Write("{\"success\":false,\"message\":\"No refresh token in session.\"}");
                return;
            }

            string refreshToken = context.Session["RefreshToken"].ToString();
            
            try
            {
                var payload = new { RefreshToken = refreshToken };
                var response = ApiClient.PostAsync<object, RefreshResponseDto>("auth/refresh", payload).GetAwaiter().GetResult();

                if (response.Success && response.Data != null)
                {
                    context.Session["Token"] = response.Data.AccessToken;
                    if (!string.IsNullOrEmpty(response.Data.RefreshToken))
                    {
                        context.Session["RefreshToken"] = response.Data.RefreshToken;
                    }

                    double remainingSecs = GetTokenRemainingSeconds(response.Data.AccessToken);

                    context.Response.Write(JsonConvert.SerializeObject(new {
                        success = true,
                        remainingSeconds = remainingSecs
                    }));
                }
                else
                {
                    context.Session.Clear();
                    context.Session.Abandon();
                    context.Response.StatusCode = 401;
                    context.Response.Write("{\"success\":false,\"message\":\"Session refresh failed.\"}");
                }
            }
            catch (Exception ex)
            {
                context.Response.StatusCode = 500;
                context.Response.Write("{\"success\":false,\"message\":" + JsonConvert.SerializeObject(ex.Message) + "}");
            }
        }

        private double GetTokenRemainingSeconds(string token)
        {
            try
            {
                string[] parts = token.Split('.');
                if (parts.Length > 1)
                {
                    string payload = parts[1];
                    int padLength = 4 - (payload.Length % 4);
                    if (padLength < 4) payload += new string('=', padLength);

                    byte[] bytes = Convert.FromBase64String(payload);
                    string json = System.Text.Encoding.UTF8.GetString(bytes);

                    var dict = JsonConvert.DeserializeObject<Dictionary<string, object>>(json);
                    if (dict != null && dict.ContainsKey("exp"))
                    {
                        long exp = Convert.ToInt64(dict["exp"]);
                        DateTime expTime = DateTimeOffset.FromUnixTimeSeconds(exp).UtcDateTime;
                        double remaining = (expTime - DateTime.UtcNow).TotalSeconds;
                        return remaining > 0 ? remaining : 0;
                    }
                }
            }
            catch { }
            return 900;
        }

        public bool IsReusable
        {
            get { return false; }
        }
    }

    public class RefreshResponseDto
    {
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
    }
}
