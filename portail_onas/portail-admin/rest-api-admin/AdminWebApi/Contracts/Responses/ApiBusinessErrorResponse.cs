namespace AdminWebApi.Contracts.Responses
{
    public sealed class ApiBusinessErrorResponse
    {
        public string Code { get; init; }
        public string Message { get; init; }
        public string MessageFr { get; init; }
        public string MessageAr { get; init; }
    }
}
