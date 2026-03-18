using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Volley_Hub.DB
{
    [Table("NOTIFICATIONS", Schema = "VOLLEYHUB_APP")]
    public class Notification : INotifyPropertyChanged
    {
        private string _text;
        private bool _isRead;
        private int _notificationType;

        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("ID")]
        public int Id { get; set; }

        [Required]
        [MaxLength(1000)]
        [Column("TEXT")]
        public string Text
        {
            get => _text;
            set
            {
                _text = value;
                OnPropertyChanged();
            }
        }

        [Required]
        [Column("CREATEDDATE")]
        public DateTime CreatedDate { get; set; } = DateTime.Now;

        [Required]
        [Column("USERID")]
        [ForeignKey("User")]
        public int UserId { get; set; }

        [Required]
        [Column("ISREAD")]
        public bool IsRead
        {
            get => _isRead;
            set
            {
                _isRead = value;
                OnPropertyChanged();
            }
        }

        [Required]
        [Column("NOTIFICATIONTYPE")]
        public int NotificationType  // 0=system, 1=advert, 2=reminder
        {
            get => _notificationType;
            set
            {
                _notificationType = value;
                OnPropertyChanged();
            }
        }

        [Column("RELATEDADVERTID")]
        [ForeignKey("RelatedAdvert")]
        public int? RelatedAdvertId { get; set; }

        // Навигационные свойства
        public virtual User User { get; set; }
        public virtual Advert RelatedAdvert { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}
