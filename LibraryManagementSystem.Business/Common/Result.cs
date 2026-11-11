namespace LibraryManagementSystem.BusinessLogic.Common
{
    // 1. الكلاس الأساسي (للعمليات التي لا تعيد قيمة مثل الحذف أو التعديل)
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

        // دوال جاهزة للاستدعاء السريع (Factory Methods)
        public static Result Success()
            => new Result(true, string.Empty, string.Empty);

        public static Result Failure(string message, string code = "ERR_VALIDATION")
            => new Result(false, message, code);

        public static Result Failure(string message)
            => new Result(false, message, "ERR_GENERAL");
    }

    // 2. الكلاس المعمم (للعمليات التي تعيد قيمة مثل الإدراج أو البحث)
    public class Result<T> : Result
    {
        public T? Value { get; }

        private Result(T? value, bool isSuccess, string errorMessage, string errorCode)
            : base(isSuccess, errorMessage, errorCode)
        {
            Value = value;
        }

        // إرجاع نجاح ومعه القيمة (مثل رقم العضو الجديد)
        public static Result<T> Success(T value)
            => new Result<T>(value, true, string.Empty, string.Empty);

        // إرجاع فشل مع رسالة الخطأ
        public static new Result<T> Failure(string message, string code = "ERR_VALIDATION")
            => new Result<T>(default, false, message, code);

        public static new Result<T> Failure(string message)
            => new Result<T>(default, false, message, "ERR_GENERAL");
    }
}