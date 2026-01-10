using System.Text;

namespace GPV1.Services
{
    public class DescriptionGeneratorService
    {
        private readonly ILogger<DescriptionGeneratorService> _logger;

        public DescriptionGeneratorService(ILogger<DescriptionGeneratorService> logger)
        {
            _logger = logger;
        }

        /// <summary>
        /// توليد الوصف النهائي للعنصر بناءً على التصنيف واللون والوصف المخصص
        /// </summary>
        /// <param name="category">التصنيف الرئيسي</param>
        /// <param name="subcategory">التصنيف الفرعي</param>
        /// <param name="subsubcategory">التصنيف الفرعي الفرعي</param>
        /// <param name="color">اللون</param>
        /// <param name="customDescription">الوصف المخصص (اختياري)</param>
        /// <returns>الوصف النهائي المولد</returns>
        public string GenerateDescription(string? category, string? subcategory, string? subsubcategory, string? color, string? customDescription = null)
        {
            try
            {
                // تنظيف وتحضير أجزاء الجملة
                var colorPart = SafeCleanString(color)?.ToLower() ?? "";
                var subcategoryPart = SafeCleanString(subcategory)?.ToLower() ?? "";
                var subsubcategoryPart = SafeCleanString(subsubcategory)?.ToLower() ?? "";
                var categoryPart = SafeCleanString(category)?.ToLower() ?? "";

                // تركيب الجملة الأساسية
                var fullSentence = $"the item is a {colorPart} {subcategoryPart} from the {subsubcategoryPart} subsubcategory and the {categoryPart} Category.";

                // إضافة الوصف الإضافي لو موجود
                var cleanCustomDescription = SafeCleanString(customDescription);
                if (!string.IsNullOrWhiteSpace(cleanCustomDescription))
                {
                    fullSentence += $" {cleanCustomDescription}";
                }

                // ✅ التأكد من أن النتيجة ليست طويلة جداً
                if (fullSentence.Length > 500)
                {
                    fullSentence = fullSentence.Substring(0, 497) + "...";
                }

                // إرجاع النص مع تكبير الحرف الأول
                return CapitalizeFirstLetter(fullSentence);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error generating description with parameters: category={Category}, subcategory={SubCategory}, subsubcategory={SubSubCategory}, color={Color}",
                    category, subcategory, subsubcategory, color);

                // إرجاع وصف بسيط في حالة الخطأ
                return "The item description could not be generated.";
            }
        }

        /// <summary>
        /// تنظيف النص بشكل آمن
        /// </summary>
        /// <param name="input">النص المدخل</param>
        /// <returns>النص المنظف</returns>
        private static string? SafeCleanString(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return null;

            try
            {
                // إزالة المسافات الزائدة والأحرف الخاصة المشكلة
                return input.Trim()
                    .Replace("\r", " ")
                    .Replace("\n", " ")
                    .Replace("\t", " ")
                    .Replace("\"", "'");
            }
            catch
            {
                return input?.Trim();
            }
        }

        /// <summary>
        /// تكبير الحرف الأول من النص بشكل آمن
        /// </summary>
        /// <param name="text">النص المراد تعديله</param>
        /// <returns>النص مع الحرف الأول مكبر</returns>
        private static string CapitalizeFirstLetter(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return text ?? string.Empty;

            try
            {
                if (text.Length == 1)
                    return char.ToUpper(text[0]).ToString();

                return char.ToUpper(text[0]) + text.Substring(1);
            }
            catch
            {
                return text;
            }
        }
    }
}