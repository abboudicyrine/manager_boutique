using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Linq;

namespace PortailWebApi
{
    public class AuthenticationMiddleware
    {
        private readonly RequestDelegate _next;
        private IConfiguration _config;
        public AuthenticationMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context)
        {
            string lang = "fr";
            var acceptLang = context.Request.Headers["Accept-Language"].ToString();
            if (!string.IsNullOrEmpty(acceptLang) && acceptLang.StartsWith("ar", StringComparison.OrdinalIgnoreCase))
            {
                lang = "ar";
            }
            ObjetMetier.CultureContext.CurrentLanguage = lang;

            string authHeader = context.Request.Headers["Authorization"];
            string loginHeader = context.Request.Headers["LoginHeader"];
            if (authHeader != null && authHeader.StartsWith("Bearer"))
            {
                string encodedUsernamePassword = authHeader.Substring("Bearer ".Length).Trim();
                var stream =encodedUsernamePassword;  
                var handler = new JwtSecurityTokenHandler();
                var jsonToken = handler.ReadToken(stream);
                var tokenS = jsonToken as JwtSecurityToken;
                var LoginToken=tokenS.Claims.FirstOrDefault().Value;
                if (LoginToken == loginHeader)
                {
                    await _next.Invoke(context);
                }
                else
                {
                    context.Response.StatusCode = 401; //Unauthorized
                    return;
                }
            }
            else
            {
                if(authHeader==null){
                    await _next.Invoke(context);
                }          
            }
        }
    
}
}
