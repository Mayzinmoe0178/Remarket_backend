using Microsoft.Extensions.Hosting;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace YourProject.Models
{
    [Table("Orders")] 
    public class tbOrder
    {
        [Key]
        [Column("Order_Id")]
        public int OrderId { get; set; }

        [Required]
        [Column("User_Id")]
        public int UserId { get; set; }

        [Required]
        [Column("Post_Id")]
        public int PostId { get; set; }

        [Column("Order_Date")]
        public DateTime OrderDate { get; set; } = DateTime.Now;

        [Column("Total_Amount")]
        public decimal TotalAmount { get; set; }

        [Column("Phone_No")]
        [StringLength(20)]
        public string PhoneNo { get; set; }

        [Column("Order_Confirm")]
        public string OrderConfirm { get; set; } = "Pending";

        // Navigation Properties
        [ForeignKey("UserId")]
        public virtual User User { get; set; }

        [ForeignKey("PostId")]
        public virtual Post Post { get; set; }
    }
    public class User
    {
        public int id { get; set; }
    }

    public class Post
    {
        public int Post_Id { get; set; }
    }

}