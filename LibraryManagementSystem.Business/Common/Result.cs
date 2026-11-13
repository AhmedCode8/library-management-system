namespace LibraryManagementSystem.Business.Common
{
    // Base result class for operations without a return value (e.g., update or delete).
    public class Result
    {
        public bool IsSuccess { get; }
        public bool IsFailure => !IsSuccess;
        public string ErrorMessage { get; }
        public string ErrorCode { get; }

        protected Result(bool isSuccess, string errorMessage, string errorCode)
        {
            IsSuccess = isSuccess;
            ErrorMessage = errorMessage;
            ErrorCode = errorCode;
        }

        // Factory methods
        public static Result Success()
            => new Result(true, string.Empty, string.Empty);

        public static Result Failure(string message, string code = "ERR_VALIDATION")
            => new Result(false, message, code);

        public static Result Failure(string message)
            => new Result(false, message, "ERR_GENERAL");
    }

    // Generic result class for operations returning a value (e.g., insert or query).
    public class Result<T> : Result
    {
        public T? Value { get; }

        private Result(T? value, bool isSuccess, string errorMessage, string errorCode) : base(isSuccess, errorMessage, errorCode)
        {
            Value = value;
        }

        // Returns a successful result containing a value (e.g., newly created member ID).
        public static Result<T> Success(T value)
            => new Result<T>(value, true, string.Empty, string.Empty);

        // Returns a failure result with an error message and code.
        public static new Result<T> Failure(string message, string code = "ERR_VALIDATION")
            => new Result<T>(default, false, message, code);

        public static new Result<T> Failure(string message)
            => new Result<T>(default, false, message, "ERR_GENERAL");
    }
}


