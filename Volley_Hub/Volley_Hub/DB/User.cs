using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel.DataAnnotations.Schema;
using Volley_Hub.Services;

namespace Volley_Hub.DB
{
    public enum GameLevel { D1 = 1, D2 = 2, D3 = 3, D4 = 4, D4Plus = 5 }
    public enum Languagee { Russian = 0, English = 1 }
    public enum Theme { Light = 0, Dark = 1 }
    public enum UserRole { Admin = 0, User = 1, Guest = 2 }

    [Table("USERS", Schema = "VOLLEYHUB_APP")]
    public class User
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("ID")]
        public int Id { get; set; }

        [Required]
        [MaxLength(200)]
        [Column("NAME")]
        public string Name { get; set; }

        [Required]
        [MaxLength(200)]
        [Column("EMAIL")]
        public string Email { get; set; }

        [MaxLength(40)]
        [Column("PHONE")]
        public string Phone { get; set; }

        [Required]
        [Column("GAMELEVEL")]
        public GameLevel GameLevel { get; set; }

        [Required]
        [MaxLength(200)]
        [Column("PASSWORD")]
        public string Password { get; set; }

        [Required]
        [Column("LANGUAGE")]
        public Languagee Language { get; set; }

        [Required]
        [Column("THEME")]
        public Theme Theme { get; set; }

        [Required]
        [Column("ISBLOCKED")]
        public bool IsBlocked { get; set; } = false;

        [Required]
        [Column("CREATEDDATE")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Required]
        [Column("ROLE")]
        public int Role { get; set; } = 1; // По умолчанию обычный пользователь

        [NotMapped]
        public FilterParameters SavedFilters { get; set; }

        // Навигационные свойства
        public virtual ICollection<Advert> Adverts { get; set; } = new List<Advert>();
        public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();
        public virtual ICollection<AdvertParticipant> AdvertParticipants { get; set; } = new List<AdvertParticipant>();
        public virtual ICollection<AdvertSubscriber> AdvertSubscribers { get; set; } = new List<AdvertSubscriber>();
    }
}