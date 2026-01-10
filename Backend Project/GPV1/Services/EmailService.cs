//using System.Net.Mail;
using System.Net;
using MailKit.Net.Smtp;
using MimeKit;
using Microsoft.Extensions.Configuration;


namespace GPV1.Services
{
    public class EmailService
    {
        public void SendEmail(string toEmail, string subject, string body, IConfiguration configuration)
        {
            /*var fromEmail = "Ibrahimfareedmustafa@gmail.com"; // عنوان البريد الإلكتروني الخاص بك
            var fromPassword = "Hfmk2002$hfmk"; // كلمة مرور حسابك (يفضل استخدام كلمة مرور خاصة بالتطبيق إذا كنت تستخدم Gmail)

            var smtpClient = new SmtpClient("smtp.gmail.com")
            {
                Port = 587,
                Credentials = new NetworkCredential(fromEmail, fromPassword),
                EnableSsl = true,
            };*/


            // احصل على إعدادات الإيميل من IConfiguration
            var smtpHost = configuration["EmailSettings:SmtpHost"];
            var smtpPort = int.Parse(configuration["EmailSettings:SmtpPort"]);
            var smtpUser = configuration["EmailSettings:SmtpUser"];
            var smtpPass = configuration["EmailSettings:SmtpPass"];



            // قم بتهيئة رسالة البريد
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress("Lost and Found APP", smtpUser)); // من بريدك الإلكتروني
            message.To.Add(new MailboxAddress("", toEmail)); // إلى البريد المستلم
            message.Subject = subject;
            message.Body = new TextPart("plain") { Text = body }; // نص الرسالة


            // قم بتهيئة الإرسال
            /* var smtpClient = new SmtpClient(smtpHost)
             {
                 Port = smtpPort,
                 Credentials = new NetworkCredential(smtpUser, smtpPass),
                 EnableSsl = true
             };*/

            /*SmtpClient smtpClient = new SmtpClient("smtp.gmail.com", 587)
            {
                Credentials = new NetworkCredential("your_email@gmail.com", "your_password"),
                EnableSsl = true
            };*/

            /*
             var emailSettings = configuration.GetSection("EmailSettings"); 
             var smtpClient = new SmtpClient(emailSettings["Host"])
            {
                Port = int.Parse(emailSettings["Port"]),
                Credentials = new NetworkCredential(emailSettings["Email"], emailSettings["Password"]),
                EnableSsl = true,
            };*/

            /*var mailMessage = new MailMessage(fromEmail, toEmail, subject, body);

            try
            {
                smtpClient.Send(mailMessage);
                Console.WriteLine("Email sent successfully!");
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex.Message);
            }*/

            // إعداد اتصال SMTP
            using (var smtpClient = new SmtpClient())
            {
                smtpClient.Connect(smtpHost, smtpPort, MailKit.Security.SecureSocketOptions.StartTls); // الاتصال مع تشفير TLS
                smtpClient.Authenticate(smtpUser, smtpPass); // المصادقة مع اسم المستخدم وكلمة المرور
                smtpClient.Send(message); // إرسال الرسالة
                smtpClient.Disconnect(true); // فصل الاتصال
            }

            /*var mailMessage = new MailMessage
            {
                From = new MailAddress(smtpUser),
                Subject = subject,
                Body = body,
                IsBodyHtml = true,
            };
            mailMessage.To.Add(toEmail);

            smtpClient.Send(mailMessage);*/
        }
    }
}
