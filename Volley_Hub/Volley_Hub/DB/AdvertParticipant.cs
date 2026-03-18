using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Volley_Hub.DB
{
    [Table("ADVERTPARTICIPANTS", Schema = "VOLLEYHUB_APP")]
    public class AdvertParticipant
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("ID")]
        public int Id { get; set; }

        [Required]
        [Column("ADVERTID")]
        [ForeignKey("Advert")]
        public int AdvertId { get; set; }

        [Required]
        [Column("USERID")]
        [ForeignKey("User")]
        public int UserId { get; set; }

        [Required]
        [Column("JOINSTATUS")]
        public int JoinStatus { get; set; } = 0; // 0=pending, 1=confirmed, 2=rejected

        [Required]
        [Column("JOINEDDATE")]
        public DateTime JoinedDate { get; set; } = DateTime.Now;

        // Навигационные свойства
        public virtual Advert Advert { get; set; }
        public virtual User User { get; set; }
    }
}
