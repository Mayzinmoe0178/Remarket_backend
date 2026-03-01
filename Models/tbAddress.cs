using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace remarket_backend.Models
{

    [Table("address")]
    public class tbAddress
    {

        [Key]
        public int Address_Id { get; set; }

        [Column("User_Id")]
        public int? User_Id { get; set; }
        public string? Home_Number { get; set; }
        public string? Apt_Number { get; set; }
        public string Street { get; set; }
        public string TownShip { get; set; }
        public string City { get; set; }
    }
}
