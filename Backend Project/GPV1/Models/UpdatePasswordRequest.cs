namespace GPV1.Models
{
    public class UpdatePasswordRequest
    {
        public required string Email { get; set; }
        //public required string Phone { get; set; } // رقم الهاتف للمستخدم
        public required string NewPassword { get; set; } // كلمة المرور الجديدة
        public required string ConfirmNewPassword { get; set; } //تاكيد كلمه المرور 


    }


}
