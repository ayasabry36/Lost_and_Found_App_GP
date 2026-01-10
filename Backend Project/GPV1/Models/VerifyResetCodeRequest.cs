namespace GPV1.Models
{
    public class VerifyResetCodeRequest
    {
        //internal string verificationCode;

        public required string Email { get; set; } // البريد الإلكتروني الخاص بالمستخدم
        public required string verificationCode { get; set; } // كود التحقق الذي تم إرساله
        public object? Code { get; internal set; }
    }
}
