using System.ComponentModel.DataAnnotations;

namespace AppleShop.Web.Models.ProductService.Dtos.IntegratedServices.ShoppingCart
{
    public class ShoppingCartHeaderDto : ShoppingCartOrderHeaderDto
    {
        public long Id { get; set; }

        public string UserId { get; set; }

        public string? CouponCode { get; set; }
    }

    //this class i used in submiting dto
    public class ShoppingCartOrderHeaderDto
    {
        //instead of fetching from service, OrderTotal will be calculated in main project
        public decimal OrderTotal { get; set; }
        public decimal DiscountTotal { get; set; }
        [Required, StringLength(50)]
        public string FirstName { get; set; }
        [Required, StringLength(50)]
        public string LastName { get; set; }
        [Required(ErrorMessage = "Please pick a pickup time.")]
        [DataType(DataType.DateTime)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd HH:mm}", ApplyFormatInEditMode = true)]
        public DateTime PickupDateTime { get; set; }
        [Required, Phone]
        public string Phone { get; set; }
        [Required, EmailAddress]
        public string Email { get; set; }
        [Required, StringLength(16, MinimumLength = 13)]
        public string CardNumber { get; set; }
        [Required, StringLength(4, MinimumLength = 3)]
        public string CVV { get; set; }
        [Required
            //, RegularExpression(@"^\d{4}$", ErrorMessage = "Use MMYY")
            ]
        public string ExpiryBankCardMonthYear { get; set; }
    }
}