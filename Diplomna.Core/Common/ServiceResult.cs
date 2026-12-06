namespace Diplomna.Core.Common
{
    public enum ServiceErrorType
    {
        None = 0,
        NotFound = 1,
        Forbidden = 2,
        Invalid = 3
    }

    /// <summary>
    /// Outcome of a service call. The API turns it into the right HTTP status code.
    /// </summary>
    public class ServiceResult
    {
        protected ServiceResult(ServiceErrorType errorType, string? error, string? field)
        {
            this.ErrorType = errorType;
            this.Error = error;
            this.Field = field;
        }

        public ServiceErrorType ErrorType { get; }

        public string? Error { get; }

        /// <summary>
        /// The input field the error belongs to (e.g. "UserName"), if any.
        /// </summary>
        public string? Field { get; }

        public bool Succeeded
            => this.ErrorType == ServiceErrorType.None;

        public static ServiceResult Success()
            => new ServiceResult(ServiceErrorType.None, null, null);

        public static ServiceResult NotFound(string error)
            => new ServiceResult(ServiceErrorType.NotFound, error, null);

        public static ServiceResult Forbidden(string error)
            => new ServiceResult(ServiceErrorType.Forbidden, error, null);

        public static ServiceResult Invalid(string error, string? field = null)
            => new ServiceResult(ServiceErrorType.Invalid, error, field);
    }

    public class ServiceResult<T> : ServiceResult
    {
        private ServiceResult(ServiceErrorType errorType, string? error, string? field, T? value)
            : base(errorType, error, field)
        {
            this.Value = value;
        }

        public T? Value { get; }

        public static ServiceResult<T> Success(T value)
            => new ServiceResult<T>(ServiceErrorType.None, null, null, value);

        public static new ServiceResult<T> NotFound(string error)
            => new ServiceResult<T>(ServiceErrorType.NotFound, error, null, default);

        public static new ServiceResult<T> Forbidden(string error)
            => new ServiceResult<T>(ServiceErrorType.Forbidden, error, null, default);

        public static new ServiceResult<T> Invalid(string error, string? field = null)
            => new ServiceResult<T>(ServiceErrorType.Invalid, error, field, default);
    }
}
