namespace Projet.Services
{
    public interface IEmailSender
    {
        void Send(string to, string subject, string html, string? from = null);
    }
}
