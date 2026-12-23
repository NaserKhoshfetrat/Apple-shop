using System.ComponentModel.DataAnnotations;

namespace AppleShop.Services.Email.Models.Entities
{
    public class EmailLog
    {
        [Key]
        public int Id { get; set; }
        public string Email { get; set; }
        public string Log { get; set; }
        public DateTime EmailSent { get; set; }
    }
}