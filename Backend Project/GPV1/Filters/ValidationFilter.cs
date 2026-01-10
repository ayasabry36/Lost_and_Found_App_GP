using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Linq;

namespace GPV1.Filters
{
    public class ValidationFilter : IActionFilter
    {
        // يتم تنفيذ هذا الجزء قبل تنفيذ أي Action في الـ Controller
        public void OnActionExecuting(ActionExecutingContext context)
        {
            // تحقق من ModelState
            if (!context.ModelState.IsValid)
            {
                // جمع الأخطاء الموجودة في ModelState
                var errors = context.ModelState
                    .Where(e => e.Value.Errors.Count > 0) // نأخذ الحقول التي تحتوي على أخطاء فقط
                    .ToDictionary(
                        kvp => kvp.Key, // اسم الحقل
                        kvp => kvp.Value.Errors.Select(e => e.ErrorMessage).ToArray() // رسالة الخطأ
                    );

                // إرجاع رد BadRequest مع الأخطاء
                context.Result = new BadRequestObjectResult(new { Errors = errors });
            }
        }

        // يتم تنفيذ هذا الجزء بعد تنفيذ الـ Action في الـ Controller
        public void OnActionExecuted(ActionExecutedContext context)
        {
            // لا حاجة لفعل أي شيء هنا، لذا يمكن تركه فارغًا
        }
    }
}
