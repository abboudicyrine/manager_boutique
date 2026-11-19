using System;

namespace GestionMetier.Exceptions
{
    public class BusinessException : Exception
    {
        public string Code { get; }
        public int StatusCode { get; }

        public BusinessException(
            string code,
            int statusCode = 409,
            string message = null
        ) : base(message ?? code)
        {
            Code = code;
            StatusCode = statusCode;
        }
    }
}
