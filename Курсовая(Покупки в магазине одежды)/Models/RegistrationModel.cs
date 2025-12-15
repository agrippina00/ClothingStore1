namespace Курсовая_Покупки_в_магазине_одежды_.Models
{
    public class RegistrationModelistrationModel
    {
        public string Username { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Role { get; set; } = "Client";
    }
}